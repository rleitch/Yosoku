using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Yosoku.AlphaVantage.Models;

namespace Yosoku.AlphaVantage;

public class AlphaVantageClient(
    HttpClient httpClient,
    IDistributedCache cache,
    ILogger<AlphaVantageClient> logger,
    JsonSerializerOptions jsonOptions) 
    : IAlphaVantageClient
{
    private readonly SemaphoreSlim _throttleSemaphore = new(1, 1);

    private DateTimeOffset _lastCalled = DateTimeOffset.MinValue;

    public async Task<TimeSeriesResponse> TimeSeriesDailyAsync(string symbol, CancellationToken token = default)
    {
        var data = await ThrottleAndGetFromJsonAsync<TimeSeriesResponse?>("TIME_SERIES_DAILY_ADJUSTED", symbol, token);
        if (data?.DailyTimeSeries == null)
        {
            throw new Exception($"Failed to get daily time series for symbol {symbol}");
        }
        return data;
    }

    public async Task<TimeSeriesResponse> TimeSeriesWeeklyAsync(string symbol, CancellationToken token = default)
    {
        var data = await ThrottleAndGetFromJsonAsync<TimeSeriesResponse?>("TIME_SERIES_WEEKLY_ADJUSTED", symbol, token);
        if (data?.WeeklyTimeSeries == null)
        {
            throw new Exception($"Failed to get weekly time series for symbol {symbol}");
        }
        return data;
    }
    public async Task<TimeSeriesResponse> TimeSeriesMonthlyAsync(string symbol, CancellationToken token = default)
    {
        var data = await ThrottleAndGetFromJsonAsync<TimeSeriesResponse?>("TIME_SERIES_MONTHLY_ADJUSTED", symbol, token);
        if (data?.MonthlyTimeSeries == null)
        {
            throw new Exception($"Failed to get monthly time series for symbol {symbol}");
        }
        return data;
    }

    public async Task<CompanyStatements<IncomeStatement>> GetIncomeStatements(string symbol, CancellationToken token = default)
    {
        return await ThrottleAndGetFromJsonAsync<CompanyStatements<IncomeStatement>>("INCOME_STATEMENT", symbol, token);
    }

    public async Task<CompanyStatements<BalanceSheet>> GetBalanceSheets(string symbol, CancellationToken token = default)
    {
        return await ThrottleAndGetFromJsonAsync<CompanyStatements<BalanceSheet>>("BALANCE_SHEET", symbol, token);
    }

    public async Task<CompanyStatements<CashFlow>> GetCashFlows(string symbol, CancellationToken token = default)
    {
        return await ThrottleAndGetFromJsonAsync<CompanyStatements<CashFlow>>("CASH_FLOW", symbol, token);
    }

    public async Task<EtfProfile> GetEtfProfile(string symbol, CancellationToken token = default)
    {
        return await ThrottleAndGetFromJsonAsync<EtfProfile>("ETF_PROFILE", symbol, token);
    }

    public async Task<CompanyOverview> GetCompanyOverview(string ticker, CancellationToken cancellationToken)
    {
        return await ThrottleAndGetFromJsonAsync<CompanyOverview>("OVERVIEW", ticker, cancellationToken);
    }

    private async Task<T> ThrottleAndGetFromJsonAsync<T>(
        string functionName, 
        string symbol, 
        CancellationToken token = default)
    {
        var cacheKey = $"v2:{functionName}:{symbol.ToUpper()}";
        var url = $"query?function={functionName}&symbol={symbol.ToUpper()}&outputsize=full";

        var response = await cache.GetStringAsync(cacheKey, token);
        if (response == null)
        {
            await Wait();
            response = await httpClient.GetStringAsync(url, token);
            EnsureResponseIsValid(functionName, symbol, response);

            await cache.SetStringAsync(cacheKey, response, new DistributedCacheEntryOptions
            {
                AbsoluteExpiration = ToNextSixPm(DateTimeOffset.UtcNow)
            }, token);
        }

        return JsonSerializer.Deserialize<T>(response, jsonOptions)
            ?? throw new AlphaVantageApiException(
                $"Failed to deserialize response for {functionName} ({symbol}) from {cacheKey}. Result was null.",
                body: response);
    }

    /// <summary>
    /// Markers that identify an Alpha Vantage error message instead of a data payload.
    /// </summary>
    private static readonly string[] ApiErrorMarkers =
    [
        "Invalid API call",
        "You have used",
        "You have reached the API request limit",
        "Premium Only",
        "check your API key",
    ];

    private static void EnsureResponseIsValid(string functionName, string symbol, string response)
    {
        foreach (var marker in ApiErrorMarkers)
        {
            if (response.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                var excerpt = response.Length <= 500 ? response : response[..500];
                throw new AlphaVantageApiException(
                    $"Alpha Vantage returned an error for {functionName} ({symbol}): {excerpt}",
                    body: response);
            }
        }
    }

    private async Task Wait(double rpm = 73)
    {
        await _throttleSemaphore.WaitAsync();
        try
        {
            var interval = (60 / rpm) * 1000;
            var diff = DateTimeOffset.Now - _lastCalled;

            if (diff.TotalMilliseconds < interval)
            {
                var delay = interval - diff.TotalMilliseconds;
                logger.LogInformation($"Delaying {delay} ms to respect API rate limit of {rpm} requests per minute.");
                await Task.Delay((int)Math.Ceiling(delay));
            }

            _lastCalled = DateTimeOffset.Now;
        }
        finally
        {
            _throttleSemaphore.Release();
        }
    }
    private static DateTimeOffset ToNextSixPm(DateTimeOffset utcNow)
    {
        var chicagoZone = TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time");
        var nowChicago = TimeZoneInfo.ConvertTime(utcNow, chicagoZone);

        DateTime current = nowChicago.DateTime;

        while (true)
        {
            var target = new DateTime(current.Year, current.Month, current.Day, 18, 0, 0);

            if (target > nowChicago.DateTime &&
                target.DayOfWeek != DayOfWeek.Saturday &&
                target.DayOfWeek != DayOfWeek.Sunday)
            {
                return new DateTimeOffset(target, chicagoZone.GetUtcOffset(target));
            }

            current = current.AddDays(1);
        }
    }
}