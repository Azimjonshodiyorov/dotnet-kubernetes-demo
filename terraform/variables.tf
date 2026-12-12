variable "region" {
  type    = string
  default = "eu-central-1"
}
variable "azs" {
  type    = list(string)
  default = ["eu-central-1a", "eu-central-1b"]
  validation {
    condition     = length(var.azs) == 2
    error_message = "Provide exactly two availability zones."
  }
}

variable "name_prefix" {
  description = "Names of optional resources only. Existing VPC and EKS names are unchanged."
  type        = string
  default     = "demo"
  validation {
    condition     = length(var.name_prefix) <= 30 && can(regex("^[a-z][a-z0-9]*(-[a-z0-9]+)*$", var.name_prefix))
    error_message = "Use up to 30 lowercase letters, digits and single hyphens, starting with a letter."
  }
}

variable "enable_ecr" {
  type    = bool
  default = false
}

variable "enable_rds" {
  type    = bool
  default = false
}

variable "rds_deletion_protection" {
  type    = bool
  default = true
}

variable "enable_redis" {
  type    = bool
  default = false
}

variable "redis_auth_token" {
  description = "Set TF_VAR_redis_auth_token only when Redis is enabled. Protect Terraform state."
  type        = string
  sensitive   = true
  default     = null
}

variable "enable_iam" {
  type    = bool
  default = false
}

variable "iam_service_account" {
  description = "The only Kubernetes service account permitted to assume the secret reader role."
  type        = object({ namespace = string, name = string })
  default     = { namespace = "demo", name = "external-secrets" }
}

variable "iam_secret_arns" {
  description = "Exact existing application Secrets Manager ARNs. Do not grant database admin access."
  type        = set(string)
  default     = []
}
