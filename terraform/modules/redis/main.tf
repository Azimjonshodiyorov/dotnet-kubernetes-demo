variable "identifier" {
  type = string
}

variable "vpc_id" {
  type = string
}

variable "private_subnet_ids" {
  type = set(string)
}

variable "client_security_group_id" {
  type = string
}

variable "node_type" {
  type    = string
  default = "cache.t4g.small"
}

variable "auth_token" {
  type      = string
  nullable  = false
  sensitive = true
  validation {
    condition     = can(regex("^[A-Za-z0-9]{32,128}$", var.auth_token))
    error_message = "Set a random Redis token of 32-128 ASCII letters and digits."
  }
}

resource "aws_elasticache_subnet_group" "redis" {
  name       = var.identifier
  subnet_ids = var.private_subnet_ids
}

resource "aws_security_group" "redis" {
  name_prefix = format("%s-", var.identifier)
  description = "Redis over TLS from the application security group"
  vpc_id      = var.vpc_id

  ingress {
    protocol        = "tcp"
    from_port       = 6379
    to_port         = 6379
    security_groups = [var.client_security_group_id]
  }
}

resource "aws_elasticache_replication_group" "redis" {
  replication_group_id       = var.identifier
  description                = "Private Redis cache"
  engine                     = "redis"
  engine_version             = "7.1"
  node_type                  = var.node_type
  num_cache_clusters         = 2
  automatic_failover_enabled = true
  multi_az_enabled           = true
  port                       = 6379
  subnet_group_name          = aws_elasticache_subnet_group.redis.name
  security_group_ids         = [aws_security_group.redis.id]
  at_rest_encryption_enabled = true
  transit_encryption_enabled = true
  transit_encryption_mode    = "required"
  auth_token                 = var.auth_token
  auth_token_update_strategy = "SET"
}

output "primary_endpoint" {
  value = aws_elasticache_replication_group.redis.primary_endpoint_address
}
