#!/bin/bash

# Deploy script for Docker Compose deployment

# Create .env file with secrets if it doesn't exist
if [ ! -f "deploy/.env" ]; then
    echo "Creating .env file for Docker Compose..."
    echo "DB_PASSWORD=postgres123" > deploy/.env
    echo "JWT_SECRET=your-secure-jwt-secret" >> deploy/.env
    echo "Please update deploy/.env with secure passwords before deploying to production!"
fi

# Start Docker Compose services
echo "Starting Docker Compose services..."
cd deploy
docker-compose up -d

echo "Deployment complete! Your application should now be available at http://localhost"
echo "To view logs: docker-compose logs -f api"