using Yosoku.AlphaVantage.Models;
using Yosoku.Engine.Models;

namespace Yosoku.Engine.Gates;

/// <summary>
/// Stage 1: Gate evaluation. Non-compensatory — every gate must pass.
/// Returns the list of failed gate names for diagnostic display.
/// Gate order (cheapest first):
/// 1. Fetch success
/// 2. Asset type
/// 3. Sector exclusion
/// 4. Market cap band
/// 5. History requirements
/// 6. Currency consistency
/// 7. Solvency
/// 8. Profitability floor
/// 9. Data quality (EBITDA reconciliation)
/// </summary>
public static class GateEvaluator
{
    private const int MinAnnualReports = 5;
    private const int MinQuarterlyReports = 4;
    private const int MaxQuarterlyGapDays = 120;
    private const decimal EbitdaReconciliationThreshold = 0.05m;

    /// <summary>
    /// Evaluates all gates for a single company.
    /// </summary>
    public static GateResult Evaluate(CompanyDataset company, ScoringOptions options)
    {
        var failedGates = new List<string>();

        // Gate 1: Fetch success
        if (company.FetchError != null)
            failedGates.Add("fetch_error");

        // Gate 2: Asset type
        if (company.Overview?.AssetType != "Common Stock")
            failedGates.Add("asset_type");

        // Gate 3: Sector exclusion
        if (company.Overview?.Sector != null && options.ExcludedSectors.Contains(company.Overview.Sector))
            failedGates.Add("sector_exclusion");

        // Gate 4: Market cap band
        if (company.Overview?.MarketCapitalization == null)
            failedGates.Add("market_cap_missing");
        else if (company.Overview.MarketCapitalization < options.MinMarketCap
              || company.Overview.MarketCapitalization > options.MaxMarketCap)
            failedGates.Add("market_cap_out_of_band");

        // Gate 5: History
        var historyResult = CheckHistory(company);
        if (historyResult != null)
            failedGates.Add(historyResult);

        // Gate 6: Currency consistency
        var currencyResult = CheckCurrencyConsistency(company);
        if (currencyResult != null)
            failedGates.Add(currencyResult);

        // Gate 7: Solvency
        var solvencyResult = CheckSolvency(company);
        if (solvencyResult != null)
            failedGates.Add(solvencyResult);

        // Gate 8: Profitability floor
        var profitResult = CheckProfitability(company);
        if (profitResult != null)
            failedGates.Add(profitResult);

        // Gate 9: Data quality (EBITDA reconciliation)
        var ebitdaResult = CheckEbitdaReconciliation(company);
        if (ebitdaResult != null)
            failedGates.Add(ebitdaResult);

        return new GateResult(company.Symbol, failedGates.Count == 0, failedGates);
    }

    private static string? CheckHistory(CompanyDataset company)
    {
        // Check ≥5 annual reports for each statement type
        if (company.Income?.AnnualReports.Count < MinAnnualReports)
            return "history_insufficient_annual";
        if (company.Balance?.AnnualReports.Count < MinAnnualReports)
            return "history_insufficient_annual";
        if (company.CashFlow?.AnnualReports.Count < MinAnnualReports)
            return "history_insufficient_annual";

        // Collect all unique quarterly fiscal dates
        var dates = new HashSet<DateOnly>();
        foreach (var q in company.Income?.QuarterlyReports ?? Enumerable.Empty<IncomeStatement>())
            dates.Add(q.FiscalDateEnding);
        foreach (var q in company.Balance?.QuarterlyReports ?? Enumerable.Empty<BalanceSheet>())
            dates.Add(q.FiscalDateEnding);
        foreach (var q in company.CashFlow?.QuarterlyReports ?? Enumerable.Empty<CashFlow>())
            dates.Add(q.FiscalDateEnding);

        if (dates.Count < MinQuarterlyReports)
            return "history_insufficient_quarterly";

        // Check consecutive gaps — find longest chain where adjacent gaps ≤ 120 days
        var sorted = dates.OrderBy(d => d).ToList();
        var maxChain = 1;
        var currentChain = 1;
        for (var i = 1; i < sorted.Count; i++)
        {
            var gap = sorted[i].DayNumber - sorted[i - 1].DayNumber;
            if (gap <= MaxQuarterlyGapDays)
            {
                currentChain++;
                maxChain = Math.Max(maxChain, currentChain);
            }
            else
            {
                currentChain = 1;
            }
        }

        if (maxChain < MinQuarterlyReports)
            return "history_quarterly_gap";

        return null;
    }

    private static string? CheckCurrencyConsistency(CompanyDataset company)
    {
        var currencies = new HashSet<string?>(StringComparer.Ordinal);

        foreach (var q in company.Income?.QuarterlyReports ?? Enumerable.Empty<IncomeStatement>())
            currencies.Add(q.ReportedCurrency);

        foreach (var q in company.Balance?.QuarterlyReports ?? Enumerable.Empty<BalanceSheet>())
            currencies.Add(q.ReportedCurrency);

        foreach (var q in company.CashFlow?.QuarterlyReports ?? Enumerable.Empty<CashFlow>())
            currencies.Add(q.ReportedCurrency);

        var nonNull = currencies.Where(c => c != null).ToHashSet(StringComparer.Ordinal);

        return nonNull.Count > 1 ? "currency_inconsistency" : null;
    }

    private static string? CheckSolvency(CompanyDataset company)
    {
        // Check latest TotalShareholderEquity > 0
        var latestBalance = company.Balance?.AnnualReports.LastOrDefault();
        if (latestBalance?.TotalShareholderEquity == null || latestBalance.TotalShareholderEquity <= 0)
            return "solvency_negative_equity";

        // Check TTM EBIT / InterestExpense ≥ 2
        var quarterlyIncome = company.Income?.QuarterlyReports;
        if (quarterlyIncome == null || quarterlyIncome.Count < 4)
            return "solvency_insufficient_data";

        var last4 = quarterlyIncome.TakeLast(4).ToList();

        // TTM EBIT
        decimal ttmEbit = 0m;
        foreach (var x in last4)
        {
            if (x.Ebit == null) return "solvency_insufficient_data";
            ttmEbit += x.Ebit.Value;
        }

        // TTM InterestExpense (null treated as 0)
        decimal ttmInterest = 0m;
        foreach (var x in last4)
        {
            ttmInterest += x.InterestExpense ?? 0m;
        }

        // Auto-pass when interest expense is null or zero
        if (ttmInterest == 0m)
            return null;

        if (ttmEbit <= 0m)
            return "solvency_insufficient_data";

        var coverage = ttmEbit / ttmInterest;
        if (coverage < 2m)
            return "solvency_interest_coverage";

        return null;
    }

    private static string? CheckProfitability(CompanyDataset company)
    {
        var quarterlyIncome = company.Income?.QuarterlyReports;
        var quarterlyCashFlow = company.CashFlow?.QuarterlyReports;

        if (quarterlyIncome == null || quarterlyIncome.Count < 4)
            return "profitability_insufficient_data_income";

        if (quarterlyCashFlow == null || quarterlyCashFlow.Count < 4)
            return "profitability_insufficient_data_cashflow";

        var last4Income = quarterlyIncome.TakeLast(4).ToList();
        var last4CashFlow = quarterlyCashFlow.TakeLast(4).ToList();

        // TTM OperatingIncome
        decimal ttmOpIncome = 0m;
        foreach (var x in last4Income)
        {
            if (x.OperatingIncome == null) return "profitability_null_op_income";
            ttmOpIncome += x.OperatingIncome.Value;
        }

        // TTM OperatingCashflow
        decimal ttmOpCashflow = 0m;
        foreach (var x in last4CashFlow)
        {
            if (x.OperatingCashflow == null) return "profitability_null_op_cashflow";
            ttmOpCashflow += x.OperatingCashflow.Value;
        }

        if (ttmOpIncome <= 0m)
            return "profitability_negative_op_income";

        if (ttmOpCashflow <= 0m)
            return "profitability_negative_op_cashflow";

        return null;
    }

    private static string? CheckEbitdaReconciliation(CompanyDataset company)
    {
        var quarterlyIncome = company.Income?.QuarterlyReports;
        if (quarterlyIncome == null || quarterlyIncome.Count < 1)
            return null; // Can't check without data

        var latest = quarterlyIncome.Last();
        if (latest.Ebitda == null || latest.Ebit == null || latest.DepreciationAndAmortization == null)
            return null; // Can't check if data is missing

        var ebitda = latest.Ebitda.Value;
        var ebitPlusDa = latest.Ebit.Value + latest.DepreciationAndAmortization.Value;

        if (ebitda == 0m)
        {
            // If EBITDA is zero, any non-zero EBIT+D&A is a mismatch
            return ebitPlusDa != 0m ? "data_quality_ebitda_mismatch" : null;
        }

        var deviation = Math.Abs(ebitda - ebitPlusDa) / Math.Abs(ebitda);
        return deviation > EbitdaReconciliationThreshold ? "data_quality_ebitda_mismatch" : null;
    }
}
