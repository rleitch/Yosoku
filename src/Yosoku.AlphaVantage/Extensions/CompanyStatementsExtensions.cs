using Yosoku.AlphaVantage.Models;

namespace Yosoku.AlphaVantage.Extensions
{
    public static class CompanyStatementsExtensions
    {
        /// <summary>
        /// Returns the newest report (annual or quarterly) from the supplied <paramref name="statements"/>.
        /// If there are no reports, returns <c>null</c>.
        /// </summary>
        public static T? GetLatestReport<T>(this CompanyStatements<T> statements)
            where T : IStatement
        {
            if (statements is null) throw new ArgumentNullException(nameof(statements));

            // Flatten the two report lists into one enumerable.
            var allReports = statements.AnnualReports.Concat(statements.QuarterlyReports);

            // Order by descending date and grab the first (newest).
            return allReports.OrderByDescending(r => r.FiscalDateEnding).FirstOrDefault();
        }
    }
}
