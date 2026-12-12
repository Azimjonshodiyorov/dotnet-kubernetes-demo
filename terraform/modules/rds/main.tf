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

variable "instance_class" {
  type    = string
  default = "db.t4g.medium"
}

variable "database_name" {
  type    = string
  default = "demo"
}

variable "deletion_protection" {
  type    = bool
  default = true
}

resource "aws_db_subnet_group" "postgres" {
  name       = var.identifier
  subnet_ids = var.private_subnet_ids
}

resource "aws_security_group" "postgres" {
  name_prefix = format("%s-", var.identifier)
  description = "PostgreSQL from the application security group"
  vpc_id      = var.vpc_id

  ingress {
    protocol        = "tcp"
    from_port       = 5432
    to_port         = 5432
    security_groups = [var.client_security_group_id]
  }
}

resource "aws_db_instance" "postgres" {
  identifier                  = var.identifier
  engine                      = "postgres"
  engine_version              = "16"
  instance_class              = var.instance_class
  db_name                     = var.database_name
  username                    = "dbadmin"
  manage_master_user_password = true
  allocated_storage           = 20
  storage_type                = "gp3"
  storage_encrypted           = true
  db_subnet_group_name        = aws_db_subnet_group.postgres.name
  vpc_security_group_ids      = [aws_security_group.postgres.id]
  publicly_accessible         = false
  multi_az                    = true
  backup_retention_period     = 7
  copy_tags_to_snapshot       = true
  deletion_protection         = var.deletion_protection
  skip_final_snapshot         = false
  final_snapshot_identifier   = format("%s-final", var.identifier)
}

output "endpoint" {
  value = aws_db_instance.postgres.endpoint
}

output "master_secret_arn" {
  value = aws_db_instance.postgres.master_user_secret[0].secret_arn
}
