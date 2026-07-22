namespace TradingPlatform.Models;

public class Bond : Asset
{
    public DateTime MaturityDate  { get; init; }
    public decimal  CouponRate    { get; init; }
    public string   Issuer        { get; init; } = string.Empty;
    public string   CreditRating  { get; init; } = string.Empty;
    public decimal  FaceValue     { get; init; } = 1_000m;

    public Bond() { AssetType = AssetType.Bond; }

    public int     DaysToMaturity  => (MaturityDate - DateTime.UtcNow).Days;
    public decimal YieldToMaturity => CurrentPrice == 0 ? 0 : CouponRate / CurrentPrice * 100m;

    public override string GetDisplayInfo() =>
        $"{Symbol,-6} | {Name,-20} | ${CurrentPrice,10:F2} | Coupon:{CouponRate:F2}% | Matures:{MaturityDate:yyyy-MM-dd} | {CreditRating}";

    public override string GetDetailedInfo() =>
        $"Bond:   {Name} ({Symbol})\n" +
        $"  Issuer:         {Issuer}\n" +
        $"  Credit Rating:  {CreditRating}\n" +
        $"  Current Price:  ${CurrentPrice:F2}\n" +
        $"  Face Value:     ${FaceValue:F2}\n" +
        $"  Coupon Rate:    {CouponRate:F2}%\n" +
        $"  Maturity Date:  {MaturityDate:yyyy-MM-dd}\n" +
        $"  Days to Mature: {DaysToMaturity}\n" +
        $"  Yield to Mat.:  {YieldToMaturity:F2}%";

    public override string ToString() =>
        $"[BOND] {Symbol} | {Issuer} | Coupon:{CouponRate:F2}% | Matures:{MaturityDate:yyyy-MM-dd} | {CreditRating}";
}
