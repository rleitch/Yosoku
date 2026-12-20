namespace Yosoku.AlphaVantage;

/// <summary>
/// Thrown when the Alpha Vantage API returns an error response
/// (rate limiting, missing premium access, invalid key, etc.)
/// instead of the expected payload.
/// </summary>
public sealed class AlphaVantageApiException(
    string message,
    string? body = null,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>The raw response body from the API, if one was received.</summary>
    public string? Body { get; } = body;
}
