using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public abstract class User
{
    private string _username    = string.Empty;
    private string _email       = string.Empty;
    private string _passwordHash = string.Empty;
    private bool   _isVip;
    private bool   _isBanned;
    private KycLevel _kycLevel  = KycLevel.Basic;
    private Guid   _portfolioId;

    public Guid     Id        { get; init; } = Guid.NewGuid();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public decimal  InitialBalance { get; init; }

    public UserRole Role { get; protected init; }

    [JsonInclude] public string   Username     { get => _username;     private set => _username     = value; }
    [JsonInclude] public string   Email        { get => _email;        private set => _email        = value; }
    [JsonInclude] public string   PasswordHash { get => _passwordHash; private set => _passwordHash = value; }
    [JsonInclude] public bool     IsVip        { get => _isVip;        private set => _isVip        = value; }
    [JsonInclude] public bool     IsBanned     { get => _isBanned;     private set => _isBanned     = value; }
    [JsonInclude] public KycLevel KycLevel     { get => _kycLevel;     private set => _kycLevel     = value; }
    [JsonInclude] public Guid     PortfolioId  { get => _portfolioId;  private set => _portfolioId  = value; }

    public void SetCredentials(string username, string email, string passwordHash)
    {
        _username     = username;
        _email        = email;
        _passwordHash = passwordHash;
    }

    public void UpdatePasswordHash(string newHash) => _passwordHash = newHash;
    public void AssignPortfolio(Guid portfolioId)  => _portfolioId  = portfolioId;
    public void PromoteToVip()                     => _isVip        = true;
    public void Ban()                              => _isBanned     = true;
    public void Unban()                            => _isBanned     = false;
    public void UpgradeKyc(KycLevel level)         => _kycLevel     = level;

    public virtual string GetRoleDisplay()    => Role.ToString();
    public virtual string GetWelcomeMessage() => $"Welcome, {_username}!";

    public override string ToString() =>
        $"[{Role}] {_username} <{_email}> | VIP:{_isVip} | KYC:{_kycLevel} | Banned:{_isBanned}";
}
