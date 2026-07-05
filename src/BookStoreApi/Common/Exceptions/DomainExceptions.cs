using System.Net;

namespace BookStoreApi.Common.Exceptions;

public class NotFoundException : ApiException
{
    public override int StatusCode => (int)HttpStatusCode.NotFound;

    public NotFoundException(string message) : base(message)
    {
    }

    public static NotFoundException For(string entityName, object key) =>
        new($"{entityName} with id '{key}' was not found.");
}

public class BadRequestAppException : ApiException
{
    public override int StatusCode => (int)HttpStatusCode.BadRequest;

    public BadRequestAppException(string message) : base(message)
    {
    }
}

public class ConflictException : ApiException
{
    public override int StatusCode => (int)HttpStatusCode.Conflict;

    public ConflictException(string message) : base(message)
    {
    }
}

public class ForbiddenAccessException : ApiException
{
    public override int StatusCode => (int)HttpStatusCode.Forbidden;

    public ForbiddenAccessException(string message) : base(message)
    {
    }
}

public class UnauthorizedAppException : ApiException
{
    public override int StatusCode => (int)HttpStatusCode.Unauthorized;

    public UnauthorizedAppException(string message) : base(message)
    {
    }
}
