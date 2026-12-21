using Yosoku.AlphaVantage.Models;
using Yosoku.EtfHoldings;

namespace Yosoku.Scoring.Tests.EtfHoldings
{
    [TestClass]
    public class PortfolioServiceTests
    {
        [TestMethod]
        public void LoadFromPortfolio_WithMultipleHoldings_AddsAllTickers()
        {
            // Arrange
            var mockHoldings = new List<Holding>
            {
                new Holding { Symbol = "AAPL", Description = "Apple", Weight = "7.5%" },
                new Holding { Symbol = "MSFT", Description = "Microsoft", Weight = "7.2%" },
                new Holding { Symbol = "GOOGL", Description = "Alphabet", Weight = "3.0%" }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "400B",
                Holdings = mockHoldings,
                // Set other required fields to non-nullable values
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>()
            };

            var portfolio = Portfolio.FromEtfProfile(mockProfile);

            // Act
            var service = PortfolioService.LoadFromPortfolio(portfolio);
            
            // Assert
            Assert.AreEqual(3, service.GetTickerCount());
        }

        [TestMethod]
        public void LoadFromPortfolio_DuplicatesRemoved()
        {
            // Arrange - create portfolio with duplicate symbols (edge case)
            var mockHoldings = new List<Holding>
            {
                new Holding { Symbol = "AAPL", Description = "Apple 1", Weight = "7.0%" },
                new Holding { Symbol = "AAPL", Description = "Apple 2", Weight = "5.0%" } // Duplicate
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "100B",
                Holdings = mockHoldings,
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>()
            };

            var portfolio = Portfolio.FromEtfProfile(mockProfile);

            // Act
            var service = PortfolioService.LoadFromPortfolio(portfolio);
            
            // Assert - duplicates removed
            Assert.AreEqual(1, service.GetTickerCount());
        }

        [TestMethod]
        public void LoadFromPortfolio_EmptyHoldings_ReturnsEmptyQueue()
        {
            // Arrange
            var mockProfile = new EtfProfile
            {
                NetAssets = "100B",
                Holdings = new List<Holding>(),
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>()
            };

            var portfolio = Portfolio.FromEtfProfile(mockProfile);

            // Act
            var service = PortfolioService.LoadFromPortfolio(portfolio);
            
            // Assert
            var empty = new List<string>();
            CollectionAssert.AreEqual(empty, service.GetTickers().ToList());
        }

        [TestMethod]
        public void HasTicker_ReturnsCorrectPresence()
        {
            // Arrange
            var mockHoldings = new List<Holding>
            {
                new Holding { Symbol = "AAPL", Description = "Apple", Weight = "7.0%" }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "100B",
                Holdings = mockHoldings,
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>()
            };

            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            var service = PortfolioService.LoadFromPortfolio(portfolio);
            
            // Assert
            Assert.IsTrue(service.HasTicker("AAPL"));
            Assert.IsFalse(service.HasTicker("GOOG"));
        }

        [TestMethod]
        public void GetTickers_ReturnsSortedEnumeration()
        {
            // Arrange
            var mockHoldings = new List<Holding>
            {
                new Holding { Symbol = "MSFT", Description = "Microsoft", Weight = "7.0%" },
                new Holding { Symbol = "AAPL", Description = "Apple", Weight = "6.0%" },
                new Holding { Symbol = "GOOGL", Description = "Alphabet", Weight = "3.0%" }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "400B",
                Holdings = mockHoldings,
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>()
            };

            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            var service = PortfolioService.LoadFromPortfolio(portfolio);
            
            // Act
            var tickers = service.GetTickers().ToList();
            
            // Assert - should be sorted alphabetically
            CollectionAssert.AreEqual(
                new List<string> { "AAPL", "GOOGL", "MSFT" },
                tickers
            );
        }

        [TestMethod]
        public void GetTickerCount_WithMultipleTickers_ReturnsCorrectCount()
        {
            // Arrange
            var mockHoldings = new List<Holding>
            {
                new Holding { Symbol = "AAPL", Description = "Apple", Weight = "7.5%" },
                new Holding { Symbol = "MSFT", Description = "Microsoft", Weight = "7.2%" }
            };
            
            var mockProfile = new EtfProfile
            {
                NetAssets = "400B",
                Holdings = mockHoldings,
                NetExpenseRatio = "0.10%",
                PortfolioTurnover = "15%",
                DividendYield = "1.5%",
                InceptionDate = "2000-01-01",
                Leveraged = "No",
                Sectors = new List<Sector>()
            };

            var portfolio = Portfolio.FromEtfProfile(mockProfile);
            var service = PortfolioService.LoadFromPortfolio(portfolio);
            
            // Assert
            Assert.AreEqual(2, service.GetTickerCount());
        }
    }
}
