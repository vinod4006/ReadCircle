namespace ReadCircle.Core.Common.Exceptions;

public class ReadCircleException : Exception
{
    public ReadCircleException(string message) : base(message)
    {
    }

    public ReadCircleException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public class NotFoundException : ReadCircleException
{
    public NotFoundException(string message) : base(message)
    {
    }

    public NotFoundException(string entityName, object key) 
        : base($"{entityName} with key '{key}' was not found")
    {
    }
}

public class ValidationException : ReadCircleException
{
    public IEnumerable<string> Errors { get; }

    public ValidationException(string message) : base(message)
    {
        Errors = new[] { message };
    }

    public ValidationException(IEnumerable<string> errors) : base("Validation failed")
    {
        Errors = errors;
    }
}

public class UnauthorizedException : ReadCircleException
{
    public UnauthorizedException(string message) : base(message)
    {
    }
}

public class ConflictException : ReadCircleException
{
    public ConflictException(string message) : base(message)
    {
    }
}

public class BadRequestException : ReadCircleException
{
    public BadRequestException(string message) : base(message)
    {
    }
}

public class ExternalServiceException : ReadCircleException
{
    public string ServiceName { get; }

    public ExternalServiceException(string serviceName, string message) : base(message)
    {
        ServiceName = serviceName;
    }

    public ExternalServiceException(string serviceName, string message, Exception innerException) 
        : base(message, innerException)
    {
        ServiceName = serviceName;
    }
}