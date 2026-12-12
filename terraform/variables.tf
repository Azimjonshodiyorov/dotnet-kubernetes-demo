variable "region" {
  type = string
  default = "eu-central-1"
}
variable "azs" {
  type = list(string)
  default = ["eu-central-1a", "eu-central-1b"]
  validation {
    condition = length(var.azs) == 2
    error_message = "Provide exactly two availability zones."
  }
}
