using System.Text.Json;
using TradingPlatform.Infrastructure.Converters;
using TradingPlatform.Interfaces;
using TradingPlatform.Models;
using BC = BCrypt.Net.BCrypt;

namespace TradingPlatform.Services;

public class AuthService : IAuthService
{
    public const string SeedAdminEmail = "admin@trading.ge";

    private List<User> _users;
    private readonly EmailService _email;
    private readonly Dictionary<string, (string Otp, DateTime Expiry, int Attempts)> _otpStore = new();
    private readonly decimal _startingBalance;
    private const int MaxOtpAttempts = 5;

    private static readonly JsonSerializerOptions PolyOptions = new()
    {
        WriteIndented               = true,
        PropertyNameCaseInsensitive = true,
        Converters                  = { new UserJsonConverter(), new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public AuthService(EmailService email, decimal startingBalance)
    {
        _email           = email;
        _startingBalance = startingBalance;
        _users           = LoadUsers();
        SeedAdminIfNeeded();
    }

    public User? Login(string email, string password)
    {
        var user = FindByEmail(email);
        if (user == null)
        {
            LoggerService.Warning($"Login failed — email not found: {email}");
            return null;
        }
        if (user.IsBanned)
        {
            LoggerService.Warning($"Login blocked — banned account: {email}");
            return null;
        }
        if (!BC.Verify(password, user.PasswordHash))
        {
            LoggerService.Warning($"Login failed — wrong password: {email}");
            return null;
        }
        LoggerService.Info($"Password verified: {email}");
        return user;
    }

    public bool Register(string username, string email, string password, UserRole role)
    {
        if (_users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
        {
            LoggerService.Warning($"Register failed — email exists: {email}");
            return false;
        }

        var hash        = BC.HashPassword(password);
        var portfolioId = Guid.NewGuid();

        User user = role switch
        {
            UserRole.Investor => new Investor { InitialBalance = _startingBalance },
            _                 => new Trader   { InitialBalance = _startingBalance }
        };

        user.SetCredentials(username, email, hash);
        user.AssignPortfolio(portfolioId);

        _users.Add(user);
        SaveUsers();
        LoggerService.Info($"User registered: {email} as {role}");
        return true;
    }

    public bool ChangePassword(Guid userId, string currentPassword, string newPassword)
    {
        var user = _users.FirstOrDefault(u => u.Id == userId);
        if (user == null || !BC.Verify(currentPassword, user.PasswordHash)) return false;
        user.UpdatePasswordHash(BC.HashPassword(newPassword));
        SaveUsers();
        LoggerService.Info($"Password changed: {user.Email}");
        return true;
    }

    public string GenerateOtp(string email)
    {
        var otp = Random.Shared.Next(100_000, 999_999).ToString();
        _otpStore[email.ToLower()] = (otp, DateTime.UtcNow.AddMinutes(5), 0);
        return otp;
    }

    public bool ValidateOtp(string email, string otp)
    {
        var key = email.ToLower();
        if (!_otpStore.TryGetValue(key, out var entry)) return false;
        if (DateTime.UtcNow > entry.Expiry) { _otpStore.Remove(key); return false; }
        if (entry.Attempts >= MaxOtpAttempts)
        {
            _otpStore.Remove(key);
            LoggerService.Warning($"OTP locked out after {MaxOtpAttempts} failed attempts: {email}");
            return false;
        }
        if (entry.Otp != otp)
        {
            _otpStore[key] = (entry.Otp, entry.Expiry, entry.Attempts + 1);
            return false;
        }
        _otpStore.Remove(key);
        return true;
    }

    public User? GetUserByEmail(string email) => FindByEmail(email);
    public List<User> GetAllUsers()           => [.. _users];

    public bool PromoteToVip(Guid userId)
    {
        var user = Find(userId);
        if (user == null) return false;
        user.PromoteToVip();
        SaveUsers();
        LoggerService.Info($"User promoted to VIP: {user.Email}");
        return true;
    }

    public bool BanUser(Guid userId)
    {
        var user = Find(userId);
        if (user == null || user.Role == UserRole.Admin) return false;
        user.Ban();
        SaveUsers();
        LoggerService.Warning($"User banned: {user.Email}");
        return true;
    }

    public bool UnbanUser(Guid userId)
    {
        var user = Find(userId);
        if (user == null) return false;
        user.Unban();
        SaveUsers();
        LoggerService.Info($"User unbanned: {user.Email}");
        return true;
    }

    public void SaveUsers() => PersistUsers(_users);

    private User? Find(Guid id) => _users.FirstOrDefault(u => u.Id == id);

    private User? FindByEmail(string email) =>
        _users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

    private void SeedAdminIfNeeded()
    {
        if (_users.Any(u => u.Role == UserRole.Admin)) return;
        var admin = new Admin();
        admin.SetCredentials("Admin", SeedAdminEmail, BC.HashPassword("Admin123!"));
        admin.AssignPortfolio(Guid.NewGuid());
        _users.Add(admin);
        SaveUsers();
        LoggerService.Info("Admin account seeded.");
    }

    private List<User> LoadUsers()
    {
        var path = Path.Combine("Data", "users.json");
        if (!File.Exists(path)) return [];
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<User>>(json, PolyOptions) ?? [];
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to load users: {ex.Message}");
            return [];
        }
    }

    private static void PersistUsers(List<User> users)
    {
        Directory.CreateDirectory("Data");
        try
        {
            var json = JsonSerializer.Serialize(users, PolyOptions);
            File.WriteAllText(Path.Combine("Data", "users.json"), json);
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to save users: {ex.Message}");
        }
    }
}
