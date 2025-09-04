# Elastic IP for EC2 instance
resource "aws_eip" "app_eip" {
  instance = aws_instance.app_server.id
  domain   = "vpc"
  
  tags = {
    Name = "${var.app_name}-eip-${var.environment}"
  }
}

# Application secrets stored in SSM Parameter Store
resource "aws_ssm_parameter" "db_password" {
  name      = "/${var.app_name}/${var.environment}/db/password"
  type      = "SecureString"
  value     = var.db_password
  overwrite = true
}

resource "aws_ssm_parameter" "jwt_secret" {
  name      = "/${var.app_name}/${var.environment}/jwt/secret"
  type      = "SecureString"
  value     = var.jwt_secret
  overwrite = true
}