# TradingPlatform_NL

A menu-driven C# console application simulating a multi-asset trading platform. Users register as a **Trader**, **Investor**, or **Admin**, each with a distinct role and menu, and trade virtual stocks, crypto, bonds, and commodities against a simulated market.

Built as a project for the C# Programming Fundamentals course at IT Step Academy.

**▶ Live demo: [tradingplatform-nl.onrender.com](https://tradingplatform-nl.onrender.com)** runs the real console app in your browser (via [ttyd](https://github.com/tsl0922/ttyd)). Email is live: register with a real address and you get a welcome email, your 2FA login codes and trade receipts in your inbox (sent through Brevo SMTP). To just look around, log in to the demo admin account `admin@trading.ge` / `Admin123!`. It has no real inbox, so its 2FA code is shown on screen. On the free tier, the first load can take up to a minute while the server wakes up, and demo data resets on every redeploy.

<p align="center">
  <img src="docs/screenshots/01-main-menu.png" alt="TradingPlatform main menu" width="640">
</p>

## Screenshots

<table>
  <tr>
    <td align="center"><b>Login with email 2FA</b><br><img src="docs/screenshots/02-login-2fa.png" alt="Login with 2FA one-time code"></td>
    <td align="center"><b>Trader dashboard</b><br><img src="docs/screenshots/03-trader-dashboard.png" alt="Trader dashboard menu"></td>
  </tr>
  <tr>
    <td align="center"><b>Market — all assets</b><br><img src="docs/screenshots/04-market.png" alt="Market overview grouped by asset type"></td>
    <td align="center"><b>Price history chart</b><br><img src="docs/screenshots/06-price-chart.png" alt="ASCII price history chart with sparkline"></td>
  </tr>
  <tr>
    <td align="center"><b>Trader portfolio (with short position)</b><br><img src="docs/screenshots/05-trader-portfolio.png" alt="Trader portfolio with P&amp;L and open short"></td>
    <td align="center"><b>Investor report &amp; risk analysis</b><br><img src="docs/screenshots/07-investor-report.png" alt="Investor portfolio report with allocation and risk analysis"></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><b>Admin panel — user management</b><br><img src="docs/screenshots/08-admin-users.png" alt="Admin panel user management table" width="640"></td>
  </tr>
</table>

## Features

**Authentication**
- Registration and login with BCrypt-hashed passwords (no plaintext storage)
- Mandatory 2FA — a 6-digit one-time code emailed on every login, with a 5-minute expiry and a 5-attempt lockout against brute-forcing
- Input validated with FluentValidation before it ever reaches a service

**Trading (Trader role)**
- Buy / sell across four asset types: stocks, crypto, bonds, commodities
- Short selling with 50% margin collateral, tracked as a real position with a matching cover flow
- Stop-loss and take-profit order placement
- Per-trade fee, discounted for VIP accounts

**Investing (Investor role)**
- Buy / sell without short-selling exposure
- Portfolio reports, ASCII allocation charts, JSON export
- Withdrawal limits tied to KYC level (Basic / Standard / Premium)

**Administration (Admin role)**
- Add, update, and deactivate assets
- Publish market news that moves the affected asset's price
- Promote users to VIP, ban/unban accounts
- Run a market simulation tick (random ±5% price movement across all active assets)
- View all trades and the system transaction log

**Cross-cutting**
- Risk analysis: diversification index, largest-holding concentration, high-risk flagging
- File-based logging (`Data/logs.txt`) with timestamp, level, and description on every significant event
- All state persisted as JSON (`Data/*.json`), polymorphic types (`User`, `Asset`) handled via custom `JsonConverter`s
- Branded HTML email notifications (registration, OTP, trade receipts, password reset, stop-loss alerts) via MailKit, with a plain-text fallback

## Tech stack

| Concern | Library |
|---|---|
| Password hashing | `BCrypt.Net-Next` |
| Input validation | `FluentValidation` |
| Email (SMTP) | `MailKit` / `MimeKit` |
| Configuration | `Microsoft.Extensions.Configuration` (JSON + environment variables) |
| Testing | `xunit`, `FluentAssertions`, `coverlet.collector` |

Target framework: **.NET 10**.

## Project structure

```
TradingPlatform_NL/
├── Models/
│   ├── Users/         User, Admin, Trader, Investor
│   ├── Assets/        Asset, Stock, Crypto, Bond, Commodity, HistoricalPrice, PricePoint, MarketNews
│   ├── Trading/        Portfolio, UserAsset, ShortPosition, ShortCoverResult, PendingOrder, Trade, TransactionLog
│   └── Enums/          UserRole, AssetType, TradeType, TradeStatus, OrderType, KycLevel, InvestmentStrategy, LogLevel, NewsImpact
├── Services/
│   ├── AuthService, EmailService, LoggerService, MarketService, ReportService, TradeService
│   └── Risk/            RiskService, RiskReport, TypeAllocation
├── Interfaces/          IAuthService, IMarketService, IReportService, ITradeService
├── Validators/          FluentValidation rules, one Input DTO + one Validator per validated model
├── Helpers/              MenuHelper, ConsoleHelper, TablePrinter, ChartHelper
├── Infrastructure/Converters/   AssetJsonConverter, UserJsonConverter (polymorphic JSON)
├── Data/                  DataService — generic JSON load/save
├── Config/                appsettings.json
└── Program.cs

TradingPlatform.Tests/     174 unit tests (xunit + FluentAssertions)
```

## Setup

### 1. Configure SMTP (optional)

The app works without email configured — if sending fails, OTP and reset codes print to the console as a fallback. To send real emails, set these environment variables rather than editing `appsettings.json` directly:

```powershell
setx Smtp__Username "your-address@gmail.com"
setx Smtp__Password "your-gmail-app-password"
```

Use a [Gmail App Password](https://myaccount.google.com/apppasswords), not your account password.

| Variable | Purpose | Default |
|---|---|---|
| `Smtp__Host` / `Smtp__Port` | SMTP server | `smtp.gmail.com` / `587` |
| `Smtp__Username` / `Smtp__Password` | SMTP login (if either is empty, email is skipped and codes print to the console) | – |
| `Smtp__FromAddress` | Sender address, if it differs from the login (needed for relays such as Brevo) | same as `Smtp__Username` |
| `Smtp__FromName` | Sender display name | `TradingPlatform` |

The live demo uses Brevo on `smtp-relay.brevo.com:2525`, because Render's free plan blocks outbound traffic on the standard SMTP ports.

### 2. Run

```bash
dotnet run --project TradingPlatform_NL
```

A default admin account is seeded on first run: `admin@trading.ge` / `Admin123!`.

### 3. Test

```bash
dotnet test
```

## Data

All application data lives under `Data/` (created automatically on first run):

| File | Contents |
|---|---|
| `users.json` | Registered accounts |
| `assets.json` | Market instruments |
| `portfolios.json` | Cash balances, holdings, short positions |
| `trades.json` | Executed trade history |
| `transaction_logs.json` | Admin-facing operation log |
| `market_news.json` | Published news items |
| `historical_prices.json` | Per-asset price history |
| `logs.txt` | Application event log |

This is runtime-generated state, not source — worth adding to `.gitignore` if it isn't already.
