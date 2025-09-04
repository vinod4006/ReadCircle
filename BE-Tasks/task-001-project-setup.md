# Task 001: Backend Project Setup & Architecture

## Objective
Set up the .NET 8 Web API project with clean architecture and core infrastructure.

## Prerequisites
- .NET 8 SDK installed
- PostgreSQL 15+ available (local or cloud)
- Redis 7+ available (local or cloud)
- Visual Studio 2022 or VS Code

## Tasks

### 1.1 Create Solution Structure
```bash
dotnet new sln -n ReadCircle
mkdir src
cd src

# Create projects
dotnet new webapi -n ReadCircle.Api
dotnet new classlib -n ReadCircle.Core
dotnet new classlib -n ReadCircle.Infrastructure
dotnet new xunit -n ReadCircle.Tests

# Add projects to solution
dotnet sln add ReadCircle.Api/ReadCircle.Api.csproj
dotnet sln add ReadCircle.Core/ReadCircle.Core.csproj
dotnet sln add ReadCircle.Infrastructure/ReadCircle.Infrastructure.csproj
dotnet sln add ReadCircle.Tests/ReadCircle.Tests.csproj

# Add project references
cd ReadCircle.Api
dotnet add reference ../ReadCircle.Core/ReadCircle.Core.csproj
dotnet add reference ../ReadCircle.Infrastructure/ReadCircle.Infrastructure.csproj

cd ../ReadCircle.Infrastructure
dotnet add reference ../ReadCircle.Core/ReadCircle.Core.csproj

cd ../ReadCircle.Tests
dotnet add reference ../ReadCircle.Api/ReadCircle.Api.csproj
dotnet add reference ../ReadCircle.Core/ReadCircle.Core.csproj
```

### 1.2 Install Required NuGet Packages

#### ReadCircle.Api
```bash
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add package Microsoft.AspNetCore.RateLimiting
dotnet add package Swashbuckle.AspNetCore
dotnet add package Serilog.AspNetCore
dotnet add package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore
```

#### ReadCircle.Core
```bash
dotnet add package System.ComponentModel.Annotations
```

#### ReadCircle.Infrastructure
```bash
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package StackExchange.Redis
dotnet add package BCrypt.Net-Next
dotnet add package Microsoft.Extensions.Http
```

#### ReadCircle.Tests
```bash
dotnet add package Microsoft.AspNetCore.Mvc.Testing
dotnet add package Microsoft.EntityFrameworkCore.InMemory
dotnet add package Moq
dotnet add package FluentAssertions
```

### 1.3 Create Project Structure

#### ReadCircle.Core Structure
```
ReadCircle.Core/
??? Entities/
?   ??? User.cs
?   ??? Book.cs
?   ??? Review.cs
?   ??? UserFavorite.cs
?   ??? Recommendation.cs
?   ??? RefreshToken.cs
??? DTOs/
?   ??? Auth/
?   ??? Books/
?   ??? Reviews/
?   ??? Common/
??? Interfaces/
?   ??? Repositories/
?   ??? Services/
?   ??? Infrastructure/
??? Services/
??? Common/
    ??? Constants.cs
    ??? Enums.cs
    ??? Exceptions/
```

#### ReadCircle.Infrastructure Structure
```
ReadCircle.Infrastructure/
??? Data/
?   ??? Configurations/
?   ??? Migrations/
?   ??? ReadCircleDbContext.cs
??? Repositories/
??? Services/
?   ??? CacheService.cs
?   ??? TokenService.cs
?   ??? OpenAIService.cs
??? BackgroundServices/
```

#### ReadCircle.Api Structure
```
ReadCircle.Api/
??? Controllers/
?   ??? AuthController.cs
?   ??? BooksController.cs
?   ??? ReviewsController.cs
?   ??? UsersController.cs
?   ??? RecommendationsController.cs
??? Middleware/
?   ??? ErrorHandlingMiddleware.cs
?   ??? RequestLoggingMiddleware.cs
??? Extensions/
?   ??? ServiceCollectionExtensions.cs
?   ??? ApplicationBuilderExtensions.cs
??? Models/
?   ??? Requests/
?   ??? Responses/
?   ??? ViewModels/
??? Configuration/
```

### 1.4 Configuration Files

#### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=readcircle;Username=postgres;Password=postgres"
  },
  "JwtSettings": {
    "SecretKey": "your-256-bit-secret-key-here-change-in-production",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7,
    "Issuer": "ReadCircle",
    "Audience": "ReadCircle-Users"
  },
  "Redis": {
    "ConnectionString": "localhost:6379",
    "Database": 0,
    "KeyPrefix": "readcircle:",
    "DefaultExpiration": "01:00:00"
  },
  "OpenAI": {
    "ApiKey": "your-openai-api-key-here",
    "MonthlyBudget": 50,
    "Model": "gpt-4-turbo-preview"
  },
  "RateLimiting": {
    "GeneralRequests": {
      "PermitLimit": 60,
      "Window": "00:01:00"
    },
    "AuthRequests": {
      "PermitLimit": 10,
      "Window": "00:01:00"
    },
    "RecommendationRequests": {
      "PermitLimit": 30,
      "Window": "00:01:00"
    }
  },
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/readcircle-.txt",
          "rollingInterval": "Day"
        }
      }
    ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### 1.5 Initial Program.cs Setup
```csharp
using ReadCircle.Api.Extensions;
using ReadCircle.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add custom services
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Apply migrations and seed data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
    await context.Database.MigrateAsync();
    
    if (app.Environment.IsDevelopment())
    {
        // Seed data in development
    }
}

app.Run();
```

## Acceptance Criteria
- [ ] Solution structure created with proper project references
- [ ] All required NuGet packages installed
- [ ] Project folder structure established
- [ ] Configuration files set up with proper structure
- [ ] Application runs without errors
- [ ] Swagger UI accessible at /swagger

## Next Task
Task 002: Database Setup & Entity Framework Configuration

## Estimated Time
2-3 hours