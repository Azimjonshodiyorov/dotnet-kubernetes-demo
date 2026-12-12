output "cluster_name" {
  value = module.eks.cluster_name
}
output "vpc_id" {
  value = module.vpc.vpc_id
}

output "ecr_repository_urls" {
  value = one(module.ecr[*].repository_urls)
}

output "postgres_endpoint" {
  value = one(module.rds[*].endpoint)
}

output "postgres_master_secret_arn" {
  description = "Administrator secret reference only. Do not use as the application's database account."
  value       = one(module.rds[*].master_secret_arn)
}

output "redis_primary_endpoint" {
  value = one(module.redis[*].primary_endpoint)
}

output "secret_reader_role_arn" {
  value = one(module.iam[*].role_arn)
}
