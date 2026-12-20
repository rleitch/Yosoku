using Yosoku.AlphaVantage.Models;
using Yosoku.Engine.Gates;
using Yosoku.Engine.Models;
using Yosoku.Engine.Pipeline;
using Xunit;

namespace Yosoku.Engine.Tests.Gates;

public class GateEvaluatorTests
{
    // ------------------------------------------------------------------
    // Synthetic data helpers
    // ------------------------------------------------------------------

    private static CompanyDataset CreateValidCompany(
        string symbol = "TEST",
        string? assetType = "Common Stock",
        string? sector = "Industrials",
        decimal? marketCap = 5_000_000_000m,
        string? fetchError = null,
        bool zeroInterest = false)
    {
        var overview = new CompanyOverview
        {
            Symbol = symbol,
            AssetType = assetType ?? "Common Stock",
            Name = "Test Corp",
            Description = "Test",
            CIK = "000001",
            Exchange = "NASDAQ",
            Currency = "USD",
            Country = "US",
            Sector = sector ?? "Industrials",
            Industry = "Test",
            Address = "123 Test St",
            OfficialSite = "https://test.com",
            FiscalYearEnd = "December",
            LatestQuarter = "2024-09-30",
            MarketCapitalization = marketCap,
            AnalystRatingStrongBuy = "0",
            AnalystRatingBuy = "0",
            AnalystRatingHold = "0",
            AnalystRatingSell = "0",
            AnalystRatingStrongSell = "0",
            DividendDate = "2024-12-01",
            ExDividendDate = "2024-11-15",
        };

        var incomeAnnual = new List<IncomeStatement>();
        var balanceAnnual = new List<BalanceSheet>();
        var cashFlowAnnual = new List<CashFlow>();

        for (var year = 2018; year <= 2024; year++)
        {
            var endDate = new DateOnly(year, 12, 31);
            var m = year - 2017;

            incomeAnnual.Add(new IncomeStatement
            {
                FiscalDateEnding = endDate,
                TotalRevenue = 1000m * m,
                OperatingIncome = 100m * m,
                Ebit = 100m * m,
                Ebitda = 120m * m,
                NetIncome = 70m * m,
                DepreciationAndAmortization = 20m * m,
                InterestExpense = zeroInterest ? 0m : 10m,
                IncomeBeforeTax = 100m * m,
                IncomeTaxExpense = 21m * m,
                ReportedCurrency = "USD",
            });

            balanceAnnual.Add(new BalanceSheet
            {
                FiscalDateEnding = endDate,
                TotalAssets = 2000m * m,
                TotalShareholderEquity = 500m * m,
                ShortLongTermDebtTotal = 200m * m,
                CashAndShortTermInvestments = 100m * m,
                CommonStockSharesOutstanding = 100m * m,
                ReportedCurrency = "USD",
            });

            cashFlowAnnual.Add(new CashFlow
            {
                FiscalDateEnding = endDate,
                OperatingCashflow = 120m * m,
                CapitalExpenditures = 30m * m,
                DepreciationDepletionAndAmortization = 20m * m,
                ReportedCurrency = "USD",
            });
        }

        var incomeQuarterly = new List<IncomeStatement>();
        var balanceQuarterly = new List<BalanceSheet>();
        var cashFlowQuarterly = new List<CashFlow>();

        var quarters = new[]
        {
            (2023, 3, 31), (2023, 6, 30), (2023, 9, 30), (2023, 12, 31),
            (2024, 3, 31), (2024, 6, 30), (2024, 9, 30), (2024, 12, 31)
        };

        foreach (var (year, month, day) in quarters)
        {
            var endDate = new DateOnly(year, month, day);
            var qIdx = (year - 2023) * 4 + month / 3;
            var m = 8 + qIdx;

            incomeQuarterly.Add(new IncomeStatement
            {
                FiscalDateEnding = endDate,
                TotalRevenue = 250m * m,
                OperatingIncome = 25m * m,
                Ebit = 25m * m,
                Ebitda = 30m * m,
                NetIncome = 17m * m,
                DepreciationAndAmortization = 5m * m,
                InterestExpense = zeroInterest ? 0m : 2m,
                IncomeBeforeTax = 25m * m,
                IncomeTaxExpense = 5m * m,
                ReportedCurrency = "USD",
            });

            balanceQuarterly.Add(new BalanceSheet
            {
                FiscalDateEnding = endDate,
                TotalAssets = 500m * m,
                TotalShareholderEquity = 125m * m,
                ShortLongTermDebtTotal = 50m * m,
                CashAndShortTermInvestments = 25m * m,
                CommonStockSharesOutstanding = 100m * m,
                ReportedCurrency = "USD",
            });

            cashFlowQuarterly.Add(new CashFlow
            {
                FiscalDateEnding = endDate,
                OperatingCashflow = 30m * m,
                CapitalExpenditures = 7m * m,
                DepreciationDepletionAndAmortization = 5m * m,
                ReportedCurrency = "USD",
            });
        }

        return new CompanyDataset(
            symbol,
            overview,
            new CompanyStatements<IncomeStatement>
            {
                Symbol = symbol,
                AnnualReports = incomeAnnual,
                QuarterlyReports = incomeQuarterly,
            },
            new CompanyStatements<BalanceSheet>
            {
                Symbol = symbol,
                AnnualReports = balanceAnnual,
                QuarterlyReports = balanceQuarterly,
            },
            new CompanyStatements<CashFlow>
            {
                Symbol = symbol,
                AnnualReports = cashFlowAnnual,
                QuarterlyReports = cashFlowQuarterly,
            },
            null,
            fetchError);
    }

    private static CompanyDataset CreateCompanyWithQuarterlyGap()
    {
        var overview = new CompanyOverview
        {
            Symbol = "GAP",
            AssetType = "Common Stock",
            Name = "Gap Corp",
            Description = "Test",
            CIK = "000001",
            Exchange = "NASDAQ",
            Currency = "USD",
            Country = "US",
            Sector = "Industrials",
            Industry = "Test",
            Address = "123 Test St",
            OfficialSite = "https://test.com",
            FiscalYearEnd = "December",
            LatestQuarter = "2024-09-30",
            MarketCapitalization = 5_000_000_000m,
            AnalystRatingStrongBuy = "0",
            AnalystRatingBuy = "0",
            AnalystRatingHold = "0",
            AnalystRatingSell = "0",
            AnalystRatingStrongSell = "0",
            DividendDate = "2024-12-01",
            ExDividendDate = "2024-11-15",
        };

        var incomeAnnual = new List<IncomeStatement>();
        var balanceAnnual = new List<BalanceSheet>();
        var cashFlowAnnual = new List<CashFlow>();

        for (var year = 2018; year <= 2024; year++)
        {
            var endDate = new DateOnly(year, 12, 31);
            var m = year - 2017;

            incomeAnnual.Add(new IncomeStatement
            {
                FiscalDateEnding = endDate,
                TotalRevenue = 1000m * m,
                OperatingIncome = 100m * m,
                Ebit = 100m * m,
                Ebitda = 120m * m,
                NetIncome = 70m * m,
                DepreciationAndAmortization = 20m * m,
                InterestExpense = 10m,
                IncomeBeforeTax = 100m * m,
                IncomeTaxExpense = 21m * m,
                ReportedCurrency = "USD",
            });

            balanceAnnual.Add(new BalanceSheet
            {
                FiscalDateEnding = endDate,
                TotalAssets = 2000m * m,
                TotalShareholderEquity = 500m * m,
                ShortLongTermDebtTotal = 200m * m,
                CashAndShortTermInvestments = 100m * m,
                CommonStockSharesOutstanding = 100m * m,
                ReportedCurrency = "USD",
            });

            cashFlowAnnual.Add(new CashFlow
            {
                FiscalDateEnding = endDate,
                OperatingCashflow = 120m * m,
                CapitalExpenditures = 30m * m,
                DepreciationDepletionAndAmortization = 20m * m,
                ReportedCurrency = "USD",
            });
        }

        // Quarterly reports with a gap > 120 days between Q3 2023 and Q1 2024
        var incomeQuarterly = new List<IncomeStatement>
        {
            new() { FiscalDateEnding = new DateOnly(2023,3,31),
                TotalRevenue = 250m, OperatingIncome = 25m, Ebit = 25m, Ebitda = 30m,
                NetIncome = 17m, DepreciationAndAmortization = 5m, InterestExpense = 2m,
                IncomeBeforeTax = 25m, IncomeTaxExpense = 5m, ReportedCurrency = "USD" },
            new() { FiscalDateEnding = new DateOnly(2023,6,30),
                TotalRevenue = 500m, OperatingIncome = 50m, Ebit = 50m, Ebitda = 60m,
                NetIncome = 34m, DepreciationAndAmortization = 10m, InterestExpense = 2m,
                IncomeBeforeTax = 50m, IncomeTaxExpense = 10m, ReportedCurrency = "USD" },
            new() { FiscalDateEnding = new DateOnly(2023,9,30),
                TotalRevenue = 750m, OperatingIncome = 75m, Ebit = 75m, Ebitda = 90m,
                NetIncome = 51m, DepreciationAndAmortization = 15m, InterestExpense = 2m,
                IncomeBeforeTax = 75m, IncomeTaxExpense = 15m, ReportedCurrency = "USD" },
            // Gap here: next report is 2024-03-31 (184 days later)
            new() { FiscalDateEnding = new DateOnly(2024,3,31),
                TotalRevenue = 1000m, OperatingIncome = 100m, Ebit = 100m, Ebitda = 120m,
                NetIncome = 68m, DepreciationAndAmortization = 20m, InterestExpense = 2m,
                IncomeBeforeTax = 100m, IncomeTaxExpense = 21m, ReportedCurrency = "USD" },
            new() { FiscalDateEnding = new DateOnly(2024,6,30),
                TotalRevenue = 1250m, OperatingIncome = 125m, Ebit = 125m, Ebitda = 150m,
                NetIncome = 85m, DepreciationAndAmortization = 25m, InterestExpense = 2m,
                IncomeBeforeTax = 125m, IncomeTaxExpense = 26m, ReportedCurrency = "USD" },
        };

        var balanceQuarterly = new List<BalanceSheet>();
        var cashFlowQuarterly = new List<CashFlow>();

        foreach (var q in incomeQuarterly)
        {
            balanceQuarterly.Add(new BalanceSheet
            {
                FiscalDateEnding = q.FiscalDateEnding,
                TotalAssets = 500m,
                TotalShareholderEquity = 125m,
                ShortLongTermDebtTotal = 50m,
                CashAndShortTermInvestments = 25m,
                CommonStockSharesOutstanding = 100m,
                ReportedCurrency = "USD",
            });
            cashFlowQuarterly.Add(new CashFlow
            {
                FiscalDateEnding = q.FiscalDateEnding,
                OperatingCashflow = 30m,
                CapitalExpenditures = 7m,
                DepreciationDepletionAndAmortization = 5m,
                ReportedCurrency = "USD",
            });
        }

        return new CompanyDataset(
            "GAP",
            overview,
            new CompanyStatements<IncomeStatement>
            {
                Symbol = "GAP",
                AnnualReports = incomeAnnual,
                QuarterlyReports = incomeQuarterly,
            },
            new CompanyStatements<BalanceSheet>
            {
                Symbol = "GAP",
                AnnualReports = balanceAnnual,
                QuarterlyReports = balanceQuarterly,
            },
            new CompanyStatements<CashFlow>
            {
                Symbol = "GAP",
                AnnualReports = cashFlowAnnual,
                QuarterlyReports = cashFlowQuarterly,
            },
            null,
            null);
    }

    private static CompanyDataset CreateCompanyWithNegativeEquity()
    {
        var company = CreateValidCompany();
        company.Balance!.AnnualReports[^1] = new BalanceSheet
        {
            FiscalDateEnding = new DateOnly(2024, 12, 31),
            TotalAssets = 2000m,
            TotalShareholderEquity = -100m,
            ShortLongTermDebtTotal = 200m,
            CashAndShortTermInvestments = 100m,
            CommonStockSharesOutstanding = 100m,
            ReportedCurrency = "USD",
        };
        return company;
    }

    private static CompanyDataset CreateCompanyWithLowInterestCoverage()
    {
        var overview = new CompanyOverview
        {
            Symbol = "LOWIC",
            AssetType = "Common Stock",
            Name = "Low Interest Corp",
            Description = "Test",
            CIK = "000001",
            Exchange = "NASDAQ",
            Currency = "USD",
            Country = "US",
            Sector = "Industrials",
            Industry = "Test",
            Address = "123 Test St",
            OfficialSite = "https://test.com",
            FiscalYearEnd = "December",
            LatestQuarter = "2024-09-30",
            MarketCapitalization = 5_000_000_000m,
            AnalystRatingStrongBuy = "0",
            AnalystRatingBuy = "0",
            AnalystRatingHold = "0",
            AnalystRatingSell = "0",
            AnalystRatingStrongSell = "0",
            DividendDate = "2024-12-01",
            ExDividendDate = "2024-11-15",
        };

        var incomeAnnual = new List<IncomeStatement>();
        var balanceAnnual = new List<BalanceSheet>();
        var cashFlowAnnual = new List<CashFlow>();

        for (var year = 2018; year <= 2024; year++)
        {
            var endDate = new DateOnly(year, 12, 31);
            var m = year - 2017;

            incomeAnnual.Add(new IncomeStatement
            {
                FiscalDateEnding = endDate,
                TotalRevenue = 1000m * m,
                OperatingIncome = 100m * m,
                Ebit = 100m * m,
                Ebitda = 120m * m,
                NetIncome = 70m * m,
                DepreciationAndAmortization = 20m * m,
                InterestExpense = 10m,
                IncomeBeforeTax = 100m * m,
                IncomeTaxExpense = 21m * m,
                ReportedCurrency = "USD",
            });

            balanceAnnual.Add(new BalanceSheet
            {
                FiscalDateEnding = endDate,
                TotalAssets = 2000m * m,
                TotalShareholderEquity = 500m * m,
                ShortLongTermDebtTotal = 200m * m,
                CashAndShortTermInvestments = 100m * m,
                CommonStockSharesOutstanding = 100m * m,
                ReportedCurrency = "USD",
            });

            cashFlowAnnual.Add(new CashFlow
            {
                FiscalDateEnding = endDate,
                OperatingCashflow = 120m * m,
                CapitalExpenditures = 30m * m,
                DepreciationDepletionAndAmortization = 20m * m,
                ReportedCurrency = "USD",
            });
        }

        var incomeQuarterly = new List<IncomeStatement>();
        var balanceQuarterly = new List<BalanceSheet>();
        var cashFlowQuarterly = new List<CashFlow>();

        var quarters = new[]
        {
            (2023, 3, 31), (2023, 6, 30), (2023, 9, 30), (2023, 12, 31),
            (2024, 3, 31), (2024, 6, 30), (2024, 9, 30), (2024, 12, 31)
        };

        foreach (var (year, month, day) in quarters)
        {
            var endDate = new DateOnly(year, month, day);
            var qIdx = (year - 2023) * 4 + month / 3;
            var m = 8 + qIdx;

            // Low EBIT (2.5) vs high interest (2) => coverage = 2.5/8 = 0.3125 < 2
            incomeQuarterly.Add(new IncomeStatement
            {
                FiscalDateEnding = endDate,
                TotalRevenue = 250m * m,
                OperatingIncome = 25m * m,
                Ebit = 2.5m,
                Ebitda = 30m * m,
                NetIncome = 17m * m,
                DepreciationAndAmortization = 5m * m,
                InterestExpense = 2m,
                IncomeBeforeTax = 25m * m,
                IncomeTaxExpense = 5m * m,
                ReportedCurrency = "USD",
            });

            balanceQuarterly.Add(new BalanceSheet
            {
                FiscalDateEnding = endDate,
                TotalAssets = 500m * m,
                TotalShareholderEquity = 125m * m,
                ShortLongTermDebtTotal = 50m * m,
                CashAndShortTermInvestments = 25m * m,
                CommonStockSharesOutstanding = 100m * m,
                ReportedCurrency = "USD",
            });

            cashFlowQuarterly.Add(new CashFlow
            {
                FiscalDateEnding = endDate,
                OperatingCashflow = 30m * m,
                CapitalExpenditures = 7m * m,
                DepreciationDepletionAndAmortization = 5m * m,
                ReportedCurrency = "USD",
            });
        }

        return new CompanyDataset(
            "LOWIC",
            overview,
            new CompanyStatements<IncomeStatement>
            {
                Symbol = "LOWIC",
                AnnualReports = incomeAnnual,
                QuarterlyReports = incomeQuarterly,
            },
            new CompanyStatements<BalanceSheet>
            {
                Symbol = "LOWIC",
                AnnualReports = balanceAnnual,
                QuarterlyReports = balanceQuarterly,
            },
            new CompanyStatements<CashFlow>
            {
                Symbol = "LOWIC",
                AnnualReports = cashFlowAnnual,
                QuarterlyReports = cashFlowQuarterly,
            },
            null,
            null);
    }

    private static CompanyDataset CreateCompanyWithInconsistentCurrency()
    {
        var company = CreateValidCompany();
        company.Balance!.QuarterlyReports[0] = new BalanceSheet
        {
            FiscalDateEnding = new DateOnly(2023, 3, 31),
            TotalAssets = 500m,
            TotalShareholderEquity = 125m,
            ShortLongTermDebtTotal = 50m,
            CashAndShortTermInvestments = 25m,
            CommonStockSharesOutstanding = 100m,
            ReportedCurrency = "EUR", // Different currency!
        };
        return company;
    }

    private static CompanyDataset CreateCompanyWithNegativeOperatingIncome()
    {
        var company = CreateValidCompany();
        // Modify the last 4 quarterly income statements to have negative operating income
        for (var i = company.Income!.QuarterlyReports.Count - 4; i < company.Income.QuarterlyReports.Count; i++)
        {
            var q = company.Income.QuarterlyReports[i];
            q.OperatingIncome = -10m;
            q.Ebit = -10m;
            q.NetIncome = -15m;
            company.Income.QuarterlyReports[i] = q;
        }
        return company;
    }

    private static CompanyDataset CreateCompanyWithNegativeOperatingCashflow()
    {
        var company = CreateValidCompany();
        // Modify the last 4 quarterly cash flow statements to have negative operating cashflow
        for (var i = company.CashFlow!.QuarterlyReports.Count - 4; i < company.CashFlow.QuarterlyReports.Count; i++)
        {
            var q = company.CashFlow.QuarterlyReports[i];
            q.OperatingCashflow = -10m; // Negative!
            company.CashFlow.QuarterlyReports[i] = q;
        }
        return company;
    }

    private static CompanyDataset CreateCompanyWithEbitdaMismatch()
    {
        var company = CreateValidCompany();
        // Ebitda = 50, Ebit + D&A = 25 + 5 = 30 => deviation = |50-30|/50 = 40% > 5%
        company.Income!.QuarterlyReports[^1] = new IncomeStatement
        {
            FiscalDateEnding = new DateOnly(2024, 12, 31),
            TotalRevenue = 250m,
            OperatingIncome = 25m,
            Ebit = 25m,
            Ebitda = 50m, // Mismatch!
            NetIncome = 17m,
            DepreciationAndAmortization = 5m,
            InterestExpense = 2m,
            IncomeBeforeTax = 25m,
            IncomeTaxExpense = 5m,
            ReportedCurrency = "USD",
        };
        return company;
    }

    private static CompanyDataset CreateCompanyWithOnlyThreeQuarters()
    {
        var overview = new CompanyOverview
        {
            Symbol = "QUART",
            AssetType = "Common Stock",
            Name = "Quarterly Corp",
            Description = "Test",
            CIK = "000001",
            Exchange = "NASDAQ",
            Currency = "USD",
            Country = "US",
            Sector = "Industrials",
            Industry = "Test",
            Address = "123 Test St",
            OfficialSite = "https://test.com",
            FiscalYearEnd = "December",
            LatestQuarter = "2024-09-30",
            MarketCapitalization = 5_000_000_000m,
            AnalystRatingStrongBuy = "0",
            AnalystRatingBuy = "0",
            AnalystRatingHold = "0",
            AnalystRatingSell = "0",
            AnalystRatingStrongSell = "0",
            DividendDate = "2024-12-01",
            ExDividendDate = "2024-11-15",
        };

        var incomeAnnual = new List<IncomeStatement>();
        var balanceAnnual = new List<BalanceSheet>();
        var cashFlowAnnual = new List<CashFlow>();

        for (var year = 2018; year <= 2024; year++)
        {
            var endDate = new DateOnly(year, 12, 31);
            var m = year - 2017;

            incomeAnnual.Add(new IncomeStatement
            {
                FiscalDateEnding = endDate,
                TotalRevenue = 1000m * m,
                OperatingIncome = 100m * m,
                Ebit = 100m * m,
                Ebitda = 120m * m,
                NetIncome = 70m * m,
                DepreciationAndAmortization = 20m * m,
                InterestExpense = 10m,
                IncomeBeforeTax = 100m * m,
                IncomeTaxExpense = 21m * m,
                ReportedCurrency = "USD",
            });

            balanceAnnual.Add(new BalanceSheet
            {
                FiscalDateEnding = endDate,
                TotalAssets = 2000m * m,
                TotalShareholderEquity = 500m * m,
                ShortLongTermDebtTotal = 200m * m,
                CashAndShortTermInvestments = 100m * m,
                CommonStockSharesOutstanding = 100m * m,
                ReportedCurrency = "USD",
            });

            cashFlowAnnual.Add(new CashFlow
            {
                FiscalDateEnding = endDate,
                OperatingCashflow = 120m * m,
                CapitalExpenditures = 30m * m,
                DepreciationDepletionAndAmortization = 20m * m,
                ReportedCurrency = "USD",
            });
        }

        // Only 3 quarterly reports
        var incomeQuarterly = new List<IncomeStatement>
        {
            new() { FiscalDateEnding = new DateOnly(2024,9,30),
                TotalRevenue = 250m, OperatingIncome = 25m, Ebit = 25m, Ebitda = 30m,
                NetIncome = 17m, DepreciationAndAmortization = 5m, InterestExpense = 2m,
                IncomeBeforeTax = 25m, IncomeTaxExpense = 5m, ReportedCurrency = "USD" },
            new() { FiscalDateEnding = new DateOnly(2024,6,30),
                TotalRevenue = 250m, OperatingIncome = 25m, Ebit = 25m, Ebitda = 30m,
                NetIncome = 17m, DepreciationAndAmortization = 5m, InterestExpense = 2m,
                IncomeBeforeTax = 25m, IncomeTaxExpense = 5m, ReportedCurrency = "USD" },
            new() { FiscalDateEnding = new DateOnly(2024,3,31),
                TotalRevenue = 250m, OperatingIncome = 25m, Ebit = 25m, Ebitda = 30m,
                NetIncome = 17m, DepreciationAndAmortization = 5m, InterestExpense = 2m,
                IncomeBeforeTax = 25m, IncomeTaxExpense = 5m, ReportedCurrency = "USD" },
        };

        var balanceQuarterly = new List<BalanceSheet>();
        var cashFlowQuarterly = new List<CashFlow>();

        foreach (var q in incomeQuarterly)
        {
            balanceQuarterly.Add(new BalanceSheet
            {
                FiscalDateEnding = q.FiscalDateEnding,
                TotalAssets = 500m,
                TotalShareholderEquity = 125m,
                ShortLongTermDebtTotal = 50m,
                CashAndShortTermInvestments = 25m,
                CommonStockSharesOutstanding = 100m,
                ReportedCurrency = "USD",
            });
            cashFlowQuarterly.Add(new CashFlow
            {
                FiscalDateEnding = q.FiscalDateEnding,
                OperatingCashflow = 30m,
                CapitalExpenditures = 7m,
                DepreciationDepletionAndAmortization = 5m,
                ReportedCurrency = "USD",
            });
        }

        return new CompanyDataset(
            "QUART",
            overview,
            new CompanyStatements<IncomeStatement>
            {
                Symbol = "QUART",
                AnnualReports = incomeAnnual,
                QuarterlyReports = incomeQuarterly,
            },
            new CompanyStatements<BalanceSheet>
            {
                Symbol = "QUART",
                AnnualReports = balanceAnnual,
                QuarterlyReports = balanceQuarterly,
            },
            new CompanyStatements<CashFlow>
            {
                Symbol = "QUART",
                AnnualReports = cashFlowAnnual,
                QuarterlyReports = cashFlowQuarterly,
            },
            null,
            null);
    }

    private static ScoringOptions DefaultOptions => new ScoringOptions();

    // ------------------------------------------------------------------
    // Gate 1: Fetch success
    // ------------------------------------------------------------------

    [Fact]
    public void Gate1_fetch_success_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate1_fetch_error_fails()
    {
        var company = CreateValidCompany(fetchError: "API rate limited");
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("fetch_error", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 2: Asset type
    // ------------------------------------------------------------------

    [Fact]
    public void Gate2_common_stock_passes()
    {
        var company = CreateValidCompany(assetType: "Common Stock");
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate2_not_common_stock_fails()
    {
        var company = CreateValidCompany(assetType: "ETF");
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("asset_type", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 3: Sector exclusion
    // ------------------------------------------------------------------

    [Fact]
    public void Gate3_non_excluded_sector_passes()
    {
        var company = CreateValidCompany(sector: "Technology");
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate3_excluded_sector_fails()
    {
        var company = CreateValidCompany(sector: "Financials");
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("sector_exclusion", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 4: Market cap band
    // ------------------------------------------------------------------

    [Fact]
    public void Gate4_within_band_passes()
    {
        var company = CreateValidCompany(marketCap: 5_000_000_000m);
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate4_below_band_fails()
    {
        var company = CreateValidCompany(marketCap: 1_000_000_000m);
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("market_cap_out_of_band", result.FailedGates);
    }

    [Fact]
    public void Gate4_above_band_fails()
    {
        var company = CreateValidCompany(marketCap: 15_000_000_000m);
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("market_cap_out_of_band", result.FailedGates);
    }

    [Fact]
    public void Gate4_missing_fails()
    {
        var company = CreateValidCompany(marketCap: null);
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("market_cap_missing", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 5: History
    // ------------------------------------------------------------------

    [Fact]
    public void Gate5_sufficient_history_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate5_insufficient_annual_fails()
    {
        var company = CreateValidCompany();
        company.Income!.AnnualReports = company.Income.AnnualReports.Take(4).ToList();
        company.Balance!.AnnualReports = company.Balance.AnnualReports.Take(4).ToList();
        company.CashFlow!.AnnualReports = company.CashFlow.AnnualReports.Take(4).ToList();

        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("history_insufficient_annual", result.FailedGates);
    }

    [Fact]
    public void Gate5_insufficient_quarterly_fails()
    {
        var company = CreateCompanyWithOnlyThreeQuarters();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("history_insufficient_quarterly", result.FailedGates);
    }

    [Fact]
    public void Gate5_quarterly_gap_fails()
    {
        var company = CreateCompanyWithQuarterlyGap();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("history_quarterly_gap", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 6: Currency consistency
    // ------------------------------------------------------------------

    [Fact]
    public void Gate6_consistent_currency_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate6_inconsistent_currency_fails()
    {
        var company = CreateCompanyWithInconsistentCurrency();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("currency_inconsistency", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 7: Solvency
    // ------------------------------------------------------------------

    [Fact]
    public void Gate7_positive_equity_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate7_negative_equity_fails()
    {
        var company = CreateCompanyWithNegativeEquity();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("solvency_negative_equity", result.FailedGates);
    }

    [Fact]
    public void Gate7_sufficient_interest_coverage_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate7_insufficient_interest_coverage_fails()
    {
        var company = CreateCompanyWithLowInterestCoverage();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("solvency_interest_coverage", result.FailedGates);
    }

    [Fact]
    public void Gate7_zero_interest_expense_auto_passes()
    {
        var company = CreateValidCompany(zeroInterest: true);
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 8: Profitability floor
    // ------------------------------------------------------------------

    [Fact]
    public void Gate8_positive_profitability_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate8_negative_op_income_fails()
    {
        var company = CreateCompanyWithNegativeOperatingIncome();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("profitability_negative_op_income", result.FailedGates);
    }

    [Fact]
    public void Gate8_negative_op_cashflow_fails()
    {
        var company = CreateCompanyWithNegativeOperatingCashflow();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("profitability_negative_op_cashflow", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // Gate 9: Data quality (EBITDA reconciliation)
    // ------------------------------------------------------------------

    [Fact]
    public void Gate9_ebitda_reconciles_passes()
    {
        var company = CreateValidCompany();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.True(result.Passed);
        Assert.Empty(result.FailedGates);
    }

    [Fact]
    public void Gate9_ebitda_mismatch_fails()
    {
        var company = CreateCompanyWithEbitdaMismatch();
        var result = GateEvaluator.Evaluate(company, DefaultOptions);

        Assert.False(result.Passed);
        Assert.Contains("data_quality_ebitda_mismatch", result.FailedGates);
    }

    // ------------------------------------------------------------------
    // ScoringPipeline.Gate() integration
    // ------------------------------------------------------------------

    [Fact]
    public void ScoringPipeline_Gate_delegates_to_gate_evaluator()
    {
        var companies = new List<CompanyDataset>
        {
            CreateValidCompany(symbol: "GOOD"),
            CreateValidCompany(symbol: "BAD", fetchError: "error"),
        };

        var pipeline = new ScoringPipeline(DefaultOptions);
        var results = pipeline.Gate(companies);

        Assert.Equal(2, results.Count);
        Assert.True(results[0].Passed);
        Assert.False(results[1].Passed);
        Assert.Contains("fetch_error", results[1].FailedGates);
    }
}
