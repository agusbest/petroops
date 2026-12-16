namespace PetroOps.Api.Common;

/// <summary>Expected failures. GlobalExceptionHandler turns them into HTTP status codes.</summary>
public abstract class AppException(int statusCode, string title, string message)
    : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

public class NotFoundException(string message)
    : AppException(StatusCodes.Status404NotFound, "Not found", message);

public class ConflictException(string message)
    : AppException(StatusCodes.Status409Conflict, "Conflict", message);

public class ForbiddenException(string message)
    : AppException(StatusCodes.Status403Forbidden, "Forbidden", message);

public class BusinessRuleException(string message)
    : AppException(StatusCodes.Status422UnprocessableEntity, "Business rule violated", message);
