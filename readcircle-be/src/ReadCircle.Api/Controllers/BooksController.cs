using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;
    
    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }
    
    /// <summary>
    /// Get paginated list of books with search and filtering
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetBooks([FromQuery] BookSearchRequest request)
    {
        var result = await _bookService.GetBooksAsync(request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get detailed information about a specific book
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetBook(Guid id)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid? userId = null;
        
        if (Guid.TryParse(userIdClaim, out var parsedUserId))
        {
            userId = parsedUserId;
        }
        
        var result = await _bookService.GetBookByIdAsync(id, userId);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get reviews for a specific book
    /// </summary>
    [HttpGet("{id:guid}/reviews")]
    public async Task<IActionResult> GetBookReviews(Guid id, [FromQuery] ReviewSearchRequest request)
    {
        request.BookId = id;
        
        var reviewService = HttpContext.RequestServices.GetRequiredService<IReviewService>();
        var result = await reviewService.GetReviewsAsync(request);
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get book by ISBN
    /// </summary>
    [HttpGet("isbn/{isbn}")]
    public async Task<IActionResult> GetBookByISBN(string isbn)
    {
        var result = await _bookService.GetBookByISBNAsync(isbn);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get all available book genres
    /// </summary>
    [HttpGet("genres")]
    public async Task<IActionResult> GetGenres()
    {
        var result = await _bookService.GetGenresAsync();
        return Ok(result);
    }
    
    /// <summary>
    /// Create a new book (placeholder for future implementation)
    /// </summary>
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateBook([FromBody] CreateBookRequest request)
    {
        try
        {
            var result = await _bookService.CreateBookAsync(request);
            return CreatedAtAction(nameof(GetBook), new { id = result.Data!.BookId }, result);
        }
        catch (NotImplementedException)
        {
            return StatusCode(501, new { message = "Book creation not yet implemented" });
        }
    }
    
    /// <summary>
    /// Update a book (placeholder for future implementation)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> UpdateBook(Guid id, [FromBody] UpdateBookRequest request)
    {
        try
        {
            var result = await _bookService.UpdateBookAsync(id, request);
            return Ok(result);
        }
        catch (NotImplementedException)
        {
            return StatusCode(501, new { message = "Book update not yet implemented" });
        }
    }
    
    /// <summary>
    /// Delete a book (placeholder for future implementation)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> DeleteBook(Guid id)
    {
        try
        {
            var result = await _bookService.DeleteBookAsync(id);
            return Ok(result);
        }
        catch (NotImplementedException)
        {
            return StatusCode(501, new { message = "Book deletion not yet implemented" });
        }
    }
}