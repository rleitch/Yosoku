using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Yosoku.AlphaVantage.DelegatingHandlers;
using Yosoku.AlphaVantage.JsonConverterFactories;
using Yosoku.AlphaVantage.JsonConverters;

namespace Yosoku.AlphaVantage.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAlphaVantageClient(
        this IServiceCollection services,
        string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("API key cannot be null or empty.", nameof(apiKey));
        }

        services.TryAddSingleton(sp => new ApiKeyHandler(apiKey));

        // Default deserialization options so the client is self-contained.
        // A host that registers its own JsonSerializerOptions first wins.
        services.TryAddSingleton(sp => new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters =
            {
                new NoneSafeDecimalConverterFactory(sp.GetRequiredService<ILogger<NoneSafeDecimalConverter>>())
            }
        });

        services.AddHttpClient<IAlphaVantageClient, AlphaVantageClient>(client =>
        {
            client.BaseAddress = new Uri("https://www.alphavantage.co/");
        }).AddHttpMessageHandler<ApiKeyHandler>();

        return services;
    }
}