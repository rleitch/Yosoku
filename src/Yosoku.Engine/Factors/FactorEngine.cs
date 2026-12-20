using Yosoku.AlphaVantage.Models;
using Yosoku.Engine.Models;

namespace Yosoku.Engine.Factors;

/// <summary>
/// Stage 2: factor engineering over CompanyDataset inputs.
/// All helpers are public static for independent testability.
/// </summary>
public static class FactorEngine
{
    // ------------------------------------------------------------------
    // Time-convention helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// TTM sum of the last 4 quarterly values.
    /// </summary>
    public static decimal? TtmSum(IEnumerable<decimal?> quarterlyValues)
    {
        var list = quarterlyValues.ToList();
        if (list.Count < 4) return null;
        var last4 = list.Skip(list.Count - 4).Take(4);
        decimal sum = 0;
        foreach (var v in last4)
        {
            if (v == null) return null;
            sum += v.Value;
        }
        return sum;
    }

    /// <summary>
    /// Average of the last 2 values (for balance-sheet denominators).
    /// </summary>
    public static decimal? AverageLast2(IEnumerable<decimal?> values)
    {
        var list = values.ToList();
        if (list.Count < 2) return null;
        var last2 = list.Skip(list.Count - 2).Take(2).ToList();
        if (last2[0] == null || last2[1] == null) return null;
        var a = last2[0]!.Value;
        var b = last2[1]!.Value;
        return (a + b) / 2m;
    }

    /// <summary>
    /// Latest value (first item in the list, most recent first).
    /// </summary>
    public static decimal? Latest<T>(IEnumerable<T> items, Func<T, decimal?> selector)
    {
        foreach (var item in items)
        {
            var val = selector(item);
            if (val != null) return val;
        }
        return null;
    }

    /// <summary>
    /// Latest value at a given offset from the front (0 = most recent).
    /// </summary>
    public static decimal? LatestAtOffset<T>(IEnumerable<T> items, Func<T, decimal?> selector, int offset)
    {
        var list = items.ToList();
        if (offset < 0 || offset >= list.Count) return null;
        var val = selector(list[offset]);
        if (val != null) return val;
        // If the immediate item is null, skip forward to find a non-null
        for (var i = offset + 1; i < list.Count; i++)
        {
            val = selector(list[i]);
            if (val != null) return val;
        }
        return null;
    }

    // ------------------------------------------------------------------
    // Core building blocks (spec §2.2)
    // ------------------------------------------------------------------

    /// <summary>
    /// Effective tax rate: clip(IncomeTaxExpense / IncomeBeforeTax, 0, 0.35).
    /// Falls back to statutory rate 0.21 when denominator is non-positive.
    /// </summary>
    public static decimal TaxRate(decimal? incomeBeforeTax, decimal? incomeTaxExpense)
    {
        if (incomeBeforeTax == null || incomeTaxExpense == null) return 0.21m;
        if (incomeBeforeTax.Value <= 0) return 0.21m;
        var rate = incomeTaxExpense.Value / incomeBeforeTax.Value;
        return Math.Max(0m, Math.Min(0.35m, rate));
    }

    /// <summary>
    /// NOPAT = EBIT * (1 - taxRate).
    /// </summary>
    public static decimal? Nopat(decimal? ebit, decimal taxRate)
    {
        if (ebit == null) return null;
        return ebit.Value * (1m - taxRate);
    }

    /// <summary>
    /// Invested capital = equity + debt - cash, with 5%-of-assets floor.
    /// Debt fallback: ShortTermDebt + LongTermDebt + CapitalLeaseObligations
    /// when ShortLongTermDebtTotal is null.
    /// </summary>
    public static decimal InvestedCapital(
        decimal totalShareholderEquity,
        decimal? shortLongTermDebtTotal,
        decimal? shortTermDebt,
        decimal? longTermDebt,
        decimal? capitalLeaseObligations,
        decimal? cashAndShortTermInvestments,
        decimal? totalAssets)
    {
        var debt = shortLongTermDebtTotal
            ?? (shortTermDebt + longTermDebt + capitalLeaseObligations);

        var ic = totalShareholderEquity + (debt ?? 0m) - (cashAndShortTermInvestments ?? 0m);

        // 5% of total assets floor
        if (totalAssets != null && totalAssets.Value > 0)
        {
            var floor = totalAssets.Value * 0.05m;
            ic = ic < floor ? floor : ic;
        }

        return ic;
    }

    /// <summary>
    /// Free cash flow = OperatingCashflow - |CapitalExpenditures|.
    /// </summary>
    public static decimal? Fcf(decimal? operatingCashflow, decimal? capitalExpenditures)
    {
        if (operatingCashflow == null || capitalExpenditures == null) return null;
        return operatingCashflow.Value - Math.Abs(capitalExpenditures.Value);
    }

    /// <summary>
    /// SBC-adjusted FCF = FCF - StockBasedCompensation.
    /// </summary>
    public static decimal? FcfAdjusted(decimal? fcf, decimal? stockBasedCompensation)
    {
        if (fcf == null || stockBasedCompensation == null) return null;
        return fcf.Value - stockBasedCompensation.Value;
    }

    /// <summary>
    /// Enterprise value = MarketCap + Debt - Cash.
    /// </summary>
    public static decimal? EnterpriseValue(
        decimal? marketCap,
        decimal? shortLongTermDebtTotal,
        decimal? shortTermDebt,
        decimal? longTermDebt,
        decimal? capitalLeaseObligations,
        decimal? cashAndShortTermInvestments)
    {
        if (marketCap == null) return null;

        var debt = shortLongTermDebtTotal
            ?? (shortTermDebt + longTermDebt + capitalLeaseObligations);

        return marketCap.Value + (debt ?? 0m) - (cashAndShortTermInvestments ?? 0m);
    }

    // ------------------------------------------------------------------
    // 13 factor formulas (spec §2.3)
    // ------------------------------------------------------------------

    /// <summary>
    /// ROIC = NOPAT / avg(IC).
    /// </summary>
    public static decimal? Roic(decimal? nopat, decimal avgInvestedCapital)
    {
        if (nopat == null) return null;
        if (avgInvestedCapital == 0) return null;
        return nopat.Value / avgInvestedCapital;
    }

    /// <summary>
    /// ROE = NetIncome / avg(TotalShareholderEquity).
    /// </summary>
    public static decimal? RoE(decimal? netIncome, decimal avgEquity)
    {
        if (netIncome == null) return null;
        if (avgEquity == 0) return null;
        return netIncome.Value / avgEquity;
    }

    /// <summary>
    /// Operating margin = OperatingIncome / TotalRevenue.
    /// </summary>
    public static decimal? OperatingMargin(decimal? opIncome, decimal? revenue)
    {
        if (opIncome == null || revenue == null || revenue.Value == 0) return null;
        return opIncome.Value / revenue.Value;
    }

    /// <summary>
    /// Gross margin = GrossProfit / TotalRevenue.
    /// </summary>
    public static decimal? GrossMargin(decimal? grossProfit, decimal? revenue)
    {
        if (grossProfit == null || revenue == null || revenue.Value == 0) return null;
        return grossProfit.Value / revenue.Value;
    }

    /// <summary>
    /// FCF margin = FCF_adj / TotalRevenue.
    /// </summary>
    public static decimal? FcfMargin(decimal? fcfAdj, decimal? revenue)
    {
        if (fcfAdj == null || revenue == null || revenue.Value == 0) return null;
        return fcfAdj.Value / revenue.Value;
    }

    /// <summary>
    /// Accrual ratio = (NetIncome - OperatingCashflow) / avg(TotalAssets).
    /// Lower is better — returned raw (positive = bad).
    /// </summary>
    public static decimal? AccrualRatio(decimal? netIncome, decimal? operatingCashflow, decimal? avgAssets)
    {
        if (netIncome == null || operatingCashflow == null || avgAssets == null || avgAssets.Value == 0) return null;
        return (netIncome.Value - operatingCashflow.Value) / avgAssets.Value;
    }

    /// <summary>
    /// Cash conversion = clip(FCF / NetIncome, 0, 2).
    /// Returns null when net income is non-positive (meaningless ratio).
    /// </summary>
    public static decimal? CashConversion(decimal? fcf, decimal? netIncome)
    {
        if (fcf == null || netIncome == null || netIncome.Value <= 0) return null;
        var ratio = fcf.Value / netIncome.Value;
        return Math.Max(0m, Math.Min(2m, ratio));
    }

    /// <summary>
    /// Revenue CAGR = (Rev_t / Rev_{t-5})^(1/5) - 1.
    /// </summary>
    public static decimal? RevenueCagr(decimal? revenueNow, decimal? revenueFiveYearsAgo)
    {
        if (revenueNow == null || revenueFiveYearsAgo == null
            || revenueFiveYearsAgo.Value <= 0) return null;
        var ratio = revenueNow.Value / revenueFiveYearsAgo.Value;
        return (decimal)(Math.Pow((double)ratio, 0.2) - 1);
    }

    /// <summary>
    /// Margin stability = -stdDev(annual operating margins, last 10).
    /// Negative of volatility; higher is better.
    /// </summary>
    public static decimal? MarginStability(IReadOnlyList<decimal?> annualMargins)
    {
        if (annualMargins == null || annualMargins.Count < 2) return null;

        var values = annualMargins.Where(v => v != null).Cast<decimal>().Select(v => (double)v).ToList();
        if (values.Count < 2) return null;

        var mean = values.Average();
        var variance = values.Select(v => Math.Pow(v - mean, 2)).Sum() / (values.Count - 1);
        return -(decimal)Math.Sqrt(variance);
    }

    /// <summary>
    /// ROIC stability = -stdDev(annual ROIC values, last 10).
    /// </summary>
    public static decimal? RoicStability(IReadOnlyList<decimal?> annualRoic)
    {
        if (annualRoic == null || annualRoic.Count < 2) return null;

        var values = annualRoic.Where(v => v != null).Cast<decimal>().Select(v => (double)v).ToList();
        if (values.Count < 2) return null;

        var mean = values.Average();
        var variance = values.Select(v => Math.Pow(v - mean, 2)).Sum() / (values.Count - 1);
        return -(decimal)Math.Sqrt(variance);
    }

    /// <summary>
    /// FCF yield = FCF_adj / EnterpriseValue.
    /// </summary>
    public static decimal? FcfYield(decimal? fcfAdj, decimal? enterpriseValue)
    {
        if (fcfAdj == null || enterpriseValue == null || enterpriseValue.Value == 0) return null;
        return fcfAdj.Value / enterpriseValue.Value;
    }

    /// <summary>
    /// Net shareholder yield = (|DivPayout| + |Repurchases| - Proceeds) / MarketCap.
    /// </summary>
    public static decimal? NetShareholderYield(
        decimal? dividendPayout,
        decimal? repurchases,
        decimal? proceeds,
        decimal? marketCap)
    {
        if (marketCap == null || marketCap.Value == 0) return null;
        var numerator = Math.Abs(dividendPayout ?? 0m)
                      + Math.Abs(repurchases ?? 0m)
                      - (proceeds ?? 0m);
        return numerator / marketCap.Value;
    }

    /// <summary>
    /// Dilution = (Shares_t / Shares_{t-3})^(1/3) - 1.
    /// Lower is better — returned raw.
    /// </summary>
    public static decimal? Dilution(decimal? sharesNow, decimal? sharesThreeYearsAgo)
    {
        if (sharesNow == null || sharesThreeYearsAgo == null || sharesThreeYearsAgo.Value == 0) return null;
        var ratio = sharesNow.Value / sharesThreeYearsAgo.Value;
        return (decimal)(Math.Pow((double)ratio, 1.0 / 3.0) - 1);
    }

    // ------------------------------------------------------------------
    // Under-investment diagnostic (spec §2.4)
    // ------------------------------------------------------------------

    /// <summary>
    /// Checks if capex/D&amp;A ratio persists below 0.7 for the last 3 years.
    /// Returns (haircut: 0.9 or 1.0, flag: descriptive string or null).
    /// </summary>
    public static (decimal Haircut, string? Flag) UnderInvestmentDiagnostic(
        IReadOnlyList<decimal?> annualCapex,
        IReadOnlyList<decimal?> annualDa)
    {
        var n = Math.Min(annualCapex.Count, annualDa.Count);
        if (n < 3) return (1.0m, null);

        var last3Capex = annualCapex.Skip(n - 3).Take(3).ToList();
        var last3Da = annualDa.Skip(n - 3).Take(3).ToList();

        // All three years must have valid D&A to compute ratio
        if (last3Capex.Any(v => v == null) || last3Da.Any(v => v == null || v.Value == 0))
            return (1.0m, null);

        var ratios = last3Capex.Zip(last3Da, (c, d) => (c!.Value) / (d!.Value)).ToList();
        if (ratios.Any(r => r < 0.7m))
            return (0.9m, "Capex/D&A < 0.7 in last 3 years — 10% haircut on FCF-based factors");

        return (1.0m, null);
    }

    // ------------------------------------------------------------------
    // Time blend (spec §3.5)
    // ------------------------------------------------------------------

    /// <summary>
    /// Blends TTM value with 5-year average: 0.5 * TTM + 0.5 * Avg5Y.
    /// </summary>
    public static decimal? TimeBlend(decimal? ttmValue, IReadOnlyList<decimal?> annualValues)
    {
        if (ttmValue == null) return null;

        var n = annualValues.Count;
        if (n < 5) return ttmValue; // not enough years for blend

        var last5 = annualValues.Skip(n - 5).Take(5).ToList();
        var valid = last5.Where(v => v != null).ToList();
        if (valid.Count == 0) return ttmValue;

        var avg5y = valid.Average(v => (double)(v!.Value));
        return 0.5m * ttmValue.Value + 0.5m * (decimal)avg5y;
    }

    // ------------------------------------------------------------------
    // Internal helper: compute annual ROIC list
    // ------------------------------------------------------------------

    private static IReadOnlyList<decimal?> ComputeAnnualRoic(
        CompanyStatements<IncomeStatement> income,
        CompanyStatements<BalanceSheet> balance)
    {
        var result = new List<decimal?>();
        for (var i = 0; i < income.AnnualReports.Count; i++)
        {
            var ai = income.AnnualReports[i];
            var bi = balance.AnnualReports[Math.Min(i, balance.AnnualReports.Count - 1)];
            if (ai.Ebit == null || ai.IncomeBeforeTax == null || ai.IncomeTaxExpense == null
                || bi.TotalShareholderEquity == null || bi.ShortLongTermDebtTotal == null
                || bi.CashAndShortTermInvestments == null || bi.TotalAssets == null) continue;

            var tr = TaxRate(ai.IncomeBeforeTax, ai.IncomeTaxExpense);
            var n = Nopat(ai.Ebit, tr);
            var ic = InvestedCapital(
                bi.TotalShareholderEquity.Value,
                bi.ShortLongTermDebtTotal,
                bi.ShortTermDebt, bi.LongTermDebt, bi.CapitalLeaseObligations,
                bi.CashAndShortTermInvestments, bi.TotalAssets);
            if (n != null && ic > 0)
                result.Add(Roic(n, ic));
        }
        return result;
    }

    // ------------------------------------------------------------------
    // Internal helper: compute annual operating margin list
    // ------------------------------------------------------------------

    private static IReadOnlyList<decimal?> ComputeAnnualOpMargins(
        CompanyStatements<IncomeStatement> income)
    {
        return income.AnnualReports.Select(r =>
            r.TotalRevenue != null && r.OperatingIncome != null
                ? (decimal?)(r.OperatingIncome.Value / r.TotalRevenue.Value)
                : null).ToList();
    }

    // ------------------------------------------------------------------
    // Main entry point
    // ------------------------------------------------------------------

    /// <summary>
    /// Computes all 13 factors from a CompanyDataset.
    /// Returns null if required data is missing.
    /// </summary>
    public static FactorSet? ComputeFactors(CompanyDataset dataset)
    {
        if (dataset == null) return null;
        var flags = new List<string>();

        // Ensure all data is present
        if (dataset.Income == null || dataset.Balance == null || dataset.CashFlow == null)
            return null;
        if (dataset.Income.QuarterlyReports.Count < 4) return null;
        if (dataset.Income.AnnualReports.Count < 5) return null;
        if (dataset.Balance.AnnualReports.Count < 5) return null;
        if (dataset.CashFlow.AnnualReports.Count < 5) return null;

        var income = dataset.Income;
        var balance = dataset.Balance;
        var cashFlow = dataset.CashFlow;

        // --- Building blocks ---

        // Tax rate (from latest annual income statement)
        var latestIncome = income.AnnualReports.Last();
        var taxRate = TaxRate(latestIncome.IncomeBeforeTax, latestIncome.IncomeTaxExpense);

        // NOPAT (from latest annual)
        var nopat = Nopat(latestIncome.Ebit, taxRate);

        // Invested capital (from latest annual balance sheet)
        var latestBalance = balance.AnnualReports.Last();
        var ic = InvestedCapital(
            latestBalance.TotalShareholderEquity ?? 0m,
            latestBalance.ShortLongTermDebtTotal,
            latestBalance.ShortTermDebt,
            latestBalance.LongTermDebt,
            latestBalance.CapitalLeaseObligations,
            latestBalance.CashAndShortTermInvestments,
            latestBalance.TotalAssets);

        // --- TTM values (from last 4 quarterly reports) ---
        var qIncome = income.QuarterlyReports;
        var qCashFlow = cashFlow.QuarterlyReports;

        // NOPAT per quarter then sum for TTM
        var nopatTtm = TtmSum(qIncome.TakeLast(4).Select(r =>
        {
            if (r.Ebit == null) return (decimal?)null;
            var tr = TaxRate(r.IncomeBeforeTax, r.IncomeTaxExpense);
            return r.Ebit.Value * (1m - tr);
        }));

        var netIncomeTtm = TtmSum(qIncome.TakeLast(4).Select(r => r.NetIncome));
        var opIncomeTtm = TtmSum(qIncome.TakeLast(4).Select(r => r.OperatingIncome));
        var revenueTtm = TtmSum(qIncome.TakeLast(4).Select(r => r.TotalRevenue));
        var grossProfitTtm = TtmSum(qIncome.TakeLast(4).Select(r => r.GrossProfit));
        var operatingCashflowTtm = TtmSum(qCashFlow.TakeLast(4).Select(r => r.OperatingCashflow));
        var capexTtm = TtmSum(qCashFlow.TakeLast(4).Select(r => r.CapitalExpenditures));
        var sbcTtm = TtmSum(qCashFlow.TakeLast(4).Select(r => r.StockBasedCompensation));

        // Balance sheet averages (latest + prior year)
        var avgEquity = AverageLast2(balance.AnnualReports.Select(r => r.TotalShareholderEquity));
        var avgAssets = AverageLast2(balance.AnnualReports.Select(r => r.TotalAssets));

        // FCF and variants
        var fcf = Fcf(operatingCashflowTtm, capexTtm);
        var fcfAdj = FcfAdjusted(fcf, sbcTtm);

        // Enterprise value (from overview + latest balance sheet)
        var ev = EnterpriseValue(
            dataset.Overview?.MarketCapitalization,
            latestBalance.ShortLongTermDebtTotal,
            latestBalance.ShortTermDebt,
            latestBalance.LongTermDebt,
            latestBalance.CapitalLeaseObligations,
            latestBalance.CashAndShortTermInvestments);

        // --- 13 factor formulas ---
        var factors = new Dictionary<string, decimal?>
        {
            [FactorNames.Roic] = Roic(nopat, ic),
            [FactorNames.RoE] = RoE(netIncomeTtm, avgEquity ?? 0m),
            [FactorNames.OperatingMargin] = OperatingMargin(opIncomeTtm, revenueTtm),
            [FactorNames.GrossMargin] = GrossMargin(grossProfitTtm, revenueTtm),
            [FactorNames.FcfMargin] = FcfMargin(fcfAdj, revenueTtm),
            [FactorNames.AccrualRatio] = AccrualRatio(netIncomeTtm, operatingCashflowTtm, avgAssets),
            [FactorNames.CashConversion] = CashConversion(fcf, netIncomeTtm),
            [FactorNames.FcfYield] = FcfYield(fcfAdj, ev),
        };

        // Revenue CAGR (from annual reports)
        var annualRevenues = income.AnnualReports.Select(r => r.TotalRevenue).ToList();
        if (annualRevenues.Count >= 6)
        {
            factors[FactorNames.RevenueCagr] = RevenueCagr(
                annualRevenues.Last(),
                annualRevenues[0]);
        }

        // Margin stability (last 10 annual operating margins)
        var annualOpMargins = ComputeAnnualOpMargins(income);
        factors[FactorNames.MarginStability] = MarginStability(annualOpMargins);

        // ROIC stability (last 10 annual ROIC values)
        var annualRoicList = ComputeAnnualRoic(income, balance);
        factors[FactorNames.RoicStability] = RoicStability(annualRoicList);

        // Net shareholder yield
        var latestCashFlow = cashFlow.AnnualReports.Last();
        factors[FactorNames.NetShareholderYield] = NetShareholderYield(
            latestCashFlow.DividendPayout,
            latestCashFlow.PaymentsForRepurchaseOfCommonStock,
            latestCashFlow.ProceedsFromIssuanceOfCommonStock,
            dataset.Overview?.MarketCapitalization);

        // Dilution (from annual balance sheets)
        var annualShares = balance.AnnualReports.Select(r => r.CommonStockSharesOutstanding).ToList();
        if (annualShares.Count >= 4)
        {
            factors[FactorNames.Dilution] = Dilution(annualShares.Last(), annualShares[0]);
        }

        // --- Under-investment diagnostic ---
        var annualCapexList = cashFlow.AnnualReports.Select(r => r.CapitalExpenditures).ToList();
        var annualDaList = cashFlow.AnnualReports.Select(r => r.DepreciationDepletionAndAmortization).ToList();
        var (haircut, flag) = UnderInvestmentDiagnostic(annualCapexList, annualDaList);
        if (flag != null) flags.Add(flag);

        // --- Time blend for level factors ---
        var annualRoicValues = ComputeAnnualRoic(income, balance);

        // Blend ROIC
        var roicTtm = factors[FactorNames.Roic];
        var roicBlended = TimeBlend(roicTtm, annualRoicValues);
        factors[FactorNames.Roic] = roicBlended;

        // Blend operating margin
        var opMarginTtm = factors[FactorNames.OperatingMargin];
        var opMarginBlended = TimeBlend(opMarginTtm, annualOpMargins);
        factors[FactorNames.OperatingMargin] = opMarginBlended;

        // Apply haircut to FCF-based factors
        if (haircut < 1.0m)
        {
            foreach (var key in new[] { FactorNames.FcfMargin, FactorNames.CashConversion, FactorNames.FcfYield })
            {
                if (factors[key] != null)
                {
                    var val = factors[key]!.Value;
                    factors[key] = val * haircut;
                }
            }
        }

        return new FactorSet(dataset.Symbol, factors, flags);
    }
}
