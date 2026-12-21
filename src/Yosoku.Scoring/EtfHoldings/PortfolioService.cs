using System.Collections.Concurrent;

namespace Yosoku.EtfHoldings
{
    public class PortfolioService
    {
        private readonly ConcurrentQueue<string> _tickerQueue = new();
        
        /// <summary>
        /// Loads ticker symbols from a portfolio and deduplicates by symbol.
        /// Also stores company name for logging/debugging purposes.
        /// </summary>
        public static PortfolioService LoadFromPortfolio(Portfolio portfolio)
        {
            var service = new PortfolioService();
            
            foreach (var ticker in portfolio.TickerSymbols.Distinct())
            {
                // In practice, you'd fetch company name from API or cache here
                // For now, store just the symbol with a placeholder name
                service._tickerQueue.Enqueue(ticker);
            }
            
            return service;
        }
        
        /// <summary>
        /// Returns an enumerator to iterate through deduplicated tickers.
        /// </summary>
        public IEnumerable<string> GetTickers()
        {
            foreach (var ticker in _tickerQueue.OrderBy(q => q))
            {
                yield return ticker;
            }
        }
        
        /// <summary>
        /// Returns total count of unique tickers.
        /// </summary>
        public int GetTickerCount()
        {
            return _tickerQueue.Count;
        }
        
        /// <summary>
        /// Checks if a specific ticker exists in the queue.
        /// </summary>
        public bool HasTicker(string symbol)
        {
            return _tickerQueue.Contains(symbol);
        }
    }
}
