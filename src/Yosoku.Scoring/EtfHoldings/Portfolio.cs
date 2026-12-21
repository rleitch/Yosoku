using Yosoku.AlphaVantage.Models;

namespace Yosoku.EtfHoldings
{
    public class Portfolio
    {
        public List<string> TickerSymbols { get; set; } = new();
        
        public static Portfolio FromEtfProfile(EtfProfile profile)
        {
            var portfolio = new Portfolio();
            
            // Parse Holdings collection
            foreach (var holding in profile.Holdings)
            {
                // Extract symbol string from holding record
                if (!string.IsNullOrEmpty(holding.Symbol))
                {
                    // Convert to uppercase for normalization (e.g., "AAPL", not "aapl")
                    // Trim whitespace around ticker symbols
                    portfolio.TickerSymbols.Add(holding.Symbol.ToUpper().Trim());
                }
            }
            
            return portfolio;
        }
    }
}
