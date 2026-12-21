using Yosoku.AlphaVantage.Models;
using Yosoku.EtfHoldings;

namespace Yosoku.Scoring.Tests.EtfHoldings
{
    [TestClass]
    public class PortfolioTests
    {
        [TestMethod]
        public void FromEtfProfile_WithValidHoldings_ExtractsAllSymbols()
        {
            // Arrange - mock ETF profile with known holdings
            var mockHoldings = new List<Holding>
            {
                new Holding
                {
                    Symbol = "AAPL",
                    Description = "Apple Inc.",
                    Weight = "7.5%"
                },
                new Holding
                {
                    Symbol = "MSFT", 
                    Description = "Microsoft Corp.",
                    Weight = "7.2%"
                }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "400B",
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>(), // Empty for this test
                Holdings = mockHoldings
            };

            // Act
            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            
            // Assert
            var expected = new List<string> { "AAPL", "MSFT" };
            CollectionAssert.AreEqual(expected, portfolio.TickerSymbols);
            Assert.AreEqual(2, portfolio.TickerSymbols.Count);
        }

        [TestMethod]
        public void FromEtfProfile_WithNullSymbol_SkipsInvalidEntry()
        {
            // Arrange - using empty string since Symbol is a required string field
            var mockHoldings = new List<Holding>
            {
                new Holding
                {
                    Symbol = "",
                    Description = "Some company",
                    Weight = "5.0%"
                }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "100B",
                NetExpenseRatio = "0.20%",
                PortfolioTurnover = "10%",
                DividendYield = "1.2%",
                InceptionDate = "2010-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>(),
                Holdings = mockHoldings
            };

            // Act
            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            
            // Assert
            Assert.AreEqual(0, portfolio.TickerSymbols.Count);
        }

        [TestMethod]
        public void FromEtfProfile_NormalizesToUpperCase()
        {
            // Arrange
            var mockHoldings = new List<Holding>
            {
                new Holding
                {
                    Symbol = "nvda",
                    Description = "NVIDIA Corp.",
                    Weight = "3.5%"
                }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "200B",
                NetExpenseRatio = "0.15%",
                PortfolioTurnover = "12%",
                DividendYield = "1.8%",
                InceptionDate = "2015-03-01",
                Leveraged = "No",
                Sectors = new List<Sector>(),
                Holdings = mockHoldings
            };

            // Act
            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            
            // Assert - NVDA should be uppercase
            var expected = new List<string> { "NVDA" };
            CollectionAssert.AreEqual(expected, portfolio.TickerSymbols);
        }

        [TestMethod]
        public void FromEtfProfile_WithWhitespaceSymbol_TrimsAndUpperCases()
        {
            // Arrange - test whitespace handling
            var mockHoldings = new List<Holding>
            {
                new Holding
                {
                    Symbol = "  AAPL  ",
                    Description = "Apple Inc.",
                    Weight = "7.5%"
                }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "100B",
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>(),
                Holdings = mockHoldings
            };

            // Act
            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            
            // Assert - should be trimmed and uppercased
            CollectionAssert.AreEqual(new List<string> { "AAPL" }, portfolio.TickerSymbols);
        }
    }
}
