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