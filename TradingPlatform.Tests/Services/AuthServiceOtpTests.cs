using System.Reflection;

namespace TradingPlatform.Tests.Services;

public class AuthServiceOtpTests : IDisposable
{
    private readonly string    _tempDir;
    private readonly AuthService _auth;

    public AuthServiceOtpTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tp_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        Directory.CreateDirectory(Path.Combine(_tempDir, "Data"));
        Directory.SetCurrentDirectory(_tempDir);

        _auth = new AuthService(null!, 10_000m);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    [Fact]
    public void GenerateOtp_ReturnsSixDigitString()
    {
        var otp = _auth.GenerateOtp("test@test.com");
        otp.Should().HaveLength(6);
        otp.Should().MatchRegex("^[0-9]{6}$");
    }

    [Fact]
    public void GenerateOtp_DifferentCallsProduceDifferentCodes()
    {
        var codes = Enumerable.Range(0, 10)
            .Select(_ => _auth.GenerateOtp("test@test.com"))
            .Distinct()
            .Count();

        codes.Should().BeGreaterThan(1);
    }

    [Fact]
    public void ValidateOtp_CorrectCode_ReturnsTrue()
    {
        var otp = _auth.GenerateOtp("user@test.com");
        _auth.ValidateOtp("user@test.com", otp).Should().BeTrue();
    }

    [Fact]
    public void ValidateOtp_WrongCode_ReturnsFalse()
    {
        _auth.GenerateOtp("user@test.com");
        _auth.ValidateOtp("user@test.com", "000000").Should().BeFalse();
    }

    [Fact]
    public void ValidateOtp_NeverGenerated_ReturnsFalse()
    {
        _auth.ValidateOtp("nobody@test.com", "123456").Should().BeFalse();
    }

    [Fact]
    public void ValidateOtp_CorrectCode_IsConsumedAfterFirstUse()
    {
        var otp = _auth.GenerateOtp("user@test.com");
        _auth.ValidateOtp("user@test.com", otp);
        _auth.ValidateOtp("user@test.com", otp).Should().BeFalse();
    }

    [Fact]
    public void ValidateOtp_IsCaseInsensitiveOnEmail()
    {
        var otp = _auth.GenerateOtp("User@Test.COM");
        _auth.ValidateOtp("user@test.com", otp).Should().BeTrue();
    }

    [Fact]
    public void Register_NewUser_ReturnsTrue()
    {
        var ok = _auth.Register("nino", "nino@test.ge", "Password1!", UserRole.Trader);
        ok.Should().BeTrue();
    }

    [Fact]
    public void Register_DuplicateEmail_ReturnsFalse()
    {
        _auth.Register("nino",  "dup@test.ge", "Password1!", UserRole.Trader);
        var ok = _auth.Register("nino2", "dup@test.ge", "Password1!", UserRole.Investor);
        ok.Should().BeFalse();
    }

    [Fact]
    public void Login_CorrectCredentials_ReturnsUser()
    {
        _auth.Register("nino", "nino@test.ge", "Password1!", UserRole.Trader);
        var user = _auth.Login("nino@test.ge", "Password1!");
        user.Should().NotBeNull();
        user!.Username.Should().Be("nino");
    }

    [Fact]
    public void Login_WrongPassword_ReturnsNull()
    {
        _auth.Register("nino", "nino@test.ge", "Password1!", UserRole.Trader);
        var user = _auth.Login("nino@test.ge", "wrongPassword1!");
        user.Should().BeNull();
    }

    [Fact]
    public void Login_UnknownEmail_ReturnsNull()
    {
        var user = _auth.Login("ghost@test.ge", "Password1!");
        user.Should().BeNull();
    }

    [Fact]
    public void Login_BannedUser_ReturnsNull()
    {
        _auth.Register("nino", "nino@test.ge", "Password1!", UserRole.Trader);
        var user = _auth.GetUserByEmail("nino@test.ge")!;
        _auth.BanUser(user.Id);
        var result = _auth.Login("nino@test.ge", "Password1!");
        result.Should().BeNull();
    }

    [Fact]
    public void PromoteToVip_UpdatesUserInStore()
    {
        _auth.Register("nino", "nino@test.ge", "Password1!", UserRole.Trader);
        var user = _auth.GetUserByEmail("nino@test.ge")!;
        _auth.PromoteToVip(user.Id);
        _auth.GetUserByEmail("nino@test.ge")!.IsVip.Should().BeTrue();
    }
}
