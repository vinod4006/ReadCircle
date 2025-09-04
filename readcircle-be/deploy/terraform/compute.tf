# EC2 resources

# Create IAM role for EC2
resource "aws_iam_role" "ec2_role" {
  name = "${var.app_name}-ec2-role-${var.environment}"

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

# Create IAM instance profile
resource "aws_iam_instance_profile" "ec2_profile" {
  name = "${var.app_name}-ec2-profile-${var.environment}"
  role = aws_iam_role.ec2_role.name
}

# Create EC2 key pair for SSH access
resource "aws_key_pair" "app_key_pair" {
  key_name   = "${var.app_name}-key-${var.environment}"
  public_key = file(var.public_key_path)
}

# User data script to setup the application
locals {
  user_data = <<-EOF
    #!/bin/bash
    # Update system packages
    apt-get update
    apt-get upgrade -y
    
    # Install required packages
    apt-get install -y apt-transport-https ca-certificates curl software-properties-common gnupg lsb-release unzip
    
    # Install .NET SDK using Microsoft's repository
    # Add Microsoft package repository
    wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
    dpkg -i packages-microsoft-prod.deb
    rm packages-microsoft-prod.deb
    
    # Install .NET 8 Runtime (compatible with .NET 9 published apps)
    apt-get update
    apt-get install -y dotnet-runtime-8.0 aspnetcore-runtime-8.0
    
    # Verify installation
    dotnet --info
    
    # Install Nginx
    apt-get install -y nginx
    systemctl start nginx
    systemctl enable nginx
    
    # Install Redis
    apt-get install -y redis-server
    systemctl start redis-server
    systemctl enable redis-server
    
    # Create app directory
    mkdir -p /var/www/readcircle
    
    # Create a service file for the application
    cat > /etc/systemd/system/readcircle.service << 'SERVICEEOF'
    [Unit]
    Description=ReadCircle API Service
    After=network.target postgresql.service redis-server.service

    [Service]
    WorkingDirectory=/var/www/readcircle
    ExecStart=/usr/bin/dotnet /var/www/readcircle/ReadCircle.Api.dll
    Restart=always
    RestartSec=10
    SyslogIdentifier=readcircle
    User=www-data
    Environment=ASPNETCORE_ENVIRONMENT=Production
    Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
    Environment=ConnectionStrings__DefaultConnection=Host=${aws_db_instance.postgres.address};Database=${var.db_name};Username=${var.db_username};Password=${var.db_password}
    Environment=Redis__ConnectionString=localhost:6379
    Environment=JwtSettings__SecretKey=${var.jwt_secret}
    Environment=Logging__LogLevel__Default=Information
    Environment=ASPNETCORE_URLS=http://localhost:5000
    Environment=DOTNET_ROOT=/usr/share/dotnet

    [Install]
    WantedBy=multi-user.target
    SERVICEEOF
    
    # Configure Nginx as a reverse proxy
    cat > /etc/nginx/sites-available/readcircle << 'NGINXEOF'
    server {
        listen 80;
        server_name_;
        
        location / {
            proxy_pass http://localhost:5000;
            proxy_http_version 1.1;
            proxy_set_header Upgrade $http_upgrade;
            proxy_set_header Connection keep-alive;
            proxy_set_header Host $host;
            proxy_cache_bypass $http_upgrade;
            proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
            proxy_set_header X-Forwarded-Proto $scheme;
        }
    }
    NGINXEOF
    
    # Enable the Nginx site and reload
    ln -s /etc/nginx/sites-available/readcircle /etc/nginx/sites-enabled/
    rm -f /etc/nginx/sites-enabled/default
    systemctl reload nginx
    
    # Set permissions for app directory (will be populated later)
    mkdir -p /var/www/readcircle
    chown -R www-data:www-data /var/www/readcircle
    
    # Create a placeholder to indicate setup is complete
    touch /var/www/readcircle/setup_complete
  EOF
}

# Create EC2 instance
resource "aws_instance" "app_server" {
  ami                    = "ami-0c7217cdde317cfec" # Ubuntu 22.04 LTS - change this to match your region
  instance_type          = var.ec2_instance_type
  key_name               = aws_key_pair.app_key_pair.key_name
  subnet_id              = aws_subnet.public_subnet_1.id
  vpc_security_group_ids = [aws_security_group.ec2_sg.id]
  iam_instance_profile   = aws_iam_instance_profile.ec2_profile.name
  user_data              = local.user_data

  root_block_device {
    volume_size           = 8
    volume_type           = "gp2"
    delete_on_termination = true
  }

  tags = {
    Name = "${var.app_name}-server-${var.environment}"
  }
}