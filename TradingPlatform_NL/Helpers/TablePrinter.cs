namespace TradingPlatform.Helpers;

public static class TablePrinter
{
    public static void Print(string[] headers, List<string[]> rows,
        ConsoleColor headerColor = ConsoleColor.Cyan,
        ConsoleColor rowColor    = ConsoleColor.White)
    {
        if (rows.Count == 0 && headers.Length == 0) return;

        var widths = ComputeWidths(headers, rows);

        PrintDivider(widths, '┌', '┬', '┐');
        PrintRow(headers, widths, headerColor);
        PrintDivider(widths, '├', '┼', '┤');

        for (int i = 0; i < rows.Count; i++)
        {
            var color = i % 2 == 0 ? rowColor : ConsoleColor.Gray;
            PrintRow(rows[i], widths, color);
        }

        PrintDivider(widths, '└', '┴', '┘');
        Console.WriteLine();
    }

    private static int[] ComputeWidths(string[] headers, List<string[]> rows)
    {
        int cols = headers.Length;
        var widths = new int[cols];
        for (int i = 0; i < cols; i++)
        {
            widths[i] = headers[i].Length + 2;
            foreach (var row in rows)
                if (i < row.Length && row[i].Length + 2 > widths[i])
                    widths[i] = row[i].Length + 2;
        }
        return widths;
    }

    private static void PrintRow(string[] cells, int[] widths, ConsoleColor color)
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.Write("  │");
        for (int i = 0; i < widths.Length; i++)
        {
            var cell = i < cells.Length ? cells[i] : string.Empty;
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write(" ");
            Console.ForegroundColor = color;
            Console.Write(cell.PadRight(widths[i] - 1));
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write("│");
        }
        Console.ResetColor();
        Console.WriteLine();
    }

    private static void PrintDivider(int[] widths, char left, char middle, char right)
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.Write($"  {left}");
        for (int i = 0; i < widths.Length; i++)
        {
            Console.Write(new string('─', widths[i] + 1));
            Console.Write(i < widths.Length - 1 ? middle : right);
        }
        Console.ResetColor();
        Console.WriteLine();
    }
}
