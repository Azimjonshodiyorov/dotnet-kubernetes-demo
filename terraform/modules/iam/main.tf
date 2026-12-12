variable "role_name" {
  type = string
}

variable "oidc_provider_arn" {
  type = string
}

variable "service_account" {
  type = object({ namespace = string, name = string })
  validation {
    condition = alltrue([
      for label in [var.service_account.namespace, var.service_account.name] :
      can(regex("^[a-z0-9]([-a-z0-9]{0,61}[a-z0-9])?$", label))
    ])
    error_message = "Provide a single Kubernetes namespace and service account using DNS labels."
  }
}

variable "secret_arns" {
  type = set(string)
  validation {
    condition = length(var.secret_arns) > 0 && alltrue([
      for arn in var.secret_arns :
      can(regex("^arn:aws(-[a-z-]+)?:secretsmanager:[a-z0-9-]+:[0-9]{12}:secret:[A-Za-z0-9/_+=.@-]+-[A-Za-z0-9]{6}$", arn))
    ])
    error_message = "Provide complete Secrets Manager ARNs including their six-character suffix. Wildcards are not allowed."
  }
}

locals {
  issuer  = split("oidc-provider/", var.oidc_provider_arn)[1]
  subject = format("system:serviceaccount:%s:%s", var.service_account.namespace, var.service_account.name)
}

resource "aws_iam_role" "reader" {
  name = var.role_name
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Federated = var.oidc_provider_arn }
      Action    = "sts:AssumeRoleWithWebIdentity"
      Condition = {
        StringEquals = {
          (format("%s:aud", local.issuer)) = "sts.amazonaws.com"
          (format("%s:sub", local.issuer)) = local.subject
        }
      }
    }]
  })
}

resource "aws_iam_role_policy" "read_secrets" {
  name = "read-application-secrets"
  role = aws_iam_role.reader.id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect   = "Allow"
      Action   = ["secretsmanager:DescribeSecret", "secretsmanager:GetSecretValue"]
      Resource = sort(tolist(var.secret_arns))
    }]
  })
}

output "role_arn" {
  value = aws_iam_role.reader.arn
}
