using TradingPlatform.Models;

namespace TradingPlatform.Interfaces;

public interface IReportService
{
    void PrintPortfolioSummary(User user, Portfolio portfolio, List<Asset> assets);
    void PrintTopAssets(List<Asset> assets, int count = 5);
    void PrintAssetsByType(List<Asset> assets);
    void PrintUserTrades(List<Trade> trades);
    void PrintRiskAnalysis(User user, Portfolio portfolio, List<Asset> assets);
    void PrintAsciiChart(Portfolio portfolio, List<Asset> assets);
    void ExportPortfolioToJson(User user, Portfolio portfolio, List<Asset> assets);
    void ExportTradesToJson(List<Trade> trades, string filePath);
    void PrintAllTransactionLogs(List<TransactionLog> logs);
}
