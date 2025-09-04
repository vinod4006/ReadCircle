#!/bin/bash

# Automated deployment script for ReadCircle API

# Create a publish folder
mkdir -p deploy/publish

# Build the application
echo "Building ReadCircle API..."
dotnet publish src/ReadCircle.Api/ReadCircle.Api.csproj -c Release -o deploy/publish

# Check if build was successful
if [ $? -ne 0 ]; then
    echo "Build failed. Exiting..."
    exit 1
fi

# Create a zip archive for deployment
echo "Creating deployment package..."
cd deploy/publish
zip -r ../deploy_package.zip *
cd ../..

echo "Deployment package created at deploy/deploy_package.zip"

# Instructions for deploying to AWS EC2
echo ""
echo "Next steps to deploy to AWS:"
echo "1. Configure AWS credentials using 'aws configure' or environment variables"
echo "2. Generate SSH key pair if not already done: ssh-keygen -t rsa -b 2048"
echo "3. Change to the terraform directory: cd deploy/terraform"
echo "4. Initialize Terraform: terraform init"
echo "5. Apply the Terraform plan with required variables:"
echo "   terraform apply -var \"db_password=your-secure-password\" -var \"jwt_secret=your-secure-jwt-secret\""
echo "6. Once EC2 instance is ready, upload the deployment package:"
echo "   scp -i ~/.ssh/id_rsa ../deploy_package.zip ubuntu@EC2_PUBLIC_IP:/tmp/"
echo "7. SSH into the instance: ssh -i ~/.ssh/id_rsa ubuntu@EC2_PUBLIC_IP"
echo "8. Extract the package to the app directory:"
echo "   sudo unzip /tmp/deploy_package.zip -d /var/www/readcircle/"
echo "9. Restart the application service: sudo systemctl restart readcircle"
echo ""
echo "Your application should now be accessible at http://EC2_PUBLIC_IP/"