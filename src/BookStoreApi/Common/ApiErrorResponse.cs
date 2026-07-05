namespace BookStoreApi.Common;

/// <summary>
/// The single, consistent shape every error response uses — validation
/// failures, thrown domain exceptions, and unhandled exceptions alike —
/// so a frontend developer only ever has to parse one error format.
/// </summary>
public class ApiErrorResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string[]>? Errors { get; set; }
    public string? TraceId { get; set; }
}
