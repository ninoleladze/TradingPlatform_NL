using TradingPlatform.Models;

namespace TradingPlatform.Interfaces;

public interface IMarketService
{
    List<Asset> GetAllAssets();
    Asset? GetAssetBySymbol(string symbol);
    Asset? GetAssetById(Guid id);
    bool AddAsset(Asset asset);
    bool UpdateAssetPrice(Guid assetId, decimal newPrice);
    bool DeleteAsset(Guid assetId);
    void SimulateMarketUpdate();
    void ApplyNewsImpact(MarketNews news);
    List<HistoricalPrice> GetHistoricalPrices();
    List<MarketNews> GetAllNews();
    bool PublishNews(MarketNews news);
}
