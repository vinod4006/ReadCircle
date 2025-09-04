using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Infrastructure;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize] // Consider adding role-based authorization for admin only
public class CacheController : ControllerBase
{
    private readonly ICacheService _cacheService;
    
    public CacheController(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }
    
    /// <summary>
    /// Clear all cache (Admin only)
    /// </summary>
    [HttpDelete("clear-all")]
    public async Task<IActionResult> ClearAllCache()
    {
        await _cacheService.ClearAllAsync();
        
        var response = ApiResponse<object?>.SuccessResult(null, "All cache cleared successfully");
        return Ok(response);
    }
    
    /// <summary>
    /// Clear cache by pattern (Admin only)
    /// </summary>
    [HttpDelete("clear/{pattern}")]
    public async Task<IActionResult> ClearCacheByPattern(string pattern)
    {
        await _cacheService.RemoveByPatternAsync(pattern);
        
        var response = ApiResponse<object?>.SuccessResult(null, $"Cache cleared for pattern: {pattern}");
        return Ok(response);
    }
    
    /// <summary>
    /// Check if cache key exists
    /// </summary>
    [HttpGet("exists/{key}")]
    public async Task<IActionResult> CacheExists(string key)
    {
        var exists = await _cacheService.ExistsAsync(key);
        
        var response = ApiResponse<bool>.SuccessResult(exists, $"Cache key existence checked: {key}");
        return Ok(response);
    }
}