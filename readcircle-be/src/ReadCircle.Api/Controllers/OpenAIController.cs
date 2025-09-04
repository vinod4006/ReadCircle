using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Infrastructure;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize] // Add role-based authorization for admin access
public class OpenAIController : ControllerBase
{
    private readonly IOpenAIService _openAIService;
    
    public OpenAIController(IOpenAIService openAIService)
    {
        _openAIService = openAIService;
    }
    
    /// <summary>
    /// Get current OpenAI usage statistics
    /// </summary>
    [HttpGet("usage")]
    public async Task<IActionResult> GetUsage()
    {
        var currentUsage = await _openAIService.GetCurrentMonthUsageAsync();
        var isWithinBudget = await _openAIService.IsWithinBudgetAsync();
        
        var response = ApiResponse<object>.SuccessResult(new
        {
            currentMonthUsage = currentUsage,
            withinBudget = isWithinBudget,
            month = DateTime.UtcNow.ToString("yyyy-MM")
        }, "OpenAI usage retrieved successfully");
        
        return Ok(response);
    }
    
    /// <summary>
    /// Check if user can make OpenAI requests
    /// </summary>
    [HttpGet("can-request/{userId:guid}")]
    public async Task<IActionResult> CanUserRequest(Guid userId)
    {
        var canRequest = await _openAIService.CanUserRequestAsync(userId);
        
        var response = ApiResponse<bool>.SuccessResult(canRequest, "User request status checked");
        return Ok(response);
    }
    
    /// <summary>
    /// Generate AI summary for a book (placeholder for admin functionality)
    /// </summary>
    [HttpPost("generate-summary/{bookId:guid}")]
    public async Task<IActionResult> GenerateBookSummary(Guid bookId)
    {
        // Implementation would require book repository
        // This is a placeholder for admin functionality
        return Ok(new { message = "Summary generation endpoint - requires book repository integration" });
    }
}