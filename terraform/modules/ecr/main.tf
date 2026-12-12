variable "repository_names" {
  type = set(string)
}

resource "aws_ecr_repository" "image" {
  for_each = var.repository_names

  name                 = each.key
  image_tag_mutability = "IMMUTABLE"
  force_delete         = false

  encryption_configuration {
    encryption_type = "AES256"
  }
  image_scanning_configuration {
    scan_on_push = true
  }
}

output "repository_urls" {
  value = { for name, repository in aws_ecr_repository.image : name => repository.repository_url }
}
