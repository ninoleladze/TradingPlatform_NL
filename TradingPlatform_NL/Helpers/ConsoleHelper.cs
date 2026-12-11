using TradingPlatform.Models;

namespace TradingPlatform.Helpers;

public static class ConsoleHelper
{
    private const int BoxWidth = 62;

    public static void Success(string msg) { Write(ConsoleColor.Green,   $"  [OK]  {msg}"); }
    public static void Error(string msg)   { Write(ConsoleColor.Red,     $"  [ERR] {msg}"); }
    public static void Warning(string msg) { Write(ConsoleColor.Yellow,  $"  [!]   {msg}"); }
    public static void Info(string msg)    { Write(ConsoleColor.Cyan,    $"  [i]   {msg}"); }

    public static void Header(string title)
    {
        var inner = BoxWidth - 6;
        var pad   = title.Length < inner ? title.PadRight(inner) : title[..inner];
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n  ╔{Repeat('═', BoxWidth - 2)}╗");
        Console.WriteLine($"  ║  {pad}  ║");
        Console.WriteLine($"  ╚{Repeat('═', BoxWidth - 2)}╝");
        Console.ResetColor();
    }

    public static void StatusBar(User user, decimal cashBalance)
    {
        var role  = user.GetRoleDisplay();
        var vip   = user.IsVip ? " ★ VIP" : string.Empty;
        var time  = DateTime.Now.ToString("HH:mm");
        var left  = $"  {role}{vip}  |  {user.Email}";
        var right = $"${cashBalance:N2}  |  {time}";
        var gap   = Math.Max(1, BoxWidth - left.Length - right.Length + 2);
        var line  = left + new string(' ', gap) + right;

        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"\n  {Repeat('─', BoxWidth - 2)}");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(line);
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"  {Repeat('─', BoxWidth - 2)}");
        Console.ResetColor();
    }

    public static void BeginMenu(string title)
    {
        var maxTitle = BoxWidth - 10;
        var text     = title.Length <= maxTitle ? title : title[..maxTitle];
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"\n  ┌──  {text}  {Repeat('─', BoxWidth - 8 - text.Length)}┐");
        Console.ResetColor();
    }

    public static void MenuItem(string key, string label, ConsoleColor color = ConsoleColor.White)
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.Write("  │  ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"[{key}]");
        Console.ForegroundColor = color;
        var text = $"  {label}";
        var width  = BoxWidth - 8 - key.Length;
        var padded = text.Length < width ? text.PadRight(width) : text;
        Console.Write(padded);
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("  │");
        Console.ResetColor();
    }

    public static void MenuSeparator()
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"  ├{Repeat('─', BoxWidth - 2)}┤");
        Console.ResetColor();
    }

    public static void EndMenu()
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"  └{Repeat('─', BoxWidth - 2)}┘");
        Console.ResetColor();
    }

    public static string ReadString(string prompt, bool allowEmpty = false)
    {
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write($"  ▶ ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"{prompt}: ");
            Console.ResetColor();
            var input = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!allowEmpty && string.IsNullOrEmpty(input)) { Error("Input cannot be empty."); continue; }
            return input;
        }
    }

    public static string ReadPassword(string prompt = "Password")
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.Write($"  ▶ ");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($"{prompt}: ");
        Console.ResetColor();
        var pwd = string.Empty;
        ConsoleKey key;
        do
        {
            var info = Console.ReadKey(true);
            key = info.Key;
            if (key == ConsoleKey.Backspace && pwd.Length > 0) { pwd = pwd[..^1]; Console.Write("\b \b"); }
            else if (key != ConsoleKey.Enter && !char.IsControl(info.KeyChar)) { pwd += info.KeyChar; Console.Write("*"); }
        } while (key != ConsoleKey.Enter);
        Console.WriteLine();
        return pwd;
    }

    public static decimal ReadDecimal(string prompt, decimal min = 0, decimal max = decimal.MaxValue)
    {
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write($"  ▶ ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"{prompt}: ");
            Console.ResetColor();
            if (decimal.TryParse(Console.ReadLine()?.Trim(), out var v) && v >= min && v <= max) return v;
            Error($"Enter a number between {min} and {max}.");
        }
    }

    public static int ReadInt(string prompt, int min = 0, int max = int.MaxValue)
    {
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write($"  ▶ ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"{prompt}: ");
            Console.ResetColor();
            if (int.TryParse(Console.ReadLine()?.Trim(), out var v) && v >= min && v <= max) return v;
            Error($"Enter an integer between {min} and {max}.");
        }
    }

    public static bool Confirm(string prompt)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"  ▶ {prompt} (y/n): ");
        Console.ResetColor();
        var k = Console.ReadKey(true).Key;
        Console.WriteLine(k == ConsoleKey.Y ? "Yes" : "No");
        return k == ConsoleKey.Y;
    }

    public static void PressAnyKey()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  Press any key to continue...");
        Console.ResetColor();
        Console.ReadKey(true);
    }

    public static void Clear() => Console.Clear();

    private static void Write(ConsoleColor c, string msg)
    {
        Console.ForegroundColor = c;
        Console.WriteLine(msg);
        Console.ResetColor();
    }

    private static string Repeat(char c, int n) => new(c, n);
}
