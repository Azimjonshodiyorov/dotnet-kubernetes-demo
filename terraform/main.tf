terraform {
  required_version = ">= 1.6"
  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 5.0"
    }
  }
}
provider "aws" {
  region = var.region
}
module "vpc" {
  source             = "terraform-aws-modules/vpc/aws"
  version            = "5.19.0"
  name               = "demo"
  cidr               = "10.42.0.0/16"
  azs                = var.azs
  private_subnets    = ["10.42.1.0/24", "10.42.2.0/24"]
  public_subnets     = ["10.42.101.0/24", "10.42.102.0/24"]
  enable_nat_gateway = true
  single_nat_gateway = true
}
module "eks" {
  source                                   = "terraform-aws-modules/eks/aws"
  version                                  = "20.31.6"
  cluster_name                             = "dotnet-demo"
  cluster_endpoint_public_access           = false
  cluster_endpoint_private_access          = true
  vpc_id                                   = module.vpc.vpc_id
  subnet_ids                               = module.vpc.private_subnets
  enable_cluster_creator_admin_permissions = true
  eks_managed_node_groups = {
    demo = {
      instance_types = ["t3.medium"]
      min_size       = 1
      max_size       = 3
      desired_size   = 2
    }
  }
}
