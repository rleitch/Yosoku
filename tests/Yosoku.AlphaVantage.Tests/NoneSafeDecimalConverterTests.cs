using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Yosoku.AlphaVantage.JsonConverterFactories;
using Yosoku.AlphaVantage.JsonConverters;
using Yosoku.AlphaVantage.Models;
using Xunit;

namespace Yosoku.AlphaVantage.Tests;

public static class Json
{
    /// <summary>
    /// Deserialization options matching what <c>AddAlphaVantageClient</c> registers.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new NoneSafeDecimalConverterFactory(NullLogger<NoneSafeDecimalConverter>.Instance) }
    };
}

public class NoneSafeDecimalConverterTests
{
    [Theory]
    [InlineData("None")]
    [InlineData("none")]
    [InlineData("-")]
    [InlineData("")]
    public void AlphaVantageMissingValueSentinels_DeserializeToNull(string value)
    {
        var result = JsonSerializer.Deserialize<decimal?>($"\"{value}\"", Json.Options);

        Assert.Null(result);
    }

    [Fact]
    public void JsonNull_DeserializesToNull()
    {
        Assert.Null(JsonSerializer.Deserialize<decimal?>("null", Json.Options));
    }

    [Fact]
    public void NumericString_DeserializesToValue()
    {
        Assert.Equal(12.5m, JsonSerializer.Deserialize<decimal?>("\"12.5\"", Json.Options));
    }
}
