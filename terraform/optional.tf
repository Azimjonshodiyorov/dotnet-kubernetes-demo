module "ecr" {
  count  = var.enable_ecr ? 1 : 0
  source = "./modules/ecr"

  repository_names = [for component in ["api", "worker", "frontend"] : format("%s-%s", var.name_prefix, component)]
}

module "rds" {
  count  = var.enable_rds ? 1 : 0
  source = "./modules/rds"

  identifier               = format("%s-postgres", var.name_prefix)
  vpc_id                   = module.vpc.vpc_id
  private_subnet_ids       = module.vpc.private_subnets
  client_security_group_id = module.eks.node_security_group_id
  deletion_protection      = var.rds_deletion_protection
}

module "redis" {
  count  = var.enable_redis ? 1 : 0
  source = "./modules/redis"

  identifier               = format("%s-redis", var.name_prefix)
  vpc_id                   = module.vpc.vpc_id
  private_subnet_ids       = module.vpc.private_subnets
  client_security_group_id = module.eks.node_security_group_id
  auth_token               = var.redis_auth_token
}

module "iam" {
  count  = var.enable_iam ? 1 : 0
  source = "./modules/iam"

  role_name         = format("%s-secret-reader", var.name_prefix)
  oidc_provider_arn = module.eks.oidc_provider_arn
  service_account   = var.iam_service_account
  secret_arns       = var.iam_secret_arns
}
