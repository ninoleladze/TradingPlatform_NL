using Microsoft.Extensions.Configuration;
using TradingPlatform.Helpers;
using TradingPlatform.Services;

Directory.SetCurrentDirectory(AppContext.BaseDirectory);
Directory.CreateDirectory("Data");

var config = new ConfigurationBuilder()
    .SetBasePath(Path.Combine(AppContext.BaseDirectory, "Config"))
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var startingBalance = config.GetValue<decimal>("App:StartingBalance", 10000m);
var standardFee = config.GetValue<decimal>("App:StandardFeeRate", 0.001m);
var vipFee = config.GetValue<decimal>("App:VipFeeRate", 0.0005m);

var emailService = new EmailService(config);
var authService = new AuthService(emailService, startingBalance);
var marketService = new MarketService();
var tradeService = new TradeService(emailService, authService, standardFee, vipFee);
var riskService = new RiskService();
var reportService = new ReportService(riskService);

var menu = new MenuHelper(authService, tradeService, marketService, reportService, emailService);

try
{
    menu.ShowMainMenu();
}
catch (Exception ex)
{
    LoggerService.Error($"Unhandled exception — application terminated: {ex}");
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("\n  A fatal error occurred and the application must close. Details were written to the log.");
    Console.ResetColor();
}
