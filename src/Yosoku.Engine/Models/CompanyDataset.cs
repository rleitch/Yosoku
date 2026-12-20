using Yosoku.AlphaVantage.Models;

namespace Yosoku.Engine.Models;

/// <summary>
/// Aggregated data for one company, ready for scoring.
/// </summary>
public sealed record CompanyDataset(
    string Symbol,
    CompanyOverview? Overview,
    CompanyStatements<IncomeStatement>? Income,
    CompanyStatements<BalanceSheet>? Balance,
    CompanyStatements<CashFlow>? CashFlow,
    TimeSeriesResponse? DailySeries,
    string? FetchError);
