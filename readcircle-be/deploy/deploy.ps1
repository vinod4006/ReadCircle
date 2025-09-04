# PowerShell script for Windows deployment
# This is a Windows equivalent of the deploy.sh script

# Create a publish folder
if (-Not (Test-Path -Path "deploy\publish")) {
    New-Item -ItemType Directory -Force -Path "deploy\publish"
}

# Build the application
Write-Host "Building ReadCircle API..."
dotnet publish "src\ReadCircle.Api\ReadCircle.Api.csproj" -c Debug -o "deploy\publish"

# Check if build was successful
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed. Exiting..."
    exit 1
}

# Create a zip archive for deployment
Write-Host "Creating deployment package..."
Compress-Archive -Path "deploy\publish\*" -DestinationPath "deploy\deploy_package.zip" -Force

Write-Host "Deployment package created at deploy\deploy_package.zip"

# Instructions for deploying to AWS EC2
Write-Host "`nNext steps to deploy to AWS:"
Write-Host "1. Configure AWS credentials using 'aws configure' or environment variables"
Write-Host "2. Generate SSH key pair if not already done: ssh-keygen -t rsa -b 2048"
Write-Host "3. Change to the terraform directory: cd deploy\terraform"
Write-Host "4. Initialize Terraform: terraform init"
Write-Host "5. Apply the Terraform plan with required variables:"
Write-Host "   terraform apply -var ""db_password=postgres123"" -var ""jwt_secret=your-secure-jwt-secret"""
Write-Host "6. Once EC2 instance is ready, upload the deployment package:"
Write-Host "   scp -i C:\users\vinods\.ssh\id_rsa ..\deploy_package.zip ubuntu@34.202.196.179:/tmp/"
Write-Host "7. SSH into the instance: ssh -i C:\users\vinods\.ssh\id_rsa ubuntu@34.202.196.179"
Write-Host "8. Extract the package to the app directory:"
Write-Host "   sudo unzip /tmp/deploy_package.zip -d /var/www/readcircle/"

Write-Host "`n### CRITICAL: Fix .NET runtime path ###"
Write-Host "9. Check and fix .NET installation:"
Write-Host "   # First, check if any .NET version is already installed:"
Write-Host "   dotnet --info"
Write-Host "   # If not found, install .NET 8 (stable and compatible with your .NET 9 published app):"
Write-Host "   wget https://dot.net/v1/dotnet-install.sh -O dotnet-install.sh"
Write-Host "   chmod +x ./dotnet-install.sh"
Write-Host "   # Install .NET 8 runtime (compatible with .NET 9 self-contained apps):"
Write-Host "   sudo ./dotnet-install.sh --runtime aspnetcore --channel 8.0 --install-dir /usr/share/dotnet"
Write-Host "   # Make .NET available system-wide:"
Write-Host "   sudo ln -sf /usr/share/dotnet/dotnet /usr/bin/dotnet"
Write-Host "   # Verify .NET is now available:"
Write-Host "   dotnet --info"

Write-Host "10. Update the service configuration:"
Write-Host "   sudo nano /etc/systemd/system/readcircle.service"
Write-Host "   # Modify the ExecStart line to use the system-wide dotnet:"
Write-Host "   ExecStart=/usr/bin/dotnet /var/www/readcircle/ReadCircle.Api.dll"
Write-Host "   # Ensure these environment variables are set:"
Write-Host "   Environment=""ASPNETCORE_URLS=http://localhost:5000"""
Write-Host "   Environment=""DOTNET_ROOT=/usr/share/dotnet"""

Write-Host "11. Set correct permissions and reload:"
Write-Host "   sudo chown -R www-data:www-data /var/www/readcircle"
Write-Host "   sudo systemctl daemon-reload"
Write-Host "   sudo systemctl restart readcircle"

Write-Host "12. Check the service status:"
Write-Host "   sudo systemctl status readcircle"
Write-Host "   sudo journalctl -u readcircle -f"

Write-Host "`nYour application should now be accessible at http://EC2_PUBLIC_IP/"
Write-Host "`nTROUBLESHOOTING TIP: If you still see '.NET not found' errors, try installing the runtime directly:"
Write-Host "   sudo apt-get update"
Write-Host "   sudo apt-get install -y apt-transport-https"
Write-Host "   sudo apt-get update"
Write-Host "   sudo apt-get install -y dotnet-runtime-8.0"