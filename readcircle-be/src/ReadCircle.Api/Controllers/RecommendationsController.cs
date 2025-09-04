using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RecommendationsController : ControllerBase
{
    private readonly IRecommendationService _recommendationService;
    
    public RecommendationsController(IRecommendationService recommendationService)
    {
        _recommendationService = recommendationService;
    }
    
    /// <summary>
    /// Get personalized recommendations for authenticated user
    /// </summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetRecommendations([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetRecommendationsAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get top-rated book recommendations (public endpoint)
    /// </summary>
    [HttpGet("top-rated")]
    public async Task<IActionResult> GetTopRated([FromQuery] RecommendationRequest request)
    {
        var result = await _recommendationService.GetTopRatedRecommendationsAsync(request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get collaborative filtering recommendations
    /// </summary>
    [HttpGet("collaborative")]
    [Authorize]
    public async Task<IActionResult> GetCollaborative([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetCollaborativeRecommendationsAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get content-based recommendations
    /// </summary>
    [HttpGet("content-based")]
    [Authorize]
    public async Task<IActionResult> GetContentBased([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetContentBasedRecommendationsAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get LLM-powered recommendations
    /// </summary>
    [HttpGet("llm")]
    [Authorize]
    public async Task<IActionResult> GetLLMRecommendations([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetLLMRecommendationsAsync(userId.Value, request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Generate fresh recommendations for current user
    /// </summary>
    [HttpPost("generate")]
    [Authorize]
    public async Task<IActionResult> GenerateRecommendations()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        await _recommendationService.GenerateRecommendationsForUserAsync(userId.Value);
        
        return Ok(new { message = "Recommendations generated successfully" });
    }
    
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}