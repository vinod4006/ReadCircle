namespace ReadCircle.Api.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var start = DateTime.UtcNow;
        var request = context.Request;
        var method = request.Method;
        var path = request.Path;

        await _next(context);

        var elapsed = DateTime.UtcNow - start;
        var statusCode = context.Response.StatusCode;

        _logger.LogInformation("HTTP {Method} {Path} responded {StatusCode} in {Elapsed} ms", method, path, statusCode, elapsed.TotalMilliseconds);
    }
}