# ReadCircle AWS Deployment Guide

This guide provides step-by-step instructions for deploying the ReadCircle API to AWS using Terraform, targeting the AWS Free Tier services.

## Prerequisites

Before you begin, ensure you have:

1. [AWS CLI](https://aws.amazon.com/cli/) installed and configured
2. [Terraform](https://www.terraform.io/downloads.html) (v1.2.0 or later) installed
3. [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) installed
4. An AWS account with Free Tier access
5. SSH key pair for secure access to EC2 instances

## Step 1: Configure AWS Credentials

Set up your AWS credentials by running:

```bash
aws configure
```

Or set the following environment variables:

### For Windows:
```cmd
set AWS_ACCESS_KEY_ID=your-access-key
set AWS_SECRET_ACCESS_KEY=your-secret-key
set AWS_DEFAULT_REGION=us-east-1
```

### For Linux/macOS:
```bash
export AWS_ACCESS_KEY_ID="your-access-key"
export AWS_SECRET_ACCESS_KEY="your-secret-key"
export AWS_DEFAULT_REGION="us-east-1"
```

## Step 2: Generate SSH Key Pair (if not already done)

### For Windows:
Use PuTTYgen or run the following in Git Bash:
```bash
ssh-keygen -t rsa -b 2048
```

### For Linux/macOS:
```bash
ssh-keygen -t rsa -b 2048
```

This will create a public/private key pair in the ~/.ssh directory.

## Step 3: Customize the Deployment Configuration

Review and update the following files as needed:

- `deploy/terraform/terraform.tfvars`: Update AWS region and other settings
- `deploy/terraform/variables.tf`: Configure variables with appropriate defaults

## Step 4: Build and Package the Application

### For Windows:
Run the PowerShell deployment script:

```powershell
# Navigate to project root
cd C:\path\to\readcircle-be

# Build the application
dotnet publish src/ReadCircle.Api/ReadCircle.Api.csproj -c Release -o deploy/publish

# Create deployment package
Compress-Archive -Path deploy/publish/* -DestinationPath deploy/deploy_package.zip -Force
```

### For Linux/macOS:
Run the deployment script:

```bash
chmod +x deploy/deploy.sh
./deploy/deploy.sh
```

This will:
1. Build the ReadCircle API application
2. Package it into a ZIP file for deployment

## Step 5: Initialize and Apply Terraform Configuration

```bash
cd deploy/terraform
terraform init
```

Review the deployment plan:

```bash
terraform plan -var "db_password=your-secure-password" -var "jwt_secret=your-secure-jwt-secret"
```

Apply the configuration to create the AWS resources:

```bash
terraform apply -var "db_password=your-secure-password" -var "jwt_secret=your-secure-jwt-secret"
```

This will create:
- VPC with public and private subnets
- Security groups for EC2 and RDS
- RDS PostgreSQL instance (Free Tier eligible db.t3.micro)
- EC2 instance (Free Tier eligible t2.micro)
- Elastic IP address
- All necessary networking components

## Step 6: Deploy the Application to EC2

After Terraform completes, note the EC2 public IP address from the output.

### For Windows:
Use an SCP client like WinSCP or run in PowerShell (with OpenSSH installed):
```powershell
scp -i C:\path\to\.ssh\id_rsa deploy/deploy_package.zip ubuntu@EC2_PUBLIC_IP:/tmp/
```

### For Linux/macOS:
```bash
scp -i ~/.ssh/id_rsa deploy/deploy_package.zip ubuntu@EC2_PUBLIC_IP:/tmp/
```

SSH into the EC2 instance:

### For Windows:
Use PuTTY or run in PowerShell (with OpenSSH installed):
```powershell
ssh -i C:\path\to\.ssh\id_rsa ubuntu@EC2_PUBLIC_IP
```

### For Linux/macOS:
```bash
ssh -i ~/.ssh/id_rsa ubuntu@EC2_PUBLIC_IP
```

Extract and deploy the application:

```bash
# Extract the application
sudo unzip /tmp/deploy_package.zip -d /var/www/readcircle/

# Ensure correct permissions
sudo chown -R www-data:www-data /var/www/readcircle

# Verify .NET is installed
dotnet --info

# If dotnet command is not found, install it using apt:
if ! command -v dotnet &> /dev/null; then
  # Add Microsoft package repository
  wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
  sudo dpkg -i packages-microsoft-prod.deb
  rm packages-microsoft-prod.deb
  
  # Install .NET 8 Runtime (compatible with .NET 9 published apps)
  sudo apt-get update
  sudo apt-get install -y dotnet-runtime-8.0 aspnetcore-runtime-8.0
fi

# Update service configuration to use system-wide dotnet
sudo sed -i 's|/home/ubuntu/.dotnet/dotnet|/usr/bin/dotnet|g' /etc/systemd/system/readcircle.service

# Add ASPNETCORE_URLS environment variable if not present
if ! grep -q "ASPNETCORE_URLS" /etc/systemd/system/readcircle.service; then
  sudo sed -i '/\[Service\]/a Environment=ASPNETCORE_URLS=http://localhost:5000' /etc/systemd/system/readcircle.service
fi

# Reload and restart
sudo systemctl daemon-reload
sudo systemctl restart readcircle
```

## Step 7: Verify the Deployment

Check if the service is running:

```bash
sudo systemctl status readcircle
```

Access the API at:
- HTTP: `http://EC2_PUBLIC_IP/`
- Swagger UI: `http://EC2_PUBLIC_IP/swagger`

## Step 8: Clean Up Resources (when no longer needed)

To avoid unnecessary charges, remove resources when not needed:

```bash
cd deploy/terraform
terraform destroy -var "db_password=your-secure-password" -var "jwt_secret=your-secure-jwt-secret"
```

## AWS Free Tier Usage Notes

This deployment uses the following AWS Free Tier eligible resources:
- EC2: t2.micro instance (750 hours per month)
- RDS: db.t3.micro instance (750 hours per month)
- EBS: 20 GB of General Purpose SSD storage
- Elastic IP: Free when attached to a running instance

Monitor your usage in the AWS Billing Dashboard to ensure you stay within Free Tier limits.

## Troubleshooting

### Common Issues and Solutions

#### 1. "Failed at step EXEC spawning dotnet: No such file or directory"

This error occurs when the systemd service can't find the .NET runtime.

**Solution**:

1. **Install .NET runtime using apt** (recommended):
   ```bash
   # Add Microsoft package repository
   wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
   sudo dpkg -i packages-microsoft-prod.deb
   rm packages-microsoft-prod.deb
   
   # Install .NET 8 Runtime (compatible with .NET 9 published apps)
   sudo apt-get update
   sudo apt-get install -y dotnet-runtime-8.0 aspnetcore-runtime-8.0
   
   # Verify installation
   dotnet --info
   ```

2. **Update the service configuration** (edit with `sudo nano /etc/systemd/system/readcircle.service`):
   ```
   [Service]
   ...
   ExecStart=/usr/bin/dotnet /var/www/readcircle/ReadCircle.Api.dll
   ...
   Environment=ASPNETCORE_URLS=http://localhost:5000
   ```

3. **Apply changes**:
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl restart readcircle
   ```

4. **Verify service is working**:
   ```bash
   sudo systemctl status readcircle
   ```

#### 2. Application not accessible through browser

**Symptoms**: 
- Cannot connect to http://EC2_PUBLIC_IP/
- Browser times out or shows connection refused

**Possible causes and solutions**:

a) **ASP.NET Core not binding to correct port**
   - Check if the ASPNETCORE_URLS environment variable is set correctly:
     ```bash
     sudo cat /etc/systemd/system/readcircle.service
     ```
   - Make sure it contains: `Environment=ASPNETCORE_URLS=http://localhost:5000`
   - If not, add the line and reload:
     ```bash
     sudo systemctl daemon-reload
     sudo systemctl restart readcircle
     ```

b) **Nginx not configured correctly**
   - Check Nginx configuration:
     ```bash
     sudo cat /etc/nginx/sites-available/readcircle
     ```
   - Make sure proxy_pass points to http://localhost:5000
   - Check Nginx status:
     ```bash
     sudo nginx -t
     sudo systemctl status nginx
     ```

c) **Security group issues**
   - Verify that port 80 is open in the EC2 security group in AWS Console
   - Ensure inbound rules allow traffic from your IP address or 0.0.0.0/0

#### 3. Database connection issues

**Symptoms**:
- Application logs show database connection errors
- API returns 500 errors

**Solutions**:
- Check service environment variables:
  ```bash
  sudo systemctl cat readcircle.service
  ```
- Verify RDS endpoint and credentials are correct
- Test database connection:
  ```bash
  sudo apt-get install -y postgresql-client
  psql -h <rds_endpoint> -U postgres -d readcircle
  ```
- Check security group allows connections from EC2 to RDS

#### 4. Logs and Debugging

To check application logs:
```bash
sudo journalctl -u readcircle -f
```

To check Nginx logs:
```bash
sudo cat /var/log/nginx/error.log
sudo cat /var/log/nginx/access.log
```

To manually start the application for debugging:
```bash
cd /var/www/readcircle
sudo -u www-data dotnet ReadCircle.Api.dll
```

#### 5. ASP.NET Core version issues

If you see .NET runtime errors, verify the installed .NET version:
```bash
/home/ubuntu/.dotnet/dotnet --list-runtimes
/home/ubuntu/.dotnet/dotnet --info
```

Ensure it matches what your application requires (.NET 9).