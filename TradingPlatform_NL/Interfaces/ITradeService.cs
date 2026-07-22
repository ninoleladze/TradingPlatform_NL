using TradingPlatform.Models;

namespace TradingPlatform.Interfaces;

public interface ITradeService
{
    bool BuyAsset(User user, Asset asset, decimal quantity);
    bool SellAsset(User user, Asset asset, decimal quantity);
    bool ShortSell(User user, Asset asset, decimal quantity);
    bool CoverShort(User user, Asset asset, decimal quantity);
    bool PlaceStopLoss(Trader trader, Asset asset, decimal triggerPrice, decimal quantity);
    bool PlaceTakeProfit(Trader trader, Asset asset, decimal triggerPrice, decimal quantity);
    bool PlaceLimitOrder(Trader trader, Asset asset, OrderType type, decimal triggerPrice, decimal quantity);
    bool CancelOrder(Trader trader, Guid orderId);
    Portfolio GetPortfolio(User user);
    List<Trade> GetUserTrades(Guid userId);
    List<Trade> GetAllTrades();
    bool Deposit(User user, decimal amount);
    bool Withdraw(User user, decimal amount);
}
