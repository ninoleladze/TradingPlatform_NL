using TradingPlatform.Data;
using TradingPlatform.Interfaces;
using TradingPlatform.Models;
using TradingPlatform.Services;
using TradingPlatform.Validators;

namespace TradingPlatform.Helpers;

public class MenuHelper
{
    private readonly IAuthService   _auth;
    private readonly ITradeService  _trade;
    private readonly IMarketService _market;
    private readonly IReportService _report;
    private readonly EmailService   _email;
    private User? _session;

    public MenuHelper(IAuthService auth, ITradeService trade, IMarketService market,
                      IReportService report, EmailService email)
    {
        _auth   = auth;
        _trade  = trade;
        _market = market;
        _report = report;
        _email  = email;
    }

    public void ShowMainMenu()
    {
        PrintBanner();
        bool running = true;
        while (running)
        {
            ConsoleHelper.Clear();
            PrintBanner();
            ConsoleHelper.BeginMenu("MAIN MENU");
            ConsoleHelper.MenuItem("1", "Login to your account");
            ConsoleHelper.MenuItem("2", "Create a new account");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("3", "Exit", ConsoleColor.DarkGray);
            ConsoleHelper.EndMenu();

            switch (ConsoleHelper.ReadString("Choice"))
            {
                case "1": DoLogin();    break;
                case "2": DoRegister(); break;
                case "3": running = false; break;
                default:  ConsoleHelper.Error("Invalid option. Choose 1–3."); break;
            }
        }
        ConsoleHelper.Info("Thank you for using TradingPlatform. Goodbye!");
    }

    private void DoLogin()
    {
        ConsoleHelper.Header("LOGIN");
        var email    = ConsoleHelper.ReadString("Email");
        var password = ConsoleHelper.ReadPassword("Password");

        var user = _auth.Login(email, password);
        if (user == null)  { ConsoleHelper.Error("Invalid email or password."); ConsoleHelper.PressAnyKey(); return; }
        if (user.IsBanned) { ConsoleHelper.Error("Account suspended. Contact support."); ConsoleHelper.PressAnyKey(); return; }

        var otp       = _auth.GenerateOtp(email);
        // The seeded admin is a public demo account with no real inbox, so its code is shown on screen.
        var isDemoAdmin = email.Equals(AuthService.SeedAdminEmail, StringComparison.OrdinalIgnoreCase);
        bool emailSent = false;
        if (!isDemoAdmin)
            try { emailSent = _email.SendOtp(email, user.Username, otp); } catch { }

        if (isDemoAdmin)    ConsoleHelper.Warning($"Demo admin account. Your OTP: {otp}");
        else if (emailSent) ConsoleHelper.Info($"2FA code sent to {email}.");
        else                ConsoleHelper.Warning($"Email unavailable. Your OTP (dev mode): {otp}");

        var entered = ConsoleHelper.ReadString("Enter 6-digit OTP");
        if (!_auth.ValidateOtp(email, entered))
        {
            ConsoleHelper.Error("Invalid or expired OTP.");
            LoggerService.Warning($"Failed 2FA: {email}");
            ConsoleHelper.PressAnyKey();
            return;
        }

        _session = user;
        LoggerService.Info($"Login: {email}");
        ConsoleHelper.Success(user.GetWelcomeMessage());
        ConsoleHelper.PressAnyKey();
        RouteToRoleMenu();
    }

    private void DoRegister()
    {
        ConsoleHelper.Header("CREATE ACCOUNT");
        var input = new RegistrationInput
        {
            Username        = ConsoleHelper.ReadString("Username"),
            Email           = ConsoleHelper.ReadString("Email"),
            Password        = ConsoleHelper.ReadPassword("Password"),
            ConfirmPassword = ConsoleHelper.ReadPassword("Confirm Password")
        };

        var result = new UserValidator().Validate(input);
        if (!result.IsValid)
        {
            foreach (var e in result.Errors) ConsoleHelper.Error(e.ErrorMessage);
            ConsoleHelper.PressAnyKey();
            return;
        }

        Console.WriteLine();
        ConsoleHelper.BeginMenu("SELECT YOUR ROLE");
        ConsoleHelper.MenuItem("1", "Trader   — active buying/selling, stop-loss, margin");
        ConsoleHelper.MenuItem("2", "Investor — long-term, strategy-based investing");
        ConsoleHelper.EndMenu();

        var role = ConsoleHelper.ReadString("Role (1 or 2)") == "2"
            ? UserRole.Investor : UserRole.Trader;

        if (!_auth.Register(input.Username, input.Email, input.Password, role))
        {
            ConsoleHelper.Error("Registration failed. Email may already be in use.");
            ConsoleHelper.PressAnyKey();
            return;
        }

        try { _email.SendRegistrationConfirmation(input.Email, input.Username); } catch { }
        LoggerService.Info($"Registered: {input.Email} as {role}");
        ConsoleHelper.Success("Account created! You can now log in.");
        ConsoleHelper.PressAnyKey();
    }

    private void RouteToRoleMenu()
    {
        if (_session == null) return;
        switch (_session.Role)
        {
            case UserRole.Admin:    ShowAdminMenu();    break;
            case UserRole.Trader:   ShowTraderMenu();   break;
            case UserRole.Investor: ShowInvestorMenu(); break;
        }
        _session = null;
    }

    private void ShowAdminMenu()
    {
        bool running = true;
        while (running)
        {
            ConsoleHelper.Clear();
            var portfolio = _trade.GetPortfolio(_session!);
            ConsoleHelper.StatusBar(_session!, portfolio.CashBalance);

            ConsoleHelper.BeginMenu("ADMIN PANEL");
            ConsoleHelper.MenuItem("1",  "Manage Users");
            ConsoleHelper.MenuItem("2",  "Manage Assets");
            ConsoleHelper.MenuItem("3",  "Publish Market News");
            ConsoleHelper.MenuItem("4",  "View All Trades");
            ConsoleHelper.MenuItem("5",  "Transaction Logs");
            ConsoleHelper.MenuItem("6",  "Simulate Market Update");
            ConsoleHelper.MenuItem("7",  "Browse All Assets");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("0",  "Logout", ConsoleColor.DarkGray);
            ConsoleHelper.EndMenu();

            switch (ConsoleHelper.ReadString("Choice"))
            {
                case "1": AdminManageUsers();    break;
                case "2": AdminManageAssets();   break;
                case "3": AdminPublishNews();    break;
                case "4": AdminViewTrades();     break;
                case "5": AdminViewLogs();       break;
                case "6": AdminSimulateMarket(); break;
                case "7": ShowAllAssets();       break;
                case "0": running = false;       break;
                default:  ConsoleHelper.Error("Invalid option."); break;
            }
        }
    }

    private void AdminManageUsers()
    {
        ConsoleHelper.Header("USER MANAGEMENT");
        var users = _auth.GetAllUsers();
        var rows  = users.Select((u, i) => new[]
        {
            (i + 1).ToString(), u.Username, u.Email, u.Role.ToString(),
            u.IsVip ? "VIP" : "-", u.KycLevel.ToString(), $"${u.InitialBalance:N0}", u.IsBanned ? "BANNED" : "Active"
        }).ToList();
        TablePrinter.Print(["#", "Username", "Email", "Role", "VIP", "KYC", "Balance", "Status"], rows);

        ConsoleHelper.BeginMenu("ACTIONS");
        ConsoleHelper.MenuItem("1", "Promote to VIP");
        ConsoleHelper.MenuItem("2", "Ban user");
        ConsoleHelper.MenuItem("3", "Unban user");
        ConsoleHelper.MenuItem("0", "Back", ConsoleColor.DarkGray);
        ConsoleHelper.EndMenu();

        var action = ConsoleHelper.ReadString("Action");
        if (action == "0") return;

        var target = _auth.GetUserByEmail(ConsoleHelper.ReadString("Target email"));
        if (target == null) { ConsoleHelper.Error("User not found."); ConsoleHelper.PressAnyKey(); return; }

        var ok = action switch
        {
            "1" => _auth.PromoteToVip(target.Id),
            "2" => _auth.BanUser(target.Id),
            "3" => _auth.UnbanUser(target.Id),
            _   => false
        };
        if (ok) ConsoleHelper.Success("Action applied successfully.");
        else    ConsoleHelper.Error("Action failed.");
        ConsoleHelper.PressAnyKey();
    }

    private void AdminManageAssets()
    {
        ConsoleHelper.Header("ASSET MANAGEMENT");
        ConsoleHelper.BeginMenu("ACTIONS");
        ConsoleHelper.MenuItem("1", "Add Stock");
        ConsoleHelper.MenuItem("2", "Add Crypto");
        ConsoleHelper.MenuItem("3", "Add Bond");
        ConsoleHelper.MenuItem("4", "Add Commodity");
        ConsoleHelper.MenuSeparator();
        ConsoleHelper.MenuItem("5", "Update Price");
        ConsoleHelper.MenuItem("6", "Deactivate Asset");
        ConsoleHelper.MenuItem("0", "Back", ConsoleColor.DarkGray);
        ConsoleHelper.EndMenu();

        switch (ConsoleHelper.ReadString("Action"))
        {
            case "1": AdminAddStock();     break;
            case "2": AdminAddCrypto();    break;
            case "3": AdminAddBond();      break;
            case "4": AdminAddCommodity(); break;
            case "5": AdminUpdatePrice();  break;
            case "6": AdminDeleteAsset();  break;
            case "0": break;
            default:  ConsoleHelper.Error("Invalid option."); ConsoleHelper.PressAnyKey(); break;
        }
    }

    private void AdminAddStock()
    {
        var (sym, name, price, desc) = CollectBaseAsset();
        if (!ValidateAssetInput(sym, name, price)) return;
        var exchange = ConsoleHelper.ReadString("Exchange (e.g. NASDAQ)");
        var sector   = ConsoleHelper.ReadString("Sector");
        var mcap     = ConsoleHelper.ReadDecimal("Market Cap (billions $)", 0);
        var div      = ConsoleHelper.ReadDecimal("Dividend Yield %", 0, 100);
        var eps      = ConsoleHelper.ReadDecimal("EPS", 0);

        var asset = new Stock
        {
            Symbol = sym, Name = name, CurrentPrice = price, PreviousPrice = price,
            Description = desc,
            Exchange = exchange, Sector = sector,
            MarketCap = mcap * 1_000_000_000m, DividendYield = div, EarningsPerShare = eps
        };
        Outcome(_market.AddAsset(asset), $"Stock {sym} added.", "Symbol already exists.");
    }

    private void AdminAddCrypto()
    {
        var (sym, name, price, desc) = CollectBaseAsset();
        if (!ValidateAssetInput(sym, name, price)) return;
        var chain  = ConsoleHelper.ReadString("Blockchain");
        var supply = ConsoleHelper.ReadDecimal("Circulating Supply", 0);
        var max    = ConsoleHelper.ReadDecimal("Max Supply (0=unlimited)", 0);
        var dom    = ConsoleHelper.ReadDecimal("Market Dominance %", 0, 100);
        var pos    = ConsoleHelper.Confirm("Proof of Stake?");

        var asset = new Crypto
        {
            Symbol = sym, Name = name, CurrentPrice = price, PreviousPrice = price,
            Description = desc,
            Blockchain = chain, CirculatingSupply = supply, MaxSupply = max,
            MarketDominance = dom, IsProofOfStake = pos
        };
        Outcome(_market.AddAsset(asset), $"Crypto {sym} added.", "Symbol already exists.");
    }

    private void AdminAddBond()
    {
        var (sym, name, price, desc) = CollectBaseAsset();
        if (!ValidateAssetInput(sym, name, price)) return;
        var issuer  = ConsoleHelper.ReadString("Issuer");
        var rating  = ConsoleHelper.ReadString("Credit Rating (e.g. AAA)");
        var coupon  = ConsoleHelper.ReadDecimal("Coupon Rate %", 0, 50);
        var face    = ConsoleHelper.ReadDecimal("Face Value $", 1);
        Console.Write("  ▶ Maturity Date (yyyy-MM-dd): ");
        DateTime.TryParse(Console.ReadLine()?.Trim(), out var maturity);
        if (maturity == default) maturity = DateTime.UtcNow.AddYears(5);

        var asset = new Bond
        {
            Symbol = sym, Name = name, CurrentPrice = price, PreviousPrice = price,
            Description = desc,
            Issuer = issuer, CreditRating = rating, CouponRate = coupon,
            FaceValue = face, MaturityDate = maturity
        };
        Outcome(_market.AddAsset(asset), $"Bond {sym} added.", "Symbol already exists.");
    }

    private void AdminAddCommodity()
    {
        var (sym, name, price, desc) = CollectBaseAsset();
        if (!ValidateAssetInput(sym, name, price)) return;
        var unit       = ConsoleHelper.ReadString("Unit (e.g. oz, bbl)");
        var origin     = ConsoleHelper.ReadString("Origin");
        var storage    = ConsoleHelper.ReadDecimal("Monthly Storage Cost $", 0);
        var production = ConsoleHelper.ReadDecimal("Annual Production", 0);
        var renewable  = ConsoleHelper.Confirm("Is it renewable?");

        var asset = new Commodity
        {
            Symbol = sym, Name = name, CurrentPrice = price, PreviousPrice = price,
            Description = desc,
            Unit = unit, Origin = origin, StorageCostPerMonth = storage,
            AnnualProduction = production, IsRenewable = renewable
        };
        Outcome(_market.AddAsset(asset), $"Commodity {sym} added.", "Symbol already exists.");
    }

    private void AdminUpdatePrice()
    {
        var sym = ConsoleHelper.ReadString("Asset Symbol").ToUpper();
        var a   = _market.GetAssetBySymbol(sym);
        if (a == null) { ConsoleHelper.Error("Asset not found."); ConsoleHelper.PressAnyKey(); return; }
        ConsoleHelper.Info($"Current price: ${a.CurrentPrice:F2}");
        var newPrice = ConsoleHelper.ReadDecimal("New Price $", 0.01m);
        Outcome(_market.UpdateAssetPrice(a.Id, newPrice), $"{sym} → ${newPrice:F2}", "Update failed.");
    }

    private void AdminDeleteAsset()
    {
        var sym = ConsoleHelper.ReadString("Asset Symbol to deactivate").ToUpper();
        var a   = _market.GetAssetBySymbol(sym);
        if (a == null) { ConsoleHelper.Error("Asset not found."); ConsoleHelper.PressAnyKey(); return; }
        if (!ConsoleHelper.Confirm($"Deactivate {sym}?")) return;
        Outcome(_market.DeleteAsset(a.Id), $"{sym} deactivated.", "Delete failed.");
    }

    private void AdminPublishNews()
    {
        ConsoleHelper.Header("PUBLISH MARKET NEWS");
        var input = new MarketNewsInput
        {
            Title              = ConsoleHelper.ReadString("Title"),
            Description        = ConsoleHelper.ReadString("Description"),
            ImpactPercent      = ConsoleHelper.ReadDecimal("Impact % (-100 to +100)", -100, 100),
            AffectedAssetSymbol = ConsoleHelper.ReadString("Affected Asset Symbol").ToUpper()
        };

        var result = new MarketNewsValidator().Validate(input);
        if (!result.IsValid) { foreach (var e in result.Errors) ConsoleHelper.Error(e.ErrorMessage); ConsoleHelper.PressAnyKey(); return; }

        var asset = _market.GetAssetBySymbol(input.AffectedAssetSymbol);
        if (asset == null) { ConsoleHelper.Error("Asset not found."); ConsoleHelper.PressAnyKey(); return; }

        var news = new MarketNews
        {
            Title               = input.Title,
            Description         = input.Description,
            ImpactPercent       = input.ImpactPercent,
            AffectedAssetId     = asset.Id,
            AffectedAssetSymbol = asset.Symbol,
            AuthorEmail         = _session!.Email
        };

        if (_market.PublishNews(news))
        {
            ConsoleHelper.Success($"News published — {asset.Symbol} {input.ImpactPercent:+0.0;-0.0}%");
            ConsoleHelper.Info($"New price: ${_market.GetAssetBySymbol(asset.Symbol)?.CurrentPrice:F2}");
        }
        ConsoleHelper.PressAnyKey();
    }

    private void AdminViewTrades()
    {
        ConsoleHelper.Header("ALL TRADES");
        _report.PrintUserTrades(_trade.GetAllTrades());
        ConsoleHelper.PressAnyKey();
    }

    private void AdminViewLogs()
    {
        ConsoleHelper.Header("TRANSACTION LOGS");
        _report.PrintAllTransactionLogs(DataService.Load<TransactionLog>("transaction_logs.json"));
        ConsoleHelper.PressAnyKey();
    }

    private void AdminSimulateMarket()
    {
        if (!ConsoleHelper.Confirm("Simulate market update (all prices ±5%)?")) return;
        _market.SimulateMarketUpdate();
        ConsoleHelper.Success("Market simulation complete — all prices updated.");
        ConsoleHelper.PressAnyKey();
    }

    private void ShowTraderMenu()
    {
        bool running = true;
        while (running)
        {
            ConsoleHelper.Clear();
            var portfolio = _trade.GetPortfolio(_session!);
            ConsoleHelper.StatusBar(_session!, portfolio.CashBalance);

            ConsoleHelper.BeginMenu("TRADER DASHBOARD");
            ConsoleHelper.MenuItem("1",  "Browse Market");
            ConsoleHelper.MenuItem("2",  "Buy Asset");
            ConsoleHelper.MenuItem("3",  "Sell Asset");
            ConsoleHelper.MenuItem("4",  "Short Sell");
            ConsoleHelper.MenuItem("15", "Cover Short");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("5",  "Place Stop-Loss");
            ConsoleHelper.MenuItem("6",  "Place Take-Profit");
            ConsoleHelper.MenuItem("7",  "View Pending Orders");
            ConsoleHelper.MenuItem("8",  "Cancel Order");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("9",  "My Portfolio");
            ConsoleHelper.MenuItem("10", "Trade History");
            ConsoleHelper.MenuItem("11", "Risk Analysis");
            ConsoleHelper.MenuItem("12", "Price History Chart");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("13", "Deposit Funds");
            ConsoleHelper.MenuItem("14", "Withdraw Funds");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("0",  "Logout", ConsoleColor.DarkGray);
            ConsoleHelper.EndMenu();

            switch (ConsoleHelper.ReadString("Choice"))
            {
                case "1":  ShowAllAssets();     break;
                case "2":  DoBuy();             break;
                case "3":  DoSell();            break;
                case "4":  DoShortSell();       break;
                case "15": DoCoverShort();      break;
                case "5":  DoStopLoss();        break;
                case "6":  DoTakeProfit();      break;
                case "7":  ViewPendingOrders(); break;
                case "8":  DoCancelOrder();     break;
                case "9":  ShowPortfolio();     break;
                case "10": ShowMyTrades();      break;
                case "11": ShowRiskAnalysis();  break;
                case "12": ShowPriceHistory();  break;
                case "13": DoDeposit();         break;
                case "14": DoWithdraw();        break;
                case "0":  running = false;     break;
                default:   ConsoleHelper.Error("Invalid option."); break;
            }
        }
    }

    private void ShowInvestorMenu()
    {
        bool running = true;
        while (running)
        {
            ConsoleHelper.Clear();
            var portfolio = _trade.GetPortfolio(_session!);
            var assets    = _market.GetAllAssets();
            ConsoleHelper.StatusBar(_session!, portfolio.CashBalance);

            ConsoleHelper.BeginMenu($"INVESTOR DASHBOARD  |  Portfolio: ${portfolio.GetTotalValue(assets):N2}");
            ConsoleHelper.MenuItem("1",  "Browse Market");
            ConsoleHelper.MenuItem("2",  "Buy Asset");
            ConsoleHelper.MenuItem("3",  "Sell Asset");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("4",  "My Portfolio");
            ConsoleHelper.MenuItem("5",  "Portfolio Report");
            ConsoleHelper.MenuItem("6",  "Risk Analysis");
            ConsoleHelper.MenuItem("7",  "Portfolio Chart (ASCII)");
            ConsoleHelper.MenuItem("8",  "Export Portfolio to JSON");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("9",  "Trade History");
            ConsoleHelper.MenuItem("10", "Top Assets by Price");
            ConsoleHelper.MenuItem("11", "Assets by Type");
            ConsoleHelper.MenuItem("12", "Price History Chart");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("13", "Deposit Funds");
            ConsoleHelper.MenuItem("14", "Withdraw Funds");
            ConsoleHelper.MenuSeparator();
            ConsoleHelper.MenuItem("0",  "Logout", ConsoleColor.DarkGray);
            ConsoleHelper.EndMenu();

            switch (ConsoleHelper.ReadString("Choice"))
            {
                case "1":  ShowAllAssets();       break;
                case "2":  DoBuy();               break;
                case "3":  DoSell();              break;
                case "4":  ShowPortfolio();       break;
                case "5":  ShowPortfolioReport(); break;
                case "6":  ShowRiskAnalysis();    break;
                case "7":  ShowAsciiChart();      break;
                case "8":  ExportPortfolio();     break;
                case "9":  ShowMyTrades();        break;
                case "10": ShowTopAssets();       break;
                case "11": ShowAssetsByType();    break;
                case "12": ShowPriceHistory();    break;
                case "13": DoDeposit();           break;
                case "14": DoWithdraw();          break;
                case "0":  running = false;       break;
                default:   ConsoleHelper.Error("Invalid option."); break;
            }
        }
    }

    private void DoBuy()
    {
        ConsoleHelper.Header("BUY ASSET");
        var (asset, qty) = PromptAssetAndQty();
        if (asset == null) return;

        var feeRate = _session!.IsVip ? 0.0005m : 0.001m;
        var total   = qty * asset.CurrentPrice * (1 + feeRate);
        var cash    = _trade.GetPortfolio(_session!).CashBalance;
        ConsoleHelper.Info($"Estimated total (incl. fee): ${total:F2}  |  Cash: ${cash:F2}");
        if (!ConsoleHelper.Confirm($"Buy {qty} {asset.Symbol} @ ${asset.CurrentPrice:F2}?")) return;

        if (_trade.BuyAsset(_session!, asset, qty)) ConsoleHelper.Success($"Bought {qty} {asset.Symbol}!");
        else                                         ConsoleHelper.Error("Purchase failed — insufficient funds.");
        ConsoleHelper.PressAnyKey();
    }

    private void DoSell()
    {
        ConsoleHelper.Header("SELL ASSET");
        if (_trade.GetPortfolio(_session!).Holdings.Count == 0)
        { ConsoleHelper.Warning("No holdings to sell."); ConsoleHelper.PressAnyKey(); return; }

        var (asset, qty) = PromptAssetAndQty();
        if (asset == null) return;
        if (!ConsoleHelper.Confirm($"Sell {qty} {asset.Symbol} @ ${asset.CurrentPrice:F2}?")) return;

        if (_trade.SellAsset(_session!, asset, qty)) ConsoleHelper.Success($"Sold {qty} {asset.Symbol}!");
        else                                          ConsoleHelper.Error("Sale failed — check your holdings.");
        ConsoleHelper.PressAnyKey();
    }

    private void DoShortSell()
    {
        if (_session is not Trader) { ConsoleHelper.Error("Short selling is for Traders only."); ConsoleHelper.PressAnyKey(); return; }
        ConsoleHelper.Header("SHORT SELL");
        var (asset, qty) = PromptAssetAndQty();
        if (asset == null) return;
        ConsoleHelper.Warning("50% margin required as collateral.");
        if (!ConsoleHelper.Confirm($"Short sell {qty} {asset.Symbol}?")) return;

        if (_trade.ShortSell(_session!, asset, qty)) ConsoleHelper.Success("Short sell executed.");
        else                                          ConsoleHelper.Error("Insufficient margin, or a short on this asset is already open.");
        ConsoleHelper.PressAnyKey();
    }

    private void DoCoverShort()
    {
        if (_session is not Trader) { ConsoleHelper.Error("Covering shorts is for Traders only."); ConsoleHelper.PressAnyKey(); return; }
        ConsoleHelper.Header("COVER SHORT");
        var portfolio = _trade.GetPortfolio(_session!);
        if (portfolio.ShortPositions.Count == 0)
        { ConsoleHelper.Warning("No open short positions."); ConsoleHelper.PressAnyKey(); return; }

        foreach (var s in portfolio.ShortPositions)
            ConsoleHelper.Info($"{s.AssetSymbol}: {s.Quantity} short @ entry ${s.EntryPrice:F2} (margin ${s.Margin:F2})");

        var asset = PickAsset();
        if (asset == null) return;
        var position = portfolio.FindShortPosition(asset.Id);
        if (position == null) { ConsoleHelper.Error($"No open short on {asset.Symbol}."); ConsoleHelper.PressAnyKey(); return; }

        var qty = ConsoleHelper.ReadDecimal($"Quantity to cover (max {position.Quantity})", 0.0001m);
        if (!ConsoleHelper.Confirm($"Cover {qty} {asset.Symbol} @ ${asset.CurrentPrice:F2}?")) return;

        if (_trade.CoverShort(_session!, asset, qty)) ConsoleHelper.Success("Short covered.");
        else                                           ConsoleHelper.Error("Cover failed — check quantity against the open position.");
        ConsoleHelper.PressAnyKey();
    }

    private void DoStopLoss()
    {
        if (_session is not Trader trader) { ConsoleHelper.Error("Stop-loss is for Traders only."); ConsoleHelper.PressAnyKey(); return; }
        ConsoleHelper.Header("PLACE STOP-LOSS");
        var asset = PickAsset(); if (asset == null) return;
        ConsoleHelper.Info($"Current price: ${asset.CurrentPrice:F2}");
        var trigger = ConsoleHelper.ReadDecimal("Trigger Price $", 0.01m);
        var qty     = ConsoleHelper.ReadDecimal("Quantity", 0.0001m);
        if (_trade.PlaceStopLoss(trader, asset, trigger, qty))
            ConsoleHelper.Success($"Stop-loss set: sell {qty} {asset.Symbol} if ≤ ${trigger:F2}");
        ConsoleHelper.PressAnyKey();
    }

    private void DoTakeProfit()
    {
        if (_session is not Trader trader) { ConsoleHelper.Error("Take-profit is for Traders only."); ConsoleHelper.PressAnyKey(); return; }
        ConsoleHelper.Header("PLACE TAKE-PROFIT");
        var asset = PickAsset(); if (asset == null) return;
        ConsoleHelper.Info($"Current price: ${asset.CurrentPrice:F2}");
        var trigger = ConsoleHelper.ReadDecimal("Trigger Price $", 0.01m);
        var qty     = ConsoleHelper.ReadDecimal("Quantity", 0.0001m);
        if (_trade.PlaceTakeProfit(trader, asset, trigger, qty))
            ConsoleHelper.Success($"Take-profit set: sell {qty} {asset.Symbol} if ≥ ${trigger:F2}");
        ConsoleHelper.PressAnyKey();
    }

    private void ViewPendingOrders()
    {
        if (_session is not Trader trader) return;
        ConsoleHelper.Header("PENDING ORDERS");
        if (trader.PendingOrders.Count == 0) { ConsoleHelper.Warning("No pending orders."); ConsoleHelper.PressAnyKey(); return; }
        var rows = trader.PendingOrders.Select((o, i) => new[]
        {
            (i + 1).ToString(), o.Id.ToString()[..8], o.AssetSymbol,
            o.Type.ToString(), $"${o.TriggerPrice:F2}", $"{o.Quantity}", o.CreatedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
        TablePrinter.Print(["#", "ID", "Symbol", "Type", "Trigger", "Qty", "Created"], rows);
        ConsoleHelper.PressAnyKey();
    }

    private void DoCancelOrder()
    {
        if (_session is not Trader trader) return;
        if (trader.PendingOrders.Count == 0) { ConsoleHelper.Warning("No pending orders."); ConsoleHelper.PressAnyKey(); return; }
        ViewPendingOrders();
        var prefix = ConsoleHelper.ReadString("Order ID prefix (first 8 chars)");
        var order  = trader.PendingOrders.FirstOrDefault(o => o.Id.ToString().StartsWith(prefix));
        if (order == null) { ConsoleHelper.Error("Order not found."); ConsoleHelper.PressAnyKey(); return; }
        if (_trade.CancelOrder(trader, order.Id)) ConsoleHelper.Success("Order cancelled.");
        ConsoleHelper.PressAnyKey();
    }

    private void ShowPortfolio()
    {
        var p = _trade.GetPortfolio(_session!);
        _report.PrintPortfolioSummary(_session!, p, _market.GetAllAssets());
        ConsoleHelper.PressAnyKey();
    }

    private void ShowPortfolioReport()
    {
        var p = _trade.GetPortfolio(_session!);
        var a = _market.GetAllAssets();
        _report.PrintPortfolioSummary(_session!, p, a);
        _report.PrintRiskAnalysis(_session!, p, a);
        _report.PrintAsciiChart(p, a);
        ConsoleHelper.PressAnyKey();
    }

    private void ShowMyTrades()
    {
        ConsoleHelper.Header("TRADE HISTORY");
        _report.PrintUserTrades(_trade.GetUserTrades(_session!.Id));
        ConsoleHelper.PressAnyKey();
    }

    private void DoDeposit()
    {
        ConsoleHelper.Header("DEPOSIT");
        var amount = ConsoleHelper.ReadDecimal("Amount $", 0.01m);
        if (_trade.Deposit(_session!, amount)) ConsoleHelper.Success($"${amount:F2} deposited.");
        else                                    ConsoleHelper.Error("Deposit failed.");
        ConsoleHelper.PressAnyKey();
    }

    private void DoWithdraw()
    {
        ConsoleHelper.Header("WITHDRAW");
        ConsoleHelper.Info($"Available cash: ${_trade.GetPortfolio(_session!).CashBalance:F2}");
        var amount = ConsoleHelper.ReadDecimal("Amount $", 0.01m);
        if (_trade.Withdraw(_session!, amount)) ConsoleHelper.Success($"${amount:F2} withdrawn.");
        else                                     ConsoleHelper.Error("Failed — check balance or KYC limit.");
        ConsoleHelper.PressAnyKey();
    }

    private void ShowRiskAnalysis()
    {
        _report.PrintRiskAnalysis(_session!, _trade.GetPortfolio(_session!), _market.GetAllAssets());
        ConsoleHelper.PressAnyKey();
    }

    private void ShowAsciiChart()
    {
        _report.PrintAsciiChart(_trade.GetPortfolio(_session!), _market.GetAllAssets());
        ConsoleHelper.PressAnyKey();
    }

    private void ExportPortfolio()
    {
        _report.ExportPortfolioToJson(_session!, _trade.GetPortfolio(_session!), _market.GetAllAssets());
        ConsoleHelper.PressAnyKey();
    }

    private void ShowTopAssets()
    {
        ConsoleHelper.Header("TOP ASSETS BY PRICE");
        _report.PrintTopAssets(_market.GetAllAssets(), 10);
        ConsoleHelper.PressAnyKey();
    }

    private void ShowAssetsByType()
    {
        ConsoleHelper.Header("ASSETS BY TYPE");
        _report.PrintAssetsByType(_market.GetAllAssets());
        ConsoleHelper.PressAnyKey();
    }

    private void ShowAllAssets()
    {
        ConsoleHelper.Header("MARKET — ALL ASSETS");
        _report.PrintAssetsByType(_market.GetAllAssets());

        ConsoleHelper.Info("Enter a symbol for details, or press Enter to go back.");
        var sym = ConsoleHelper.ReadString("Symbol", allowEmpty: true);
        if (!string.IsNullOrEmpty(sym))
        {
            var a = _market.GetAssetBySymbol(sym.ToUpper());
            if (a != null) { Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine(a.GetDetailedInfo()); Console.ResetColor(); }
            else ConsoleHelper.Error("Asset not found.");
        }
        ConsoleHelper.PressAnyKey();
    }

    private void ShowPriceHistory()
    {
        ConsoleHelper.Header("PRICE HISTORY CHART");
        var sym     = ConsoleHelper.ReadString("Asset Symbol").ToUpper();
        var history = _market.GetHistoricalPrices()
            .FirstOrDefault(h => h.AssetSymbol.Equals(sym, StringComparison.OrdinalIgnoreCase));

        if (history == null || history.PriceHistory.Count < 2)
        { ConsoleHelper.Warning("No history yet — run a market simulation first."); ConsoleHelper.PressAnyKey(); return; }

        ChartHelper.PrintPriceHistory(history);
        Console.Write("  Sparkline: ");
        ChartHelper.PrintSparkline(history.PriceHistory.Select(p => p.Price).ToList());
        ConsoleHelper.PressAnyKey();
    }

    private (Asset? asset, decimal qty) PromptAssetAndQty()
    {
        var asset = PickAsset();
        if (asset == null) return (null, 0);
        ConsoleHelper.Info(asset.GetDisplayInfo());

        var qty    = ConsoleHelper.ReadDecimal("Quantity", 0.0001m);
        var result = new TradeValidator().Validate(new TradeInput { AssetSymbol = asset.Symbol, AssetExists = true, Quantity = qty });
        if (!result.IsValid)
        {
            foreach (var e in result.Errors) ConsoleHelper.Error(e.ErrorMessage);
            ConsoleHelper.PressAnyKey();
            return (null, 0);
        }
        return (asset, qty);
    }

    private Asset? PickAsset()
    {
        var sym   = ConsoleHelper.ReadString("Asset Symbol").ToUpper();
        var asset = _market.GetAssetBySymbol(sym);
        if (asset == null) { ConsoleHelper.Error($"Asset '{sym}' not found."); ConsoleHelper.PressAnyKey(); }
        return asset;
    }

    private static (string sym, string name, decimal price, string desc) CollectBaseAsset() => (
        ConsoleHelper.ReadString("Symbol (UPPERCASE)").ToUpper(),
        ConsoleHelper.ReadString("Full Name"),
        ConsoleHelper.ReadDecimal("Initial Price $", 0.0001m),
        ConsoleHelper.ReadString("Description", allowEmpty: true)
    );

    private static bool ValidateAssetInput(string sym, string name, decimal price)
    {
        var result = new AssetValidator().Validate(new AssetInput { Symbol = sym, Name = name, Price = price });
        if (!result.IsValid)
        {
            foreach (var e in result.Errors) ConsoleHelper.Error(e.ErrorMessage);
            ConsoleHelper.PressAnyKey();
        }
        return result.IsValid;
    }

    private static void Outcome(bool ok, string successMsg, string failMsg)
    {
        if (ok) ConsoleHelper.Success(successMsg);
        else    ConsoleHelper.Error(failMsg);
        ConsoleHelper.PressAnyKey();
    }

    private static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine();
        Console.WriteLine("  ╔══════════════════════════════════════════════════════════╗");
        Console.WriteLine("  ║                                                          ║");
        Console.WriteLine("  ║    ████████╗██████╗  █████╗ ██████╗ ██╗███╗  ██╗ ██████╗ ║");
        Console.WriteLine("  ║       ██╔══╝██╔══██╗██╔══██╗██╔══██╗██║████╗ ██║██╔════╝ ║");
        Console.WriteLine("  ║       ██║   ██████╔╝███████║██║  ██║██║██╔██╗██║██║  ███╗║");
        Console.WriteLine("  ║       ██║   ██╔══██╗██╔══██║██║  ██║██║██║╚████║██║   ██║║");
        Console.WriteLine("  ║       ██║   ██║  ██║██║  ██║██████╔╝██║██║ ╚███║╚██████╔╝║");
        Console.WriteLine("  ║       ╚═╝   ╚═╝  ╚═╝╚═╝  ╚═╝╚═════╝ ╚═╝╚═╝  ╚══╝ ╚═════╝ ║");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  ║              PLATFORM  —  Simulate. Invest. Grow.        ║");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  ╚══════════════════════════════════════════════════════════╝");
        Console.ResetColor();
    }
}
