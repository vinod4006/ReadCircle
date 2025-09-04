# PowerShell script for Docker Compose deployment

# Create .env file with secrets if it doesn't exist
if (-Not (Test-Path -Path "deploy\.env")) {
    Write-Host "Creating .env file for Docker Compose..."
    Set-Content -Path "deploy\.env" -Value "DB_PASSWORD=postgres123"
    Add-Content -Path "deploy\.env" -Value "JWT_SECRET=your-secure-jwt-secret"
    Write-Host "Please update deploy\.env with secure passwords before deploying to production!" -ForegroundColor Yellow
}

# Start Docker Compose services
Write-Host "Starting Docker Compose services..." -ForegroundColor Cyan
Set-Location -Path deploy
docker-compose up -d

Write-Host "`nDeployment complete! Your application should now be available at http://localhost" -ForegroundColor Green
Write-Host "To view logs: docker-compose logs -f api" -ForegroundColor Cyan