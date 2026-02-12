namespace TimescaleApi.Services;

public sealed class ValidationException : Exception
{
    public int StatusCode { get; }
    public IReadOnlyList<string> Errors { get; }

    public ValidationException(string message, IEnumerable<string> errors, int statusCode = 400)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors.ToList().AsReadOnly();
    }

    public static ValidationException Single(string message) =>
        new(message, new[] { message }, 400);
}
