using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public class Admin : User
{
    private int      _assetsManaged;
    private int      _newsPublished;
    private DateTime _lastAdminAction = DateTime.UtcNow;
    private List<string> _actionHistory = [];

    [JsonInclude] public int      AssetsManaged    { get => _assetsManaged;    private set => _assetsManaged    = value; }
    [JsonInclude] public int      NewsPublished    { get => _newsPublished;    private set => _newsPublished    = value; }
    [JsonInclude] public DateTime LastAdminAction  { get => _lastAdminAction;  private set => _lastAdminAction  = value; }
    [JsonInclude] public List<string> ActionHistory { get => _actionHistory;   private set => _actionHistory    = value ?? []; }

    public Admin()
    {
        Role = UserRole.Admin;
    }

    public void RecordAction(string action)
    {
        _actionHistory.Add($"[{DateTime.UtcNow:yyyy-MM-dd HH:mm}] {action}");
        _lastAdminAction = DateTime.UtcNow;
    }

    public void IncrementAssetsManaged() => _assetsManaged++;
    public void IncrementNewsPublished() => _newsPublished++;

    public override string GetRoleDisplay()    => "System Administrator";
    public override string GetWelcomeMessage() =>
        $"Welcome back, Admin {Username}. Assets managed: {_assetsManaged} | News published: {_newsPublished}.";

    public override string ToString() =>
        $"[ADMIN] {Username} | Assets:{_assetsManaged} | News:{_newsPublished} | Last action:{_lastAdminAction:yyyy-MM-dd HH:mm}";
}
