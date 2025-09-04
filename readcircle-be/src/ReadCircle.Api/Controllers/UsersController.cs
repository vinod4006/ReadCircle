using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    
    public UsersController(IUserService userService)
    {
        _userService = userService;
    }
    
    /// <summary>
    /// Get current user profile with statistics
    /// </summary>
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.GetUserProfileAsync(userId.Value);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Update current user profile
    /// </summary>
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.UpdateUserProfileAsync(userId.Value, request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Change user password
    /// </summary>
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.ChangePasswordAsync(userId.Value, request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get user's favorite books
    /// </summary>
    [HttpGet("favorites")]
    public async Task<IActionResult> GetFavorites([FromQuery] FavoritesRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.GetUserFavoritesAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Add a book to favorites
    /// </summary>
    [HttpPost("favorites/{bookId:guid}")]
    public async Task<IActionResult> AddToFavorites(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.AddToFavoritesAsync(userId.Value, bookId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Remove a book from favorites
    /// </summary>
    [HttpDelete("favorites/{bookId:guid}")]
    public async Task<IActionResult> RemoveFromFavorites(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.RemoveFromFavoritesAsync(userId.Value, bookId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Check if a book is in user's favorites
    /// </summary>
    [HttpGet("favorites/{bookId:guid}/status")]
    public async Task<IActionResult> IsFavorite(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.IsBookFavoriteAsync(userId.Value, bookId);
        return Ok(result);
    }
    
    /// <summary>
    /// Get detailed user statistics for dashboard
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetUserStats()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var profileResult = await _userService.GetUserProfileAsync(userId.Value);
        
        if (!profileResult.Success)
        {
            return NotFound(profileResult);
        }
        
        return Ok(ApiResponse<UserStatsDto>.SuccessResult(
            profileResult.Data!.Stats, 
            "User statistics retrieved successfully"
        ));
    }
    
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}