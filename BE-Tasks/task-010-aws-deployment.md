# Task 010: AWS Deployment with Terraform (Free Tier)

## Objective
Deploy the ReadCircle .NET 9 Web API application to AWS using free tier services with Infrastructure as Code (Terraform) for automated deployment and infrastructure management.

## Prerequisites
- ReadCircle application completed (Tasks 001-009)
- AWS Account with free tier access
- AWS CLI installed and configured
- Terraform installed (version 1.5+)
- Docker installed for containerization
- Domain name (optional, for custom domain setup)

## AWS Free Tier Services Used
- **EC2 t2.micro** (750 hours/month) - Application hosting
- **RDS PostgreSQL t3.micro** (750 hours/month) - Database
- **ElastiCache t2.micro** (750 hours/month) - Redis cache
- **Application Load Balancer** (750 hours/month)
- **S3** (5GB storage) - Static assets and Terraform state
- **CloudFront** (50GB data transfer) - CDN
- **Route 53** (50 queries/month) - DNS management
- **VPC** (Free) - Network isolation
- **Certificate Manager** (Free) - SSL certificates

## Tasks

### 10.1 Containerize the Application

#### Create Dockerfile
```dockerfile
# ReadCircle.Api/Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/ReadCircle.Api/ReadCircle.Api.csproj", "ReadCircle.Api/"]
COPY ["src/ReadCircle.Infrastructure/ReadCircle.Infrastructure.csproj", "ReadCircle.Infrastructure/"]
COPY ["src/ReadCircle.Core/ReadCircle.Core.csproj", "ReadCircle.Core/"]
RUN dotnet restore "ReadCircle.Api/ReadCircle.Api.csproj"
COPY src/ .
WORKDIR "/src/ReadCircle.Api"
RUN dotnet build "ReadCircle.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ReadCircle.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ReadCircle.Api.dll"]
```

#### Create .dockerignore
```
# .dockerignore
**/.dockerignore
**/.env
**/.git
**/.gitignore
**/.project
**/.settings
**/.toolstarget
**/.vs
**/.vscode
**/*.*proj.user
**/*.dbmdl
**/*.jfm
**/azds.yaml
**/bin
**/charts
**/docker-compose*
**/Dockerfile*
**/node_modules
**/npm-debug.log
**/obj
**/secrets.dev.yaml
**/values.dev.yaml
LICENSE
README.md
```

#### Create docker-compose.yml for local testing
```yaml
# docker-compose.yml
version: '3.8'

services:
  readcircle-api:
    build:
      context: .
      dockerfile: src/ReadCircle.Api/Dockerfile
    ports:
      - "8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Host=postgres;Database=readcircle;Username=postgres;Password=postgres123
      - Redis__ConnectionString=redis:6379
      - JwtSettings__SecretKey=your-production-secret-key-256-bits-long-change-this
    depends_on:
      - postgres
      - redis
    networks:
      - readcircle-network

  postgres:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=readcircle
      - POSTGRES_USER=postgres
      - POSTGRES_PASSWORD=postgres123
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    networks:
      - readcircle-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - readcircle-network

volumes:
  postgres_data:

networks:
  readcircle-network:
    driver: bridge
```

### 10.2 Create Terraform Infrastructure

#### Directory Structure
```
terraform/
??? main.tf
??? variables.tf
??? outputs.tf
??? versions.tf
??? modules/
?   ??? vpc/
?   ?   ??? main.tf
?   ?   ??? variables.tf
?   ?   ??? outputs.tf
?   ??? security/
?   ?   ??? main.tf
?   ?   ??? variables.tf
?   ?   ??? outputs.tf
?   ??? database/
?   ?   ??? main.tf
?   ?   ??? variables.tf
?   ?   ??? outputs.tf
?   ??? cache/
?   ?   ??? main.tf
?   ?   ??? variables.tf
?   ?   ??? outputs.tf
?   ??? compute/
?   ?   ??? main.tf
?   ?   ??? variables.tf
?   ?   ??? outputs.tf
?   ??? loadbalancer/
?       ??? main.tf
?       ??? variables.tf
?       ??? outputs.tf
??? environments/
?   ??? dev/
?   ?   ??? terraform.tfvars
?   ?   ??? backend.tf
?   ??? prod/
?       ??? terraform.tfvars
?       ??? backend.tf
??? scripts/
    ??? deploy.sh
    ??? destroy.sh
    ??? user-data.sh
```

#### terraform/versions.tf
```hcl
terraform {
  required_version = ">= 1.5"
  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 5.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.1"
    }
    local = {
      source  = "hashicorp/local"
      version = "~> 2.1"
    }
  }
}

provider "aws" {
  region = var.aws_region
  
  default_tags {
    tags = {
      Project     = var.project_name
      Environment = var.environment
      ManagedBy   = "terraform"
    }
  }
}
```

#### terraform/variables.tf
```hcl
variable "aws_region" {
  description = "AWS region"
  type        = string
  default     = "us-east-1"
}

variable "project_name" {
  description = "Name of the project"
  type        = string
  default     = "readcircle"
}

variable "environment" {
  description = "Environment name"
  type        = string
  default     = "dev"
}

variable "vpc_cidr" {
  description = "CIDR block for VPC"
  type        = string
  default     = "10.0.0.0/16"
}

variable "availability_zones" {
  description = "Availability zones"
  type        = list(string)
  default     = ["us-east-1a", "us-east-1b"]
}

variable "public_subnet_cidrs" {
  description = "CIDR blocks for public subnets"
  type        = list(string)
  default     = ["10.0.1.0/24", "10.0.2.0/24"]
}

variable "private_subnet_cidrs" {
  description = "CIDR blocks for private subnets"
  type        = list(string)
  default     = ["10.0.10.0/24", "10.0.20.0/24"]
}

variable "database_subnet_cidrs" {
  description = "CIDR blocks for database subnets"
  type        = list(string)
  default     = ["10.0.30.0/24", "10.0.40.0/24"]
}

variable "instance_type" {
  description = "EC2 instance type"
  type        = string
  default     = "t2.micro"
}

variable "key_pair_name" {
  description = "Name of the EC2 Key Pair"
  type        = string
  default     = "readcircle-key"
}

variable "db_username" {
  description = "Database master username"
  type        = string
  default     = "postgres"
}

variable "db_password" {
  description = "Database master password"
  type        = string
  sensitive   = true
}

variable "openai_api_key" {
  description = "OpenAI API Key"
  type        = string
  sensitive   = true
}

variable "jwt_secret_key" {
  description = "JWT Secret Key"
  type        = string
  sensitive   = true
}

variable "domain_name" {
  description = "Domain name for the application"
  type        = string
  default     = ""
}

variable "enable_https" {
  description = "Enable HTTPS with SSL certificate"
  type        = bool
  default     = false
}
```

#### terraform/main.tf
```hcl
# Data sources
data "aws_ami" "amazon_linux" {
  most_recent = true
  owners      = ["amazon"]

  filter {
    name   = "name"
    values = ["amzn2-ami-hvm-*-x86_64-gp2"]
  }
}

# Random password for database
resource "random_password" "db_password" {
  length  = 16
  special = true
}

# S3 bucket for storing application assets
resource "aws_s3_bucket" "app_assets" {
  bucket = "${var.project_name}-${var.environment}-assets-${random_id.bucket_suffix.hex}"
}

resource "random_id" "bucket_suffix" {
  byte_length = 4
}

resource "aws_s3_bucket_public_access_block" "app_assets" {
  bucket = aws_s3_bucket.app_assets.id

  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

# Modules
module "vpc" {
  source = "./modules/vpc"

  project_name             = var.project_name
  environment              = var.environment
  vpc_cidr                 = var.vpc_cidr
  availability_zones       = var.availability_zones
  public_subnet_cidrs      = var.public_subnet_cidrs
  private_subnet_cidrs     = var.private_subnet_cidrs
  database_subnet_cidrs    = var.database_subnet_cidrs
}

module "security" {
  source = "./modules/security"

  project_name = var.project_name
  environment  = var.environment
  vpc_id       = module.vpc.vpc_id
}

module "database" {
  source = "./modules/database"

  project_name         = var.project_name
  environment          = var.environment
  db_subnet_group_name = module.vpc.database_subnet_group_name
  security_group_ids   = [module.security.database_security_group_id]
  db_username          = var.db_username
  db_password          = coalesce(var.db_password, random_password.db_password.result)
}

module "cache" {
  source = "./modules/cache"

  project_name         = var.project_name
  environment          = var.environment
  subnet_group_name    = module.vpc.cache_subnet_group_name
  security_group_ids   = [module.security.cache_security_group_id]
}

module "compute" {
  source = "./modules/compute"

  project_name               = var.project_name
  environment                = var.environment
  ami_id                     = data.aws_ami.amazon_linux.id
  instance_type              = var.instance_type
  key_pair_name              = var.key_pair_name
  subnet_ids                 = module.vpc.private_subnet_ids
  security_group_ids         = [module.security.app_security_group_id]
  database_endpoint          = module.database.endpoint
  database_name              = module.database.database_name
  database_username          = var.db_username
  database_password          = coalesce(var.db_password, random_password.db_password.result)
  redis_endpoint             = module.cache.endpoint
  openai_api_key             = var.openai_api_key
  jwt_secret_key             = var.jwt_secret_key
  s3_bucket_name             = aws_s3_bucket.app_assets.bucket
}

module "loadbalancer" {
  source = "./modules/loadbalancer"

  project_name           = var.project_name
  environment            = var.environment
  vpc_id                 = module.vpc.vpc_id
  public_subnet_ids      = module.vpc.public_subnet_ids
  security_group_ids     = [module.security.alb_security_group_id]
  target_group_targets   = module.compute.instance_ids
  domain_name            = var.domain_name
  enable_https           = var.enable_https
}
```

#### terraform/modules/vpc/main.tf
```hcl
# VPC
resource "aws_vpc" "main" {
  cidr_block           = var.vpc_cidr
  enable_dns_hostnames = true
  enable_dns_support   = true

  tags = {
    Name = "${var.project_name}-${var.environment}-vpc"
  }
}

# Internet Gateway
resource "aws_internet_gateway" "main" {
  vpc_id = aws_vpc.main.id

  tags = {
    Name = "${var.project_name}-${var.environment}-igw"
  }
}

# Public Subnets
resource "aws_subnet" "public" {
  count                   = length(var.public_subnet_cidrs)
  vpc_id                  = aws_vpc.main.id
  cidr_block              = var.public_subnet_cidrs[count.index]
  availability_zone       = var.availability_zones[count.index]
  map_public_ip_on_launch = true

  tags = {
    Name = "${var.project_name}-${var.environment}-public-subnet-${count.index + 1}"
    Type = "Public"
  }
}

# Private Subnets
resource "aws_subnet" "private" {
  count             = length(var.private_subnet_cidrs)
  vpc_id            = aws_vpc.main.id
  cidr_block        = var.private_subnet_cidrs[count.index]
  availability_zone = var.availability_zones[count.index]

  tags = {
    Name = "${var.project_name}-${var.environment}-private-subnet-${count.index + 1}"
    Type = "Private"
  }
}

# Database Subnets
resource "aws_subnet" "database" {
  count             = length(var.database_subnet_cidrs)
  vpc_id            = aws_vpc.main.id
  cidr_block        = var.database_subnet_cidrs[count.index]
  availability_zone = var.availability_zones[count.index]

  tags = {
    Name = "${var.project_name}-${var.environment}-database-subnet-${count.index + 1}"
    Type = "Database"
  }
}

# NAT Gateway (for private subnet internet access)
resource "aws_eip" "nat" {
  count  = length(var.public_subnet_cidrs)
  domain = "vpc"

  tags = {
    Name = "${var.project_name}-${var.environment}-nat-eip-${count.index + 1}"
  }

  depends_on = [aws_internet_gateway.main]
}

resource "aws_nat_gateway" "main" {
  count         = length(var.public_subnet_cidrs)
  allocation_id = aws_eip.nat[count.index].id
  subnet_id     = aws_subnet.public[count.index].id

  tags = {
    Name = "${var.project_name}-${var.environment}-nat-gateway-${count.index + 1}"
  }

  depends_on = [aws_internet_gateway.main]
}

# Route Tables
resource "aws_route_table" "public" {
  vpc_id = aws_vpc.main.id

  route {
    cidr_block = "0.0.0.0/0"
    gateway_id = aws_internet_gateway.main.id
  }

  tags = {
    Name = "${var.project_name}-${var.environment}-public-rt"
  }
}

resource "aws_route_table" "private" {
  count  = length(var.private_subnet_cidrs)
  vpc_id = aws_vpc.main.id

  route {
    cidr_block     = "0.0.0.0/0"
    nat_gateway_id = aws_nat_gateway.main[count.index].id
  }

  tags = {
    Name = "${var.project_name}-${var.environment}-private-rt-${count.index + 1}"
  }
}

# Route Table Associations
resource "aws_route_table_association" "public" {
  count          = length(var.public_subnet_cidrs)
  subnet_id      = aws_subnet.public[count.index].id
  route_table_id = aws_route_table.public.id
}

resource "aws_route_table_association" "private" {
  count          = length(var.private_subnet_cidrs)
  subnet_id      = aws_subnet.private[count.index].id
  route_table_id = aws_route_table.private[count.index].id
}

# Database Subnet Group
resource "aws_db_subnet_group" "database" {
  name       = "${var.project_name}-${var.environment}-db-subnet-group"
  subnet_ids = aws_subnet.database[*].id

  tags = {
    Name = "${var.project_name}-${var.environment}-db-subnet-group"
  }
}

# Cache Subnet Group
resource "aws_elasticache_subnet_group" "cache" {
  name       = "${var.project_name}-${var.environment}-cache-subnet-group"
  subnet_ids = aws_subnet.private[*].id
}
```

#### terraform/modules/security/main.tf
```hcl
# Application Load Balancer Security Group
resource "aws_security_group" "alb" {
  name_prefix = "${var.project_name}-${var.environment}-alb-"
  vpc_id      = var.vpc_id

  ingress {
    description = "HTTP"
    from_port   = 80
    to_port     = 80
    protocol    = "tcp"
    cidr_blocks = ["0.0.0.0/0"]
  }

  ingress {
    description = "HTTPS"
    from_port   = 443
    to_port     = 443
    protocol    = "tcp"
    cidr_blocks = ["0.0.0.0/0"]
  }

  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }

  tags = {
    Name = "${var.project_name}-${var.environment}-alb-sg"
  }
}

# Application Security Group
resource "aws_security_group" "app" {
  name_prefix = "${var.project_name}-${var.environment}-app-"
  vpc_id      = var.vpc_id

  ingress {
    description     = "HTTP from ALB"
    from_port       = 8080
    to_port         = 8080
    protocol        = "tcp"
    security_groups = [aws_security_group.alb.id]
  }

  ingress {
    description = "SSH"
    from_port   = 22
    to_port     = 22
    protocol    = "tcp"
    cidr_blocks = ["10.0.0.0/16"]
  }

  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }

  tags = {
    Name = "${var.project_name}-${var.environment}-app-sg"
  }
}

# Database Security Group
resource "aws_security_group" "database" {
  name_prefix = "${var.project_name}-${var.environment}-db-"
  vpc_id      = var.vpc_id

  ingress {
    description     = "PostgreSQL from App"
    from_port       = 5432
    to_port         = 5432
    protocol        = "tcp"
    security_groups = [aws_security_group.app.id]
  }

  tags = {
    Name = "${var.project_name}-${var.environment}-db-sg"
  }
}

# Cache Security Group
resource "aws_security_group" "cache" {
  name_prefix = "${var.project_name}-${var.environment}-cache-"
  vpc_id      = var.vpc_id

  ingress {
    description     = "Redis from App"
    from_port       = 6379
    to_port         = 6379
    protocol        = "tcp"
    security_groups = [aws_security_group.app.id]
  }

  tags = {
    Name = "${var.project_name}-${var.environment}-cache-sg"
  }
}
```

#### terraform/modules/database/main.tf
```hcl
# RDS PostgreSQL Instance
resource "aws_db_instance" "main" {
  identifier             = "${var.project_name}-${var.environment}-db"
  allocated_storage      = 20
  max_allocated_storage  = 100
  storage_type           = "gp2"
  engine                 = "postgres"
  engine_version         = "15.4"
  instance_class         = "db.t3.micro"
  db_name                = "readcircle"
  username               = var.db_username
  password               = var.db_password
  
  vpc_security_group_ids = var.security_group_ids
  db_subnet_group_name   = var.db_subnet_group_name
  
  backup_retention_period = 7
  backup_window          = "03:00-04:00"
  maintenance_window     = "sun:04:00-sun:05:00"
  
  skip_final_snapshot = true
  deletion_protection = false
  
  performance_insights_enabled = false
  monitoring_interval         = 0
  
  tags = {
    Name = "${var.project_name}-${var.environment}-database"
  }
}
```

#### terraform/modules/cache/main.tf
```hcl
# ElastiCache Redis Instance
resource "aws_elasticache_cluster" "main" {
  cluster_id           = "${var.project_name}-${var.environment}-cache"
  engine               = "redis"
  node_type            = "cache.t2.micro"
  num_cache_nodes      = 1
  parameter_group_name = "default.redis7"
  port                 = 6379
  subnet_group_name    = var.subnet_group_name
  security_group_ids   = var.security_group_ids

  tags = {
    Name = "${var.project_name}-${var.environment}-cache"
  }
}
```

#### terraform/modules/compute/main.tf
```hcl
# IAM Role for EC2
resource "aws_iam_role" "ec2_role" {
  name = "${var.project_name}-${var.environment}-ec2-role"

  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Action = "sts:AssumeRole"
        Effect = "Allow"
        Principal = {
          Service = "ec2.amazonaws.com"
        }
      }
    ]
  })
}

# IAM Policy for S3 and CloudWatch
resource "aws_iam_role_policy" "ec2_policy" {
  name = "${var.project_name}-${var.environment}-ec2-policy"
  role = aws_iam_role.ec2_role.id

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Effect = "Allow"
        Action = [
          "s3:GetObject",
          "s3:PutObject",
          "s3:DeleteObject"
        ]
        Resource = [
          "arn:aws:s3:::${var.s3_bucket_name}/*"
        ]
      },
      {
        Effect = "Allow"
        Action = [
          "logs:CreateLogGroup",
          "logs:CreateLogStream",
          "logs:PutLogEvents"
        ]
        Resource = "*"
      }
    ]
  })
}

resource "aws_iam_instance_profile" "ec2_profile" {
  name = "${var.project_name}-${var.environment}-ec2-profile"
  role = aws_iam_role.ec2_role.name
}

# User Data Script
locals {
  user_data = base64encode(templatefile("${path.module}/../../../scripts/user-data.sh", {
    database_endpoint  = var.database_endpoint
    database_name      = var.database_name
    database_username  = var.database_username
    database_password  = var.database_password
    redis_endpoint     = var.redis_endpoint
    openai_api_key     = var.openai_api_key
    jwt_secret_key     = var.jwt_secret_key
    s3_bucket_name     = var.s3_bucket_name
    environment        = var.environment
  }))
}

# Launch Template
resource "aws_launch_template" "app" {
  name_prefix   = "${var.project_name}-${var.environment}-"
  image_id      = var.ami_id
  instance_type = var.instance_type
  key_name      = var.key_pair_name

  vpc_security_group_ids = var.security_group_ids

  iam_instance_profile {
    name = aws_iam_instance_profile.ec2_profile.name
  }

  user_data = local.user_data

  tag_specifications {
    resource_type = "instance"
    tags = {
      Name = "${var.project_name}-${var.environment}-app"
    }
  }
}

# Auto Scaling Group
resource "aws_autoscaling_group" "app" {
  name                = "${var.project_name}-${var.environment}-asg"
  vpc_zone_identifier = var.subnet_ids
  target_group_arns   = [aws_lb_target_group.app.arn]
  health_check_type   = "ELB"
  health_check_grace_period = 300

  min_size         = 1
  max_size         = 2
  desired_capacity = 1

  launch_template {
    id      = aws_launch_template.app.id
    version = "$Latest"
  }

  tag {
    key                 = "Name"
    value               = "${var.project_name}-${var.environment}-asg"
    propagate_at_launch = false
  }
}

# Target Group for Load Balancer
resource "aws_lb_target_group" "app" {
  name     = "${var.project_name}-${var.environment}-tg"
  port     = 8080
  protocol = "HTTP"
  vpc_id   = var.vpc_id

  health_check {
    enabled             = true
    healthy_threshold   = 2
    interval            = 30
    matcher             = "200"
    path                = "/health"
    port                = "traffic-port"
    protocol            = "HTTP"
    timeout             = 5
    unhealthy_threshold = 2
  }
}
```

#### terraform/scripts/user-data.sh
```bash
#!/bin/bash
yum update -y

# Install Docker
yum install -y docker
systemctl start docker
systemctl enable docker
usermod -a -G docker ec2-user

# Install Docker Compose
curl -L "https://github.com/docker/compose/releases/latest/download/docker-compose-$(uname -s)-$(uname -m)" -o /usr/local/bin/docker-compose
chmod +x /usr/local/bin/docker-compose

# Install CloudWatch agent
yum install -y amazon-cloudwatch-agent

# Create application directory
mkdir -p /opt/readcircle
cd /opt/readcircle

# Create docker-compose.yml
cat > docker-compose.yml << EOF
version: '3.8'

services:
  readcircle-api:
    image: your-dockerhub-username/readcircle-api:latest
    ports:
      - "8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Host=${database_endpoint};Database=${database_name};Username=${database_username};Password=${database_password}
      - Redis__ConnectionString=${redis_endpoint}:6379
      - OpenAI__ApiKey=${openai_api_key}
      - JwtSettings__SecretKey=${jwt_secret_key}
      - AWS__S3BucketName=${s3_bucket_name}
      - AWS__Region=us-east-1
    restart: unless-stopped
    logging:
      driver: awslogs
      options:
        awslogs-group: /aws/ec2/readcircle
        awslogs-region: us-east-1
        awslogs-stream: ${environment}
EOF

# Create CloudWatch log group
aws logs create-log-group --log-group-name /aws/ec2/readcircle --region us-east-1 || true

# Start the application
docker-compose up -d

# Create systemd service for auto-restart
cat > /etc/systemd/system/readcircle.service << EOF
[Unit]
Description=ReadCircle Application
Requires=docker.service
After=docker.service

[Service]
Type=oneshot
RemainAfterExit=yes
WorkingDirectory=/opt/readcircle
ExecStart=/usr/local/bin/docker-compose up -d
ExecStop=/usr/local/bin/docker-compose down
TimeoutStartSec=0

[Install]
WantedBy=multi-user.target
EOF

systemctl enable readcircle.service
```

### 10.3 Create CI/CD Pipeline

#### .github/workflows/deploy.yml
```yaml
name: Deploy to AWS

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

env:
  AWS_REGION: us-east-1
  ECR_REPOSITORY: readcircle-api

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v4
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '9.0.x'
    
    - name: Restore dependencies
      run: dotnet restore
    
    - name: Build
      run: dotnet build --no-restore
    
    - name: Test
      run: dotnet test --no-build --verbosity normal

  build-and-push:
    needs: test
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    
    steps:
    - name: Checkout
      uses: actions/checkout@v4

    - name: Configure AWS credentials
      uses: aws-actions/configure-aws-credentials@v4
      with:
        aws-access-key-id: ${{ secrets.AWS_ACCESS_KEY_ID }}
        aws-secret-access-key: ${{ secrets.AWS_SECRET_ACCESS_KEY }}
        aws-region: ${{ env.AWS_REGION }}

    - name: Login to Amazon ECR
      id: login-ecr
      uses: aws-actions/amazon-ecr-login@v2

    - name: Build, tag, and push image to Amazon ECR
      id: build-image
      env:
        ECR_REGISTRY: ${{ steps.login-ecr.outputs.registry }}
        IMAGE_TAG: ${{ github.sha }}
      run: |
        docker build -t $ECR_REGISTRY/$ECR_REPOSITORY:$IMAGE_TAG -f src/ReadCircle.Api/Dockerfile .
        docker push $ECR_REGISTRY/$ECR_REPOSITORY:$IMAGE_TAG
        echo "image=$ECR_REGISTRY/$ECR_REPOSITORY:$IMAGE_TAG" >> $GITHUB_OUTPUT

  deploy:
    needs: build-and-push
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    
    steps:
    - name: Checkout
      uses: actions/checkout@v4

    - name: Configure AWS credentials
      uses: aws-actions/configure-aws-credentials@v4
      with:
        aws-access-key-id: ${{ secrets.AWS_ACCESS_KEY_ID }}
        aws-secret-access-key: ${{ secrets.AWS_SECRET_ACCESS_KEY }}
        aws-region: ${{ env.AWS_REGION }}

    - name: Setup Terraform
      uses: hashicorp/setup-terraform@v3

    - name: Terraform Init
      working-directory: terraform
      run: terraform init

    - name: Terraform Plan
      working-directory: terraform
      run: terraform plan -var="db_password=${{ secrets.DB_PASSWORD }}" -var="openai_api_key=${{ secrets.OPENAI_API_KEY }}" -var="jwt_secret_key=${{ secrets.JWT_SECRET_KEY }}"

    - name: Terraform Apply
      working-directory: terraform
      run: terraform apply -auto-approve -var="db_password=${{ secrets.DB_PASSWORD }}" -var="openai_api_key=${{ secrets.OPENAI_API_KEY }}" -var="jwt_secret_key=${{ secrets.JWT_SECRET_KEY }}"
```

### 10.4 Production Configuration

#### src/ReadCircle.Api/appsettings.Production.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=#{DatabaseEndpoint}#;Database=readcircle;Username=#{DatabaseUsername}#;Password=#{DatabasePassword}#"
  },
  "JwtSettings": {
    "SecretKey": "#{JwtSecretKey}#",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7,
    "Issuer": "ReadCircle",
    "Audience": "ReadCircle-Users"
  },
  "CorsSettings": {
    "AllowedOrigins": [
      "https://readcircle.com",
      "https://www.readcircle.com"
    ],
    "AllowCredentials": true
  },
  "Redis": {
    "ConnectionString": "#{RedisEndpoint}#:6379",
    "Database": 0,
    "KeyPrefix": "readcircle:",
    "DefaultExpiration": "01:00:00"
  },
  "OpenAI": {
    "ApiKey": "#{OpenAIApiKey}#",
    "Model": "gpt-4-turbo-preview",
    "MaxTokens": 1000,
    "Temperature": 0.7,
    "MonthlyBudget": 50.0,
    "MaxRequestsPerUser": 10,
    "RequestCooldown": "00:05:00",
    "EnableCostTracking": true,
    "Organization": ""
  },
  "AWS": {
    "S3BucketName": "#{S3BucketName}#",
    "Region": "us-east-1"
  },
  "RateLimiting": {
    "GeneralRequests": {
      "PermitLimit": 100,
      "Window": "00:01:00"
    },
    "AuthRequests": {
      "PermitLimit": 20,
      "Window": "00:01:00"
    },
    "RecommendationRequests": {
      "PermitLimit": 50,
      "Window": "00:01:00"
    }
  },
  "Serilog": {
    "MinimumLevel": "Warning",
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "AWS",
        "Args": {
          "region": "us-east-1",
          "logGroup": "/aws/ec2/readcircle"
        }
      }
    ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### 10.5 Deployment Scripts

#### terraform/scripts/deploy.sh
```bash
#!/bin/bash

set -e

ENVIRONMENT=${1:-dev}
AWS_REGION=${2:-us-east-1}

echo "Deploying ReadCircle to AWS ($ENVIRONMENT environment)..."

# Check if required tools are installed
command -v terraform >/dev/null 2>&1 || { echo "Terraform is required but not installed. Aborting." >&2; exit 1; }
command -v aws >/dev/null 2>&1 || { echo "AWS CLI is required but not installed. Aborting." >&2; exit 1; }

# Check AWS credentials
aws sts get-caller-identity > /dev/null || { echo "AWS credentials not configured. Aborting." >&2; exit 1; }

# Navigate to environment directory
cd "environments/$ENVIRONMENT"

# Initialize Terraform
terraform init

# Plan deployment
terraform plan -out=tfplan

# Apply deployment
echo "Do you want to apply this plan? (yes/no)"
read -r response
if [[ "$response" == "yes" ]]; then
    terraform apply tfplan
    echo "Deployment completed successfully!"
else
    echo "Deployment cancelled."
    rm -f tfplan
    exit 1
fi

rm -f tfplan
```

#### terraform/scripts/destroy.sh
```bash
#!/bin/bash

set -e

ENVIRONMENT=${1:-dev}

echo "Destroying ReadCircle infrastructure ($ENVIRONMENT environment)..."

# Navigate to environment directory
cd "environments/$ENVIRONMENT"

# Plan destruction
terraform plan -destroy

# Confirm destruction
echo "Are you sure you want to destroy all resources? This action cannot be undone. (yes/no)"
read -r response
if [[ "$response" == "yes" ]]; then
    terraform destroy -auto-approve
    echo "Infrastructure destroyed successfully!"
else
    echo "Destruction cancelled."
    exit 1
fi
```

### 10.6 Monitoring and Logging

#### terraform/modules/monitoring/main.tf
```hcl
# CloudWatch Log Group
resource "aws_cloudwatch_log_group" "app_logs" {
  name              = "/aws/ec2/readcircle"
  retention_in_days = 14

  tags = {
    Name = "${var.project_name}-${var.environment}-logs"
  }
}

# CloudWatch Alarms
resource "aws_cloudwatch_metric_alarm" "high_cpu" {
  alarm_name          = "${var.project_name}-${var.environment}-high-cpu"
  comparison_operator = "GreaterThanThreshold"
  evaluation_periods  = "2"
  metric_name         = "CPUUtilization"
  namespace           = "AWS/EC2"
  period              = "300"
  statistic           = "Average"
  threshold           = "80"
  alarm_description   = "This metric monitors ec2 cpu utilization"
  alarm_actions       = [aws_sns_topic.alerts.arn]

  dimensions = {
    AutoScalingGroupName = var.autoscaling_group_name
  }
}

resource "aws_cloudwatch_metric_alarm" "high_db_cpu" {
  alarm_name          = "${var.project_name}-${var.environment}-high-db-cpu"
  comparison_operator = "GreaterThanThreshold"
  evaluation_periods  = "2"
  metric_name         = "CPUUtilization"
  namespace           = "AWS/RDS"
  period              = "300"
  statistic           = "Average"
  threshold           = "80"
  alarm_description   = "This metric monitors RDS cpu utilization"
  alarm_actions       = [aws_sns_topic.alerts.arn]

  dimensions = {
    DBInstanceIdentifier = var.db_instance_identifier
  }
}

# SNS Topic for alerts
resource "aws_sns_topic" "alerts" {
  name = "${var.project_name}-${var.environment}-alerts"
}

resource "aws_sns_topic_subscription" "email_alerts" {
  count     = var.alert_email != "" ? 1 : 0
  topic_arn = aws_sns_topic.alerts.arn
  protocol  = "email"
  endpoint  = var.alert_email
}
```

### 10.7 Cost Optimization

#### terraform/modules/cost-optimization/main.tf
```hcl
# Auto Scaling Schedule (Scale down during non-business hours)
resource "aws_autoscaling_schedule" "scale_down" {
  scheduled_action_name  = "${var.project_name}-${var.environment}-scale-down"
  min_size               = 0
  max_size               = 1
  desired_capacity       = 0
  recurrence             = "0 22 * * *"  # 10 PM UTC
  auto_scaling_group_name = var.autoscaling_group_name
}

resource "aws_autoscaling_schedule" "scale_up" {
  scheduled_action_name  = "${var.project_name}-${var.environment}-scale-up"
  min_size               = 1
  max_size               = 2
  desired_capacity       = 1
  recurrence             = "0 6 * * *"   # 6 AM UTC
  auto_scaling_group_name = var.autoscaling_group_name
}

# Budget Alert
resource "aws_budgets_budget" "monthly" {
  name         = "${var.project_name}-${var.environment}-monthly-budget"
  budget_type  = "COST"
  limit_amount = "20"
  limit_unit   = "USD"
  time_unit    = "MONTHLY"

  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                 = 80
    threshold_type            = "PERCENTAGE"
    notification_type         = "ACTUAL"
    subscriber_email_addresses = [var.alert_email]
  }

  notification {
    comparison_operator        = "GREATER_THAN"
    threshold                 = 100
    threshold_type            = "PERCENTAGE"
    notification_type          = "FORECASTED"
    subscriber_email_addresses = [var.alert_email]
  }
}
```

## Acceptance Criteria
- [ ] Application successfully containerized with Docker
- [ ] Terraform infrastructure code creates all required AWS resources
- [ ] RDS PostgreSQL instance running and accessible
- [ ] ElastiCache Redis instance running and accessible
- [ ] EC2 instances deployed with application running
- [ ] Application Load Balancer distributing traffic
- [ ] Security groups properly configured
- [ ] CI/CD pipeline deploying application automatically
- [ ] Monitoring and alerting configured
- [ ] SSL certificate (if domain provided) working
- [ ] Application accessible via load balancer URL
- [ ] Health checks passing
- [ ] Cost optimization measures implemented
- [ ] All infrastructure within AWS free tier limits

## Post-Deployment Tasks
1. **Domain Configuration** (if applicable)
   - Configure Route 53 hosted zone
   - Update DNS records
   - Verify SSL certificate

2. **Monitoring Setup**
   - Configure CloudWatch dashboards
   - Set up log aggregation
   - Configure alerts and notifications

3. **Security Hardening**
   - Review security group rules
   - Enable AWS Config
   - Set up AWS CloudTrail

4. **Backup Strategy**
   - Configure RDS automated backups
   - Set up S3 bucket versioning
   - Document disaster recovery procedures

5. **Performance Optimization**
   - Monitor application performance
   - Optimize database queries
   - Configure CDN for static assets

## Estimated Cost (Monthly)
- **EC2 t2.micro**: $0 (750 hours free tier)
- **RDS t3.micro**: $0 (750 hours free tier)
- **ElastiCache t2.micro**: $0 (750 hours free tier)
- **ALB**: $0 (750 hours free tier)
- **Data Transfer**: $0 (15GB free tier)
- **S3**: $0 (5GB free tier)
- **CloudWatch**: ~$3-5 (logs and metrics)

**Total Estimated Cost**: $3-5/month within free tier limits

## Next Steps
- Task 011: Frontend Deployment and Integration
- Task 012: Production Monitoring and Alerting
- Task 013: Backup and Disaster Recovery

## Estimated Time
8-12 hours

## References
- [AWS Free Tier Documentation](https://aws.amazon.com/free/)
- [Terraform AWS Provider](https://registry.terraform.io/providers/hashicorp/aws/latest/docs)
- [Docker Best Practices](https://docs.docker.com/develop/dev-best-practices/)
- [AWS Well-Architected Framework](https://aws.amazon.com/architecture/well-architected/)