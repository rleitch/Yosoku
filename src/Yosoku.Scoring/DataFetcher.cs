using Yosoku.AlphaVantage;
using Yosoku.AlphaVantage.Models;

namespace Yosoku.Scoring
{
    public class DataFetcher
    {
        private const int RetryAttempts = 2;
        
        /// <summary>
        /// Fetches all statement types for a single ticker with retry logic.
        /// </summary>
        public async Task<CompanyDataBundle> FetchStatementsAsync(
            string ticker, 
            IAlphaVantageClient client, 
            int maxRetries = RetryAttempts,
            CancellationToken cancellationToken = default)
        {
            // Try fetching each statement type up to maxRetries times
            var incomeResult = await FetchWithRetryAsync(
                () => client.GetIncomeStatements(ticker, cancellationToken), 
                maxRetries);
            var balanceResult = await FetchWithRetryAsync(
                () => client.GetBalanceSheets(ticker, cancellationToken), 
                maxRetries);
            var cashFlowResult = await FetchWithRetryAsync(
                () => client.GetCashFlows(ticker, cancellationToken), 
                maxRetries);

            // Validate we got valid data (null means API failure)
            if (incomeResult == null || balanceResult == null || cashFlowResult == null)
            {
                throw new Exception($"Failed to fetch statements for {ticker}");
            }

            var statements = new CompanyDataBundle
            {
                Symbol = ticker,
                IncomeStatementStatements = (CompanyStatements<IncomeStatement>)incomeResult!,
                BalanceSheetStatements = (CompanyStatements<BalanceSheet>)balanceResult!,
                CashFlowStatements = (CompanyStatements<CashFlow>)cashFlowResult!
            };

            return statements;
        }

        /// <summary>
        /// Fetches all statements for multiple tickers.
        /// </summary>
        public async Task<IEnumerable<CompanyDataBundle>> FetchBatchAsync(
            IEnumerable<string> tickers, 
            IAlphaVantageClient client,
            CancellationToken cancellationToken = default)
        {
            var results = new List<CompanyDataBundle>();

            foreach (var ticker in tickers)
            {
                try
                {
                    // Fetch overview data first to get company metadata
                    var overview = await client.GetCompanyOverview(ticker, cancellationToken);
                    
                    var bundle = await FetchStatementsAsync(
                        ticker, 
                        client, 
                        maxRetries: 2,
                        cancellationToken: cancellationToken);
                    
                    // Add company overview metadata
                    bundle.CompanyOverview = overview;

                    results.Add(bundle);
                }
                catch (Exception ex) when (!ex.Message.Contains("Failed to fetch statements"))
                {
                    // Log error but continue with other tickers
                    System.Console.WriteLine($"Skipping {ticker}: {ex.Message}");
                }
            }

            return results;
        }

        /// <summary>
        /// Helper method with retry logic.
        /// </summary>
        private async Task<T?> FetchWithRetryAsync<T>(
            Func<Task<T>> fetchFunction, 
            int maxRetries) where T : class
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var result = await fetchFunction();
                    return result;
                }
                catch (Exception ex) when (!ex.Message.Contains("Invalid API call"))
                {
                    if (attempt < maxRetries)
                    {
                        System.Console.WriteLine($"Retry {attempt}/{maxRetries} for data fetch");
                        await Task.Delay(1000); // Simple backoff
                    }
                }
            }

            return default;
        }
    }

    /// <summary>
    /// DTO to hold all fetched statements for a single company.
    /// </summary>
    public class CompanyDataBundle
    {
        public string Symbol { get; set; } = "";
        public CompanyStatements<IncomeStatement> IncomeStatementStatements { get; set; } = null!;
        public CompanyStatements<BalanceSheet> BalanceSheetStatements { get; set; } = null!;
        public CompanyStatements<CashFlow> CashFlowStatements { get; set; } = null!;
        public CompanyOverview? CompanyOverview { get; set; }
    }
}
