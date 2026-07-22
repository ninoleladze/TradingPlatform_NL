using System.Text.Json;
using System.Text.Json.Serialization;
using TradingPlatform.Data;
using TradingPlatform.Infrastructure.Converters;
using TradingPlatform.Interfaces;
using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class MarketService : IMarketService
{
    private List<Asset>          _assets;
    private List<MarketNews>     _news;
    private List<HistoricalPrice> _history;

    private static readonly JsonSerializerOptions PolyOptions = new()
    {
        WriteIndented               = true,
        PropertyNameCaseInsensitive = true,
        Converters                  = { new AssetJsonConverter(), new JsonStringEnumConverter() }
    };

    public MarketService()
    {
        _assets  = LoadAssets();
        _news    = DataService.Load<MarketNews>("market_news.json");
        _history = DataService.Load<HistoricalPrice>("historical_prices.json");
        SeedAssetsIfNeeded();
    }

    public List<Asset>    GetAllAssets()           => [.. _assets.Where(a => a.IsActive)];
    public List<MarketNews> GetAllNews()           => [.. _news.OrderByDescending(n => n.PublishedAt)];
    public List<HistoricalPrice> GetHistoricalPrices() => [.. _history];

    public Asset? GetAssetBySymbol(string symbol) =>
        _assets.FirstOrDefault(a => a.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase) && a.IsActive);

    public Asset? GetAssetById(Guid id) => _assets.FirstOrDefault(a => a.Id == id);

    public bool AddAsset(Asset asset)
    {
        if (_assets.Any(a => a.Symbol.Equals(asset.Symbol, StringComparison.OrdinalIgnoreCase)))
            return false;
        _assets.Add(asset);
        SaveAssets();
        LoggerService.Info($"Asset added: {asset.Symbol}");
        return true;
    }

    public bool UpdateAssetPrice(Guid assetId, decimal newPrice)
    {
        var asset = _assets.FirstOrDefault(a => a.Id == assetId);
        if (asset == null) return false;

        asset.UpdatePrice(newPrice);
        RecordHistory(asset);
        SaveAssets();
        LoggerService.Info($"Price updated: {asset.Symbol} → ${newPrice:F2}");
        return true;
    }

    public bool DeleteAsset(Guid assetId)
    {
        var asset = _assets.FirstOrDefault(a => a.Id == assetId);
        if (asset == null) return false;
        asset.Deactivate();
        SaveAssets();
        LoggerService.Info($"Asset deactivated: {asset.Symbol}");
        return true;
    }

    public void SimulateMarketUpdate()
    {
        foreach (var asset in _assets.Where(a => a.IsActive))
        {
            var changePct = (decimal)(Random.Shared.NextDouble() * 10 - 5) / 100m;
            asset.ApplyPriceChangePct(changePct);
            RecordHistory(asset);
        }
        SaveAssets();
        DataService.Save("historical_prices.json", _history);
        LoggerService.Info("Market simulation update applied.");
    }

    public void ApplyNewsImpact(MarketNews news)
    {
        if (news.AffectedAssetId == null) return;
        var asset = _assets.FirstOrDefault(a => a.Id == news.AffectedAssetId);
        if (asset == null) return;
        asset.ApplyPriceChangePct(news.ImpactPercent / 100m);
        RecordHistory(asset);
        SaveAssets();
        DataService.Save("market_news.json", _news);
        LoggerService.Info($"News impact on {asset.Symbol}: {news.ImpactPercent:+0.0;-0.0}%");
    }

    public bool PublishNews(MarketNews news)
    {
        _news.Add(news);
        ApplyNewsImpact(news);
        LoggerService.Info($"News published: {news.Title}");
        return true;
    }

    private void RecordHistory(Asset asset)
    {
        var hist = _history.FirstOrDefault(h => h.AssetId == asset.Id);
        if (hist == null)
        {
            hist = new HistoricalPrice { AssetId = asset.Id, AssetSymbol = asset.Symbol };
            _history.Add(hist);
        }
        hist.AddPrice(asset.CurrentPrice);
    }

    private List<Asset> LoadAssets()
    {
        var path = Path.Combine("Data", "assets.json");
        if (!File.Exists(path)) return [];
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<Asset>>(json, PolyOptions) ?? [];
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to load assets: {ex.Message}");
            return [];
        }
    }

    public void SaveAssets()
    {
        Directory.CreateDirectory("Data");
        try
        {
            var json = JsonSerializer.Serialize(_assets, PolyOptions);
            File.WriteAllText(Path.Combine("Data", "assets.json"), json);
        }
        catch (Exception ex) { LoggerService.Error($"Failed to save assets: {ex.Message}"); }
    }

    private void SeedAssetsIfNeeded()
    {
        if (_assets.Count > 0) return;
        _assets =
        [
            new Stock     { Symbol = "AAPL",   Name = "Apple Inc.",        CurrentPrice = 195.50m, PreviousPrice = 193.00m, Exchange = "NASDAQ",  Sector = "Technology",  MarketCap = 3_100_000_000_000m, DividendYield = 0.52m,  EarningsPerShare = 6.42m,   Description = "Consumer electronics & software."    },
            new Stock     { Symbol = "GOOGL",  Name = "Alphabet Inc.",     CurrentPrice = 178.20m, PreviousPrice = 176.00m, Exchange = "NASDAQ",  Sector = "Technology",  MarketCap = 2_200_000_000_000m, DividendYield = 0m,     EarningsPerShare = 7.89m,   Description = "Internet services and AI."          },
            new Stock     { Symbol = "TSLA",   Name = "Tesla Inc.",        CurrentPrice = 245.00m, PreviousPrice = 248.00m, Exchange = "NASDAQ",  Sector = "Automotive",  MarketCap = 780_000_000_000m,   DividendYield = 0m,     EarningsPerShare = 3.62m,   Description = "Electric vehicles and energy."      },
            new Stock     { Symbol = "JPM",    Name = "JPMorgan Chase",    CurrentPrice = 218.40m, PreviousPrice = 215.00m, Exchange = "NYSE",    Sector = "Finance",     MarketCap = 630_000_000_000m,   DividendYield = 2.1m,   EarningsPerShare = 18.25m,  Description = "Global financial services."         },
            new Stock     { Symbol = "NVDA",   Name = "NVIDIA Corp.",      CurrentPrice = 875.00m, PreviousPrice = 860.00m, Exchange = "NASDAQ",  Sector = "Technology",  MarketCap = 2_150_000_000_000m, DividendYield = 0.03m,  EarningsPerShare = 12.96m,  Description = "GPU and AI computing."              },
            new Crypto    { Symbol = "BTC",    Name = "Bitcoin",           CurrentPrice = 67500m,  PreviousPrice = 66800m,  CirculatingSupply = 19_700_000m,  MaxSupply = 21_000_000m,  MarketDominance = 52.3m, Blockchain = "Bitcoin",   IsProofOfStake = false, Description = "Decentralized digital currency."   },
            new Crypto    { Symbol = "ETH",    Name = "Ethereum",          CurrentPrice = 3850m,   PreviousPrice = 3780m,   CirculatingSupply = 120_200_000m, MaxSupply = 0m,           MarketDominance = 17.8m, Blockchain = "Ethereum",  IsProofOfStake = true,  Description = "Smart contract platform."          },
            new Crypto    { Symbol = "SOL",    Name = "Solana",            CurrentPrice = 182m,    PreviousPrice = 179m,    CirculatingSupply = 460_000_000m, MaxSupply = 0m,           MarketDominance = 3.2m,  Blockchain = "Solana",    IsProofOfStake = true,  Description = "High-performance blockchain."      },
            new Bond      { Symbol = "US10Y",  Name = "US Treasury 10Y",   CurrentPrice = 98.50m,  PreviousPrice = 98.20m,  Issuer = "US Government",   CreditRating = "AAA",  CouponRate = 4.25m,  MaturityDate = new DateTime(2034,6,15),  FaceValue = 1000m, Description = "US 10-year government bond."       },
            new Bond      { Symbol = "EUGOV5", Name = "EU Government 5Y",  CurrentPrice = 101.20m, PreviousPrice = 100.90m, Issuer = "European Union",  CreditRating = "AA+", CouponRate = 3.10m,  MaturityDate = new DateTime(2029,3,1),   FaceValue = 1000m, Description = "EU 5-year sovereign bond."         },
            new Commodity { Symbol = "GOLD",   Name = "Gold",              CurrentPrice = 2340m,   PreviousPrice = 2315m,   Unit = "oz",  StorageCostPerMonth = 2.50m, Origin = "Global",    AnnualProduction = 3_300m,       IsRenewable = false, Description = "Precious metal, safe-haven asset." },
            new Commodity { Symbol = "OIL",    Name = "Crude Oil (WTI)",   CurrentPrice = 81.50m,  PreviousPrice = 80.20m,  Unit = "bbl", StorageCostPerMonth = 0.80m, Origin = "USA/OPEC",  AnnualProduction = 100_000_000m, IsRenewable = false, Description = "West Texas Intermediate crude oil." },
        ];
        SaveAssets();
        LoggerService.Info("Default assets seeded.");
    }
}
