using System.Text.Json;
using Yosoku.AlphaVantage.Models;
using Xunit;

namespace Yosoku.AlphaVantage.Tests;

public class StatementDeserializationTests
{
    private const string IncomeStatementJson = """
        {
            "symbol": "MSFT",
            "annualReports": [
                {
                    "fiscalDateEnding": "2024-06-30",
                    "reportedCurrency": "USD",
                    "ebit": "48223000000",
                    "grossProfit": "None",
                    "totalRevenue": "-"
                }
            ],
            "quarterlyReports": []
        }
        """;

    [Fact]
    public void IncomeStatements_ParseWithNoneSentinels()
    {
        var statements = JsonSerializer.Deserialize<CompanyStatements<IncomeStatement>>(IncomeStatementJson, Json.Options);

        var report = statements!.AnnualReports.Single();
        Assert.Equal(48_223_000_000m, report.Ebit);
        Assert.Null(report.GrossProfit);
        Assert.Null(report.TotalRevenue);
        Assert.Equal(DateOnly.FromDateTime(new DateTime(2024, 6, 30)), report.FiscalDateEnding);
    }

    [Fact]
    public void CompanyOverview_MissingNumbers_DeserializeToNull()
    {
        const string json = """
            {
                "symbol": "IYH",
                "assetType": "ETF",
                "name": "iShares Core S&P Mid-Cap ETF",
                "description": "desc",
                "CIK": "0001484695",
                "exchange": "NYSE",
                "currency": "USD",
                "country": "US",
                "sector": "N/A",
                "industry": "N/A",
                "address": "address",
                "officialSite": "https://example.com",
                "fiscalYearEnd": "N/A",
                "latestQuarter": "N/A",
                "marketCapitalization": "None",
                "analystRatingStrongBuy": "0",
                "analystRatingBuy": "0",
                "analystRatingHold": "0",
                "analystRatingSell": "0",
                "analystRatingStrongSell": "0",
                "dividendDate": "N/A",
                "exDividendDate": "N/A"
            }
            """;

        var overview = JsonSerializer.Deserialize<CompanyOverview>(json, Json.Options);

        Assert.Equal("IYH", overview!.Symbol);
        Assert.Null(overview.MarketCapitalization);
        Assert.Null(overview.RevenueTTM);
    }

    [Fact]
    public void TimeSeries_ParsesDateKeyedDictionary()
    {
        const string json = """
            {
                "Meta Data": {
                    "1. Information": "Daily Adjusted",
                    "2. Symbol": "AAPL",
                    "3. Last Refreshed": "2024-06-28",
                    "4. Time Zone": "America/New_York"
                },
                "Time Series (Daily)": {
                    "2024-06-28": {
                        "1. open": "191.00",
                        "2. high": "192.00",
                        "3. low": "190.00",
                        "4. close": "191.50",
                        "5. adjusted close": "191.50",
                        "6. volume": "1000000"
                    }
                }
            }
            """;

        var series = JsonSerializer.Deserialize<TimeSeriesResponse>(json, Json.Options);

        var quote = series!.DailyTimeSeries![DateOnly.FromDateTime(new DateTime(2024, 6, 28))];
        Assert.Equal(191.50m, quote.Close);
        Assert.Equal(1_000_000m, quote.Volume);
    }
}
