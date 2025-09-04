# Task 003: Authentication & JWT Implementation

## Objective
Implement JWT-based authentication with refresh tokens, password hashing, and user registration/login endpoints.

## Prerequisites
- Task 002 completed
- Database schema created and migrated
- JWT configuration in appsettings.json

## Tasks

### 3.1 Create DTOs and Request/Response Models

#### ReadCircle.Core/DTOs/Auth/RegisterRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;
    
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
```

#### ReadCircle.Core/DTOs/Auth/LoginRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Auth;

public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    public string Password { get; set; } = string.Empty;
}
```

#### ReadCircle.Core/DTOs/Auth/AuthResponse.cs
```csharp
namespace ReadCircle.Core.DTOs.Auth;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = null!;
}
```

#### ReadCircle.Core/DTOs/Auth/RefreshTokenRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Auth;

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
```

#### ReadCircle.Core/DTOs/Auth/UserDto.cs
```csharp
namespace ReadCircle.Core.DTOs.Auth;

public class UserDto
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
```

### 3.2 Create Common Response Models

#### ReadCircle.Core/DTOs/Common/ApiResponse.cs
```csharp
namespace ReadCircle.Core.DTOs.Common;

public class ApiResponse<T>
{
    public bool Success { get; set; } = true;
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
    public object? Metadata { get; set; }
    
    public static ApiResponse<T> SuccessResult(T data, string message = "")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Data = data,
            Message = message
        };
    }
    
    public static ApiResponse<T> ErrorResult(List<string> errors, string message = "")
    {
        return new ApiResponse<T>
        {
            Success = false,
            Errors = errors,
            Message = message
        };
    }
    
    public static ApiResponse<T> ErrorResult(string error, string message = "")
    {
        return new ApiResponse<T>
        {
            Success = false,
            Errors = new List<string> { error },
            Message = message
        };
    }
}
```

### 3.3 Create JWT Configuration Model

#### ReadCircle.Core/Common/JwtSettings.cs
```csharp
namespace ReadCircle.Core.Common;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 7;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
}
```

### 3.4 Create Authentication Services

#### ReadCircle.Core/Interfaces/Services/IAuthService.cs
```csharp
using ReadCircle.Core.DTOs.Auth;
using ReadCircle.Core.DTOs.Common;

namespace ReadCircle.Core.Interfaces.Services;

public interface IAuthService
{
    Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request);
    Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
    Task<ApiResponse<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request);
    Task<ApiResponse<object>> LogoutAsync(string refreshToken);
    Task<ApiResponse<UserDto>> GetCurrentUserAsync(Guid userId);
}
```

#### ReadCircle.Core/Interfaces/Services/ITokenService.cs
```csharp
using ReadCircle.Core.Entities;
using System.Security.Claims;

namespace ReadCircle.Core.Interfaces.Services;

public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    Task<string> StoreRefreshTokenAsync(Guid userId, string refreshToken);
    Task<bool> ValidateRefreshTokenAsync(string refreshToken);
    Task RevokeRefreshTokenAsync(string refreshToken);
    Task RevokeAllUserTokensAsync(Guid userId);
}
```

#### ReadCircle.Infrastructure/Services/TokenService.cs
```csharp
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ReadCircle.Core.Common;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Services;
using ReadCircle.Infrastructure.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace ReadCircle.Infrastructure.Services;

public class TokenService : ITokenService
{
    private readonly JwtSettings _jwtSettings;
    private readonly ReadCircleDbContext _context;
    
    public TokenService(IOptions<JwtSettings> jwtSettings, ReadCircleDbContext context)
    {
        _jwtSettings = jwtSettings.Value;
        _context = context;
    }
    
    public string GenerateAccessToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtSettings.SecretKey);
        
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new("jti", Guid.NewGuid().ToString())
        };
        
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
    
    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
    
    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_jwtSettings.SecretKey)),
            ValidateLifetime = false
        };
        
        var tokenHandler = new JwtSecurityTokenHandler();
        var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var securityToken);
        
        if (securityToken is not JwtSecurityToken jwtSecurityToken || 
            !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
        {
            throw new SecurityTokenException("Invalid token");
        }
        
        return principal;
    }
    
    public async Task<string> StoreRefreshTokenAsync(Guid userId, string refreshToken)
    {
        var tokenHash = BCrypt.Net.BCrypt.HashPassword(refreshToken);
        
        var refreshTokenEntity = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };
        
        _context.RefreshTokens.Add(refreshTokenEntity);
        await _context.SaveChangesAsync();
        
        return refreshToken;
    }
    
    public async Task<bool> ValidateRefreshTokenAsync(string refreshToken)
    {
        var tokens = await _context.RefreshTokens
            .Where(rt => !rt.IsRevoked && rt.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
        
        foreach (var token in tokens)
        {
            if (BCrypt.Net.BCrypt.Verify(refreshToken, token.TokenHash))
            {
                return true;
            }
        }
        
        return false;
    }
    
    public async Task RevokeRefreshTokenAsync(string refreshToken)
    {
        var tokens = await _context.RefreshTokens
            .Where(rt => !rt.IsRevoked)
            .ToListAsync();
        
        foreach (var token in tokens)
        {
            if (BCrypt.Net.BCrypt.Verify(refreshToken, token.TokenHash))
            {
                token.IsRevoked = true;
                break;
            }
        }
        
        await _context.SaveChangesAsync();
    }
    
    public async Task RevokeAllUserTokensAsync(Guid userId)
    {
        var tokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ToListAsync();
        
        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }
        
        await _context.SaveChangesAsync();
    }
}
```

#### ReadCircle.Infrastructure/Services/AuthService.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Auth;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Services;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly ReadCircleDbContext _context;
    private readonly ITokenService _tokenService;
    
    public AuthService(ReadCircleDbContext context, ITokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }
    
    public async Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        // Check if user already exists
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());
        
        if (existingUser != null)
        {
            return ApiResponse<AuthResponse>.ErrorResult("Email is already registered");
        }
        
        // Create new user
        var user = new User
        {
            Email = request.Email.ToLower(),
            Name = request.Name,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        
        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();
        await _tokenService.StoreRefreshTokenAsync(user.UserId, refreshToken);
        
        var response = new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15), // From JWT settings
            User = new UserDto
            {
                UserId = user.UserId,
                Email = user.Email,
                Name = user.Name,
                CreatedAt = user.CreatedAt
            }
        };
        
        return ApiResponse<AuthResponse>.SuccessResult(response, "User registered successfully");
    }
    
    public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower() && u.IsActive);
        
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return ApiResponse<AuthResponse>.ErrorResult("Invalid email or password");
        }
        
        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();
        await _tokenService.StoreRefreshTokenAsync(user.UserId, refreshToken);
        
        var response = new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15), // From JWT settings
            User = new UserDto
            {
                UserId = user.UserId,
                Email = user.Email,
                Name = user.Name,
                CreatedAt = user.CreatedAt
            }
        };
        
        return ApiResponse<AuthResponse>.SuccessResult(response, "Login successful");
    }
    
    public async Task<ApiResponse<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var isValid = await _tokenService.ValidateRefreshTokenAsync(request.RefreshToken);
        if (!isValid)
        {
            return ApiResponse<AuthResponse>.ErrorResult("Invalid refresh token");
        }
        
        // Get user from refresh token
        var refreshTokenEntity = await _context.RefreshTokens
            .Include(rt => rt.User)
            .Where(rt => !rt.IsRevoked && rt.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
        
        User? user = null;
        RefreshToken? validToken = null;
        
        foreach (var token in refreshTokenEntity)
        {
            if (BCrypt.Net.BCrypt.Verify(request.RefreshToken, token.TokenHash))
            {
                user = token.User;
                validToken = token;
                break;
            }
        }
        
        if (user == null || validToken == null)
        {
            return ApiResponse<AuthResponse>.ErrorResult("Invalid refresh token");
        }
        
        // Revoke old token and generate new ones
        validToken.IsRevoked = true;
        
        var accessToken = _tokenService.GenerateAccessToken(user);
        var newRefreshToken = _tokenService.GenerateRefreshToken();
        await _tokenService.StoreRefreshTokenAsync(user.UserId, newRefreshToken);
        
        await _context.SaveChangesAsync();
        
        var response = new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            User = new UserDto
            {
                UserId = user.UserId,
                Email = user.Email,
                Name = user.Name,
                CreatedAt = user.CreatedAt
            }
        };
        
        return ApiResponse<AuthResponse>.SuccessResult(response, "Token refreshed successfully");
    }
    
    public async Task<ApiResponse<object>> LogoutAsync(string refreshToken)
    {
        await _tokenService.RevokeRefreshTokenAsync(refreshToken);
        return ApiResponse<object>.SuccessResult(null, "Logged out successfully");
    }
    
    public async Task<ApiResponse<UserDto>> GetCurrentUserAsync(Guid userId)
    {
        var user = await _context.Users
            .Where(u => u.UserId == userId && u.IsActive)
            .FirstOrDefaultAsync();
        
        if (user == null)
        {
            return ApiResponse<UserDto>.ErrorResult("User not found");
        }
        
        var userDto = new UserDto
        {
            UserId = user.UserId,
            Email = user.Email,
            Name = user.Name,
            CreatedAt = user.CreatedAt
        };
        
        return ApiResponse<UserDto>.SuccessResult(userDto);
    }
}
```

### 3.5 Create Authentication Controller

#### ReadCircle.Api/Controllers/AuthController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Auth;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }
    
    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return CreatedAtAction(nameof(GetCurrentUser), result);
    }
    
    /// <summary>
    /// Login user
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Refresh access token
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Logout user
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.LogoutAsync(request.RefreshToken);
        return Ok(result);
    }
    
    /// <summary>
    /// Get current user information
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }
        
        var result = await _authService.GetCurrentUserAsync(userId);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
}
```

### 3.6 Configure JWT Authentication

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ReadCircle.Core.Common;
using ReadCircle.Core.Interfaces.Services;
using ReadCircle.Infrastructure.Data;
using ReadCircle.Infrastructure.Services;
using System.Text;

namespace ReadCircle.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ReadCircleDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        
        // JWT Settings
        services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"));
        
        // Services
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        
        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(configuration.GetConnectionString("DefaultConnection")!, name: "postgresql");
        
        return services;
    }
    
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // JWT Authentication
        var jwtSettings = configuration.GetSection("JwtSettings").Get<JwtSettings>();
        var key = Encoding.ASCII.GetBytes(jwtSettings!.SecretKey);
        
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false; // Set to true in production
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });
        
        services.AddAuthorization();
        
        return services;
    }
}
```

### 3.7 Add Global Exception Handling Middleware

#### ReadCircle.Api/Middleware/ErrorHandlingMiddleware.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using System.Net;
using System.Text.Json;

namespace ReadCircle.Api.Middleware;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    
    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }
    
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }
    
    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        
        var response = new ApiResponse<object>
        {
            Success = false,
            Message = "An error occurred while processing your request"
        };
        
        switch (exception)
        {
            case UnauthorizedAccessException:
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                response.Message = "Unauthorized access";
                break;
            case ArgumentException:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response.Message = exception.Message;
                break;
            default:
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response.Errors.Add("Internal server error occurred");
                break;
        }
        
        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        
        await context.Response.WriteAsync(jsonResponse);
    }
}
```

### 3.8 Update Program.cs

```csharp
using ReadCircle.Api.Extensions;
using ReadCircle.Api.Middleware;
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

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication(); // Add this before UseAuthorization
app.UseAuthorization();
app.MapControllers();

// Health checks
app.MapHealthChecks("/health");

// Apply migrations and seed data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
    await context.Database.MigrateAsync();
}

app.Run();
```

## Acceptance Criteria
- [ ] JWT authentication configured with proper settings
- [ ] User registration endpoint working with password hashing
- [ ] User login endpoint returning valid JWT tokens
- [ ] Refresh token mechanism implemented
- [ ] Logout functionality revoking refresh tokens
- [ ] Protected endpoints requiring valid JWT tokens
- [ ] Error handling middleware catching and formatting exceptions
- [ ] Current user endpoint returning user information
- [ ] All authentication endpoints tested and working

## Next Task
Task 004: Book Management & Search Implementation

## Estimated Time
4-5 hours