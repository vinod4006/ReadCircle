# Dev Environment configuration
aws_region      = "us-east-1"  # Change to your preferred region
environment     = "dev"
app_name        = "readcircle"
db_name         = "readcircle"
db_username     = "postgres"
ec2_instance_type = "t3.micro" # Updated to confirmed free tier eligible instance

# Leave these commented out and provide them via CLI or environment variables
# db_password   = "your-secure-password"
# jwt_secret    = "your-secure-jwt-secret"