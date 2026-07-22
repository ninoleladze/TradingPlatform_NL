using TradingPlatform.Models;

namespace TradingPlatform.Interfaces;

public interface IAuthService
{
    User? Login(string email, string password);
    bool Register(string username, string email, string password, UserRole role);
    bool ChangePassword(Guid userId, string currentPassword, string newPassword);
    string GenerateOtp(string email);
    bool ValidateOtp(string email, string otp);
    User? GetUserByEmail(string email);
    List<User> GetAllUsers();
    bool PromoteToVip(Guid userId);
    bool BanUser(Guid userId);
    bool UnbanUser(Guid userId);
}
