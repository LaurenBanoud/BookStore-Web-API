namespace BookStoreApi.Common.Exceptions;

/// <summary>
/// Base type for exceptions that should be translated into a specific,
/// clean HTTP response by the global exception middleware, instead of
/// leaking as a raw 500 with internal details.
/// </summary>
public abstract class ApiException : Exception
{
    public abstract int StatusCode { get; }

    protected ApiException(string message) : base(message)
    {
    }
}
