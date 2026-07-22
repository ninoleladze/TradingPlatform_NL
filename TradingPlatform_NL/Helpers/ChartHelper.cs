using TradingPlatform.Models;

namespace TradingPlatform.Helpers;

public static class ChartHelper
{
    public static void PrintPriceHistory(HistoricalPrice history, int maxBars = 30)
    {
        var points = history.PriceHistory.TakeLast(maxBars).ToList();
        if (points.Count < 2)
        {
            ConsoleHelper.Warning("Not enough price history to display chart.");
            return;
        }

        var maxPrice = points.Max(p => p.Price);
        var minPrice = points.Min(p => p.Price);
        var range = maxPrice - minPrice;
        int chartHeight = 10;

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  Price History — {history.AssetSymbol} (last {points.Count} updates)");
        Console.WriteLine($"  Max: ${maxPrice:F2}  |  Min: ${minPrice:F2}  |  Range: ${range:F2}");
        Console.ResetColor();

        for (int row = chartHeight; row >= 0; row--)
        {
            var threshold = minPrice + (range * row / chartHeight);
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write($"  ${threshold,8:F2} |");
            Console.ResetColor();

            foreach (var point in points)
            {
                var normalized = range == 0 ? chartHeight / 2 : (int)((point.Price - minPrice) / range * chartHeight);
                Console.ForegroundColor = normalized >= row ? ConsoleColor.Green : ConsoleColor.DarkGray;
                Console.Write(normalized >= row ? "█" : " ");
                Console.ResetColor();
            }
            Console.WriteLine();
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"          +{new string('-', points.Count)}");
        Console.ResetColor();
    }

    public static void PrintSparkline(List<decimal> prices, int width = 40)
    {
        if (prices.Count < 2) return;
        var max = prices.Max();
        var min = prices.Min();
        var range = max - min;
        var chars = new[] { '▁', '▂', '▃', '▄', '▅', '▆', '▇', '█' };

        Console.Write("  ");
        var step = Math.Max(1, prices.Count / width);
        foreach (var price in prices.TakeLast(width * step).Where((_, i) => i % step == 0))
        {
            var idx = range == 0 ? 4 : (int)((price - min) / range * (chars.Length - 1));
            var last = prices.Last();
            Console.ForegroundColor = price >= last ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write(chars[Math.Clamp(idx, 0, chars.Length - 1)]);
        }
        Console.ResetColor();
        Console.WriteLine();
    }
}
