using System.Text.Json;
using System.Text.Json.Serialization;
using TradingPlatform.Interfaces;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class ReportService : IReportService
{
    private readonly RiskService _risk;

    public ReportService(RiskService risk) { _risk = risk; }

    public void PrintPortfolioSummary(User user, Portfolio portfolio, List<Asset> assets)
    {
        var report = _risk.Analyze(user, portfolio, assets);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  {new string('=', 60)}");
        Console.WriteLine($"  PORTFOLIO SUMMARY — {user.Username} ({user.GetRoleDisplay()})");
        Console.WriteLine($"  {new string('=', 60)}");
        Console.ResetColor();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  Total Value:   ${report.TotalPortfolioValue:F2}");
        Console.WriteLine($"  Cash Balance:  ${report.CashBalance:F2}");
        Console.WriteLine($"  Holdings:      ${report.HoldingsValue:F2}");
        Console.ResetColor();

        if (portfolio.Holdings.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  No holdings yet.");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"\n  {"Symbol",-8} {"Name",-20} {"Qty",8} {"Avg Buy",10} {"Current",10} {"Value",12} {"P&L",10} {"P&L%",8}");
            Console.WriteLine($"  {new string('-', 90)}");
            Console.ResetColor();

            foreach (var h in portfolio.Holdings)
            {
                var asset = assets.FirstOrDefault(a => a.Id == h.AssetId);
                if (asset == null) continue;
                var pl = h.GetProfitLoss(asset.CurrentPrice);
                var plPct = h.GetProfitLossPercent(asset.CurrentPrice);
                Console.ForegroundColor = pl >= 0 ? ConsoleColor.Green : ConsoleColor.Red;
                Console.WriteLine($"  {h.AssetSymbol,-8} {h.AssetName,-20} {h.Quantity,8:F4} {h.AverageBuyPrice,10:F2} {asset.CurrentPrice,10:F2} {h.GetCurrentValue(asset.CurrentPrice),12:F2} {pl,10:F2} {plPct,7:F2}%");
                Console.ResetColor();
            }

            PrintAllocationByType(report);
        }

        if (portfolio.ShortPositions.Count > 0)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"\n  {"Symbol",-8} {"Qty",8} {"Entry",10} {"Current",10} {"Margin",10} {"Unreal. P&L",12}");
            Console.WriteLine($"  {new string('-', 62)}");
            Console.ResetColor();

            foreach (var s in portfolio.ShortPositions)
            {
                var asset = assets.FirstOrDefault(a => a.Id == s.AssetId);
                var current = asset?.CurrentPrice ?? s.EntryPrice;
                var pl = s.GetUnrealizedPnl(current);
                Console.ForegroundColor = pl >= 0 ? ConsoleColor.Green : ConsoleColor.Red;
                Console.WriteLine($"  {s.AssetSymbol,-8} {s.Quantity,8:F4} {s.EntryPrice,10:F2} {current,10:F2} {s.Margin,10:F2} {pl,12:F2}");
                Console.ResetColor();
            }
        }
    }

    public void PrintTopAssets(List<Asset> assets, int count = 5)
    {
        var top = assets.Where(a => a.IsActive).OrderByDescending(a => a.CurrentPrice).Take(count).ToList();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  TOP {count} ASSETS BY PRICE");
        Console.WriteLine($"  {"#",-4} {"Symbol",-8} {"Name",-22} {"Price",12} {"Change%",10} {"Type",-10}");
        Console.WriteLine($"  {new string('-', 72)}");
        Console.ResetColor();

        for (int i = 0; i < top.Count; i++)
        {
            var a = top[i];
            Console.ForegroundColor = a.PriceChangePercent >= 0 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"  {i + 1,-4} {a.Symbol,-8} {a.Name,-22} {a.CurrentPrice,12:F2} {a.PriceChangePercent,9:F2}% {a.AssetType,-10}");
            Console.ResetColor();
        }
    }

    public void PrintAssetsByType(List<Asset> assets)
    {
        var grouped = assets.Where(a => a.IsActive).GroupBy(a => a.AssetType).OrderBy(g => g.Key);

        foreach (var group in grouped)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"\n  [{group.Key}] — {group.Count()} assets | Avg price: ${group.Average(a => a.CurrentPrice):F2} | Max: ${group.Max(a => a.CurrentPrice):F2}");
            Console.WriteLine($"  {new string('-', 70)}");
            Console.ResetColor();
            foreach (var asset in group.OrderByDescending(a => a.CurrentPrice))
            {
                Console.ForegroundColor = asset.PriceChangePercent >= 0 ? ConsoleColor.Green : ConsoleColor.Red;
                Console.WriteLine($"  {asset.GetDisplayInfo()}");
                Console.ResetColor();
            }
        }
    }

    public void PrintUserTrades(List<Trade> trades)
    {
        if (trades.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  No trades found.");
            Console.ResetColor();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  {"#",-4} {"Date",-20} {"Type",-10} {"Symbol",-8} {"Qty",8} {"Price",10} {"Total",12} {"Fee",8}");
        Console.WriteLine($"  {new string('-', 84)}");
        Console.ResetColor();

        var recent = trades.Take(20).ToList();
        for (int i = 0; i < recent.Count; i++)
        {
            var t = recent[i];
            Console.ForegroundColor = t.TradeType == TradeType.Buy ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"  {i + 1,-4} {t.ExecutedAt:yyyy-MM-dd HH:mm,-20} {t.TradeType,-10} {t.AssetSymbol,-8} {t.Quantity,8:F4} {t.PricePerUnit,10:F2} {t.TotalAmount,12:F2} {t.Fee,8:F2}");
            Console.ResetColor();
        }
        Console.WriteLine($"\n  Total trades shown: {recent.Count} of {trades.Count}");
    }

    public void PrintRiskAnalysis(User user, Portfolio portfolio, List<Asset> assets)
    {
        var report = _risk.Analyze(user, portfolio, assets);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n  RISK ANALYSIS");
        Console.WriteLine($"  {new string('-', 50)}");
        Console.ResetColor();

        Console.WriteLine($"  Diversification Index: {report.DiversificationIndex:F2} / 1.00  ({report.AllocationByType.Count} of 4 asset types)");
        Console.ForegroundColor = report.IsHighRisk ? ConsoleColor.Red : ConsoleColor.Green;
        Console.WriteLine($"  Largest Holding:       {report.LargestHoldingSymbol} = ${report.LargestHoldingValue:F2} ({report.ConcentrationExposure:P1} of portfolio)");
        if (report.IsHighRisk)
            Console.WriteLine("  ⚠ WARNING: Over 50% concentration in one asset. Consider diversifying.");
        Console.ResetColor();
    }

    public void PrintAsciiChart(Portfolio portfolio, List<Asset> assets)
    {
        var report = _risk.Analyze(null!, portfolio, assets);
        if (report.AllocationByType.Count == 0)
        {
            Console.WriteLine("  No holdings for chart.");
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n  PORTFOLIO ALLOCATION (ASCII Chart)");
        Console.ResetColor();

        var maxValue = report.AllocationByType.Max(x => x.TotalValue);
        foreach (var alloc in report.AllocationByType)
        {
            var barLength = maxValue == 0 ? 0 : (int)(alloc.TotalValue / maxValue * 40);
            var bar = new string('█', barLength);
            var pct = report.HoldingsValue == 0 ? 0 : alloc.TotalValue / report.HoldingsValue * 100;
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"  {alloc.AssetType,-10}  ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"{bar,-42}");
            Console.ResetColor();
            Console.WriteLine($" ${alloc.TotalValue:F0} ({pct:F1}%)");
        }
    }

    public void ExportPortfolioToJson(User user, Portfolio portfolio, List<Asset> assets)
    {
        var data = new
        {
            ExportedAt = DateTime.UtcNow,
            User = user.Username,
            Email = user.Email,
            TotalValue = portfolio.GetTotalValue(assets),
            CashBalance = portfolio.CashBalance,
            Holdings = portfolio.Holdings.Select(h =>
            {
                var asset = assets.FirstOrDefault(a => a.Id == h.AssetId);
                return new
                {
                    h.AssetSymbol,
                    h.AssetName,
                    h.Quantity,
                    h.AverageBuyPrice,
                    CurrentPrice = asset?.CurrentPrice ?? 0,
                    Value = asset != null ? h.GetCurrentValue(asset.CurrentPrice) : 0,
                    ProfitLoss = asset != null ? h.GetProfitLoss(asset.CurrentPrice) : 0
                };
            })
        };

        var path = Path.Combine("Data", $"portfolio_export_{user.Username}_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"  Portfolio exported to: {path}");
        Console.ResetColor();
        LoggerService.Info($"Portfolio exported for {user.Email} to {path}");
    }

    public void ExportTradesToJson(List<Trade> trades, string filePath)
    {
        var json = JsonSerializer.Serialize(trades, new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        });
        File.WriteAllText(filePath, json);
        LoggerService.Info($"Trades exported to {filePath}");
    }

    public void PrintAllTransactionLogs(List<TransactionLog> logs)
    {
        if (logs.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  No transaction logs found.");
            Console.ResetColor();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  {"Time",-22} {"Level",-10} {"User",-25} {"Action",-12} {"Description"}");
        Console.WriteLine($"  {new string('-', 100)}");
        Console.ResetColor();

        foreach (var log in logs.TakeLast(50).OrderByDescending(l => l.Timestamp))
        {
            Console.ForegroundColor = log.Level switch
            {
                LogLevel.Error => ConsoleColor.Red,
                LogLevel.Warning => ConsoleColor.Yellow,
                _ => ConsoleColor.White
            };
            var desc = log.Description.Length > 45 ? log.Description[..42] + "..." : log.Description;
            Console.WriteLine($"  {log.Timestamp:yyyy-MM-dd HH:mm:ss,-22} {log.Level,-10} {log.UserEmail,-25} {log.Action,-12} {desc}");
            Console.ResetColor();
        }
    }

    private static void PrintAllocationByType(RiskReport report)
    {
        if (report.AllocationByType.Count == 0) return;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  ALLOCATION BY TYPE");
        Console.WriteLine($"  {"Type",-12} {"Count",6} {"Value",14} {"% of Holdings",16}");
        Console.WriteLine($"  {new string('-', 52)}");
        Console.ResetColor();
        foreach (var alloc in report.AllocationByType)
        {
            var pct = report.HoldingsValue == 0 ? 0 : alloc.TotalValue / report.HoldingsValue * 100;
            Console.WriteLine($"  {alloc.AssetType,-12} {alloc.Count,6} {alloc.TotalValue,14:F2} {pct,15:F1}%");
        }
    }
}
