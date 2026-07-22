using TradingPlatform.Data;
using TradingPlatform.Interfaces;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class TradeService : ITradeService
{
    private List<Portfolio>      _portfolios;
    private List<Trade>          _trades;
    private List<TransactionLog> _logs;
    private readonly EmailService _email;
    private readonly AuthService  _auth;
    private readonly decimal      _standardFee;
    private readonly decimal      _vipFee;

    public TradeService(EmailService email, AuthService auth, decimal standardFee, decimal vipFee)
    {
        _email       = email;
        _auth        = auth;
        _standardFee = standardFee;
        _vipFee      = vipFee;
        _portfolios  = DataService.Load<Portfolio>("portfolios.json");
        _trades      = DataService.Load<Trade>("trades.json");
        _logs        = DataService.Load<TransactionLog>("transaction_logs.json");
    }

    public bool BuyAsset(User user, Asset asset, decimal quantity)
    {
        var portfolio = EnsurePortfolio(user);
        var feeRate   = user.IsVip ? _vipFee : _standardFee;
        var totalCost = quantity * asset.CurrentPrice;
        var fee       = totalCost * feeRate;
        var netCost   = totalCost + fee;

        if (!portfolio.Debit(netCost))
        {
            LoggerService.Warning($"{user.Email} insufficient funds to buy {quantity} {asset.Symbol}");
            return false;
        }

        portfolio.AddOrUpdateHolding(user.Id, asset, quantity, asset.CurrentPrice);

        var trade = BuildTrade(user, asset, TradeType.Buy, quantity, asset.CurrentPrice, fee);
        _trades.Add(trade);
        AppendLog(user.Email, "BUY", $"Bought {quantity} {asset.Symbol} @ ${asset.CurrentPrice:F2} | Fee:${fee:F2}", netCost, true);
        Persist();

        if (user is Trader t) t.RecordTrade(0m);
        _auth.SaveUsers();

        LoggerService.Info($"{user.Email} bought {quantity} {asset.Symbol} @ ${asset.CurrentPrice:F2}");
        TrySendReceipt(user, trade);
        return true;
    }

    public bool SellAsset(User user, Asset asset, decimal quantity)
    {
        var portfolio = EnsurePortfolio(user);
        var holding   = portfolio.FindHolding(asset.Id);
        if (holding == null || holding.Quantity < quantity)
        {
            LoggerService.Warning($"{user.Email} insufficient holdings to sell {quantity} {asset.Symbol}");
            return false;
        }

        var feeRate    = user.IsVip ? _vipFee : _standardFee;
        var totalRev   = quantity * asset.CurrentPrice;
        var fee        = totalRev * feeRate;
        var netRevenue = totalRev - fee;
        var costBasis  = quantity * holding.AverageBuyPrice;
        var pl         = netRevenue - costBasis;

        portfolio.ReduceHolding(asset.Id, quantity);
        portfolio.Credit(netRevenue);

        var trade = BuildTrade(user, asset, TradeType.Sell, quantity, asset.CurrentPrice, fee);
        _trades.Add(trade);
        AppendLog(user.Email, "SELL", $"Sold {quantity} {asset.Symbol} @ ${asset.CurrentPrice:F2} | P&L:${pl:F2}", netRevenue, true);
        Persist();

        if (user is Trader t) t.RecordTrade(pl);
        _auth.SaveUsers();

        LoggerService.Info($"{user.Email} sold {quantity} {asset.Symbol} @ ${asset.CurrentPrice:F2}");
        TrySendReceipt(user, trade);
        return true;
    }

    public bool ShortSell(User user, Asset asset, decimal quantity)
    {
        if (user is not Trader) return false;
        if (quantity <= 0) return false;
        var portfolio = EnsurePortfolio(user);

        if (portfolio.FindShortPosition(asset.Id) != null)
        {
            LoggerService.Warning($"{user.Email} already has an open short on {asset.Symbol}; cover it before opening another");
            return false;
        }

        var margin = quantity * asset.CurrentPrice * 0.5m;
        if (!portfolio.Debit(margin))
        {
            LoggerService.Warning($"{user.Email} insufficient margin for short sell");
            return false;
        }
        portfolio.OpenShort(asset.Id, asset.Symbol, asset.Name, quantity, asset.CurrentPrice, margin);

        var fee   = quantity * asset.CurrentPrice * (user.IsVip ? _vipFee : _standardFee);
        var trade = BuildTrade(user, asset, TradeType.ShortSell, quantity, asset.CurrentPrice, fee);
        _trades.Add(trade);
        AppendLog(user.Email, "SHORT", $"Short sold {quantity} {asset.Symbol} @ ${asset.CurrentPrice:F2} | Margin:${margin:F2}", margin, true);
        Persist();
        LoggerService.Info($"{user.Email} short sold {quantity} {asset.Symbol}");
        return true;
    }

    public bool CoverShort(User user, Asset asset, decimal quantity)
    {
        if (user is not Trader trader) return false;
        if (quantity <= 0) return false;
        var portfolio = EnsurePortfolio(user);

        var result = portfolio.CloseShort(asset.Id, quantity);
        if (result == null)
        {
            LoggerService.Warning($"{user.Email} no matching short position to cover for {asset.Symbol}");
            return false;
        }

        var fee = quantity * asset.CurrentPrice * (user.IsVip ? _vipFee : _standardFee);
        var pl  = (result.EntryPrice - asset.CurrentPrice) * quantity - fee;
        portfolio.Credit(result.MarginReleased + pl);

        var trade = BuildTrade(user, asset, TradeType.CoverShort, quantity, asset.CurrentPrice, fee);
        _trades.Add(trade);
        AppendLog(user.Email, "COVER", $"Covered {quantity} {asset.Symbol} @ ${asset.CurrentPrice:F2} | P&L:${pl:F2}", result.MarginReleased + pl, true);
        Persist();

        trader.RecordTrade(pl);
        _auth.SaveUsers();

        LoggerService.Info($"{user.Email} covered short {quantity} {asset.Symbol}");
        TrySendReceipt(user, trade);
        return true;
    }

    public bool PlaceStopLoss(Trader trader, Asset asset, decimal triggerPrice, decimal quantity)
    {
        trader.AddOrder(new PendingOrder
        {
            AssetId      = asset.Id.ToString(),
            AssetSymbol  = asset.Symbol,
            Type         = OrderType.StopLoss,
            TriggerPrice = triggerPrice,
            Quantity     = quantity
        });
        _auth.SaveUsers();
        LoggerService.Info($"{trader.Email} placed stop-loss: {asset.Symbol} @ ${triggerPrice:F2}");
        return true;
    }

    public bool PlaceTakeProfit(Trader trader, Asset asset, decimal triggerPrice, decimal quantity)
    {
        trader.AddOrder(new PendingOrder
        {
            AssetId      = asset.Id.ToString(),
            AssetSymbol  = asset.Symbol,
            Type         = OrderType.TakeProfit,
            TriggerPrice = triggerPrice,
            Quantity     = quantity
        });
        _auth.SaveUsers();
        LoggerService.Info($"{trader.Email} placed take-profit: {asset.Symbol} @ ${triggerPrice:F2}");
        return true;
    }

    public bool PlaceLimitOrder(Trader trader, Asset asset, OrderType type, decimal triggerPrice, decimal quantity)
    {
        trader.AddOrder(new PendingOrder
        {
            AssetId      = asset.Id.ToString(),
            AssetSymbol  = asset.Symbol,
            Type         = type,
            TriggerPrice = triggerPrice,
            Quantity     = quantity
        });
        _auth.SaveUsers();
        return true;
    }

    public bool CancelOrder(Trader trader, Guid orderId)
    {
        var removed = trader.CancelOrder(orderId);
        if (removed) _auth.SaveUsers();
        return removed;
    }

    public Portfolio GetPortfolio(User user) => EnsurePortfolio(user);

    public List<Trade> GetUserTrades(Guid userId) =>
        [.. _trades.Where(t => t.UserId == userId).OrderByDescending(t => t.ExecutedAt)];

    public List<Trade> GetAllTrades() =>
        [.. _trades.OrderByDescending(t => t.ExecutedAt)];

    public bool Deposit(User user, decimal amount)
    {
        if (amount <= 0) return false;
        EnsurePortfolio(user).Credit(amount);
        AppendLog(user.Email, "DEPOSIT", $"Deposited ${amount:F2}", amount, true);
        Persist();
        LoggerService.Info($"{user.Email} deposited ${amount:F2}");
        return true;
    }

    public bool Withdraw(User user, decimal amount)
    {
        decimal limit = user is Investor inv ? inv.GetWithdrawalLimit() : decimal.MaxValue;
        if (amount > limit)
        {
            LoggerService.Warning($"{user.Email} withdrawal exceeds KYC limit");
            return false;
        }
        var portfolio = EnsurePortfolio(user);
        if (!portfolio.Debit(amount))
        {
            LoggerService.Warning($"{user.Email} insufficient funds to withdraw");
            return false;
        }
        AppendLog(user.Email, "WITHDRAW", $"Withdrew ${amount:F2}", amount, true);
        Persist();
        LoggerService.Info($"{user.Email} withdrew ${amount:F2}");
        return true;
    }

    private Portfolio EnsurePortfolio(User user)
    {
        var p = _portfolios.FirstOrDefault(x => x.UserId == user.Id);
        if (p != null) return p;
        p = new Portfolio { UserId = user.Id, CashBalance = user.InitialBalance };
        _portfolios.Add(p);
        DataService.Save("portfolios.json", _portfolios);
        return p;
    }

    private static Trade BuildTrade(User user, Asset asset, TradeType type, decimal qty, decimal price, decimal fee)
    {
        var total = qty * price;
        return new Trade
        {
            UserId       = user.Id,
            UserEmail    = user.Email,
            AssetId      = asset.Id,
            AssetSymbol  = asset.Symbol,
            AssetName    = asset.Name,
            AssetType    = asset.AssetType,
            TradeType    = type,
            Quantity     = qty,
            PricePerUnit = price,
            TotalAmount  = total,
            Fee          = fee,
            NetAmount    = type == TradeType.Buy ? total + fee : total - fee
        };
    }

    private void AppendLog(string email, string action, string desc, decimal amount, bool success)
    {
        _logs.Add(new TransactionLog
        {
            UserEmail   = email,
            Action      = action,
            Description = desc,
            Amount      = amount,
            Level       = success ? LogLevel.Info : LogLevel.Warning,
            Success     = success
        });
    }

    private void Persist()
    {
        DataService.Save("portfolios.json",      _portfolios);
        DataService.Save("trades.json",          _trades);
        DataService.Save("transaction_logs.json", _logs);
    }

    private void TrySendReceipt(User user, Trade trade)
    {
        try
        {
            _email.SendTradeReceipt(user.Email, user.Username, trade);
        }
        catch { }
    }
}
