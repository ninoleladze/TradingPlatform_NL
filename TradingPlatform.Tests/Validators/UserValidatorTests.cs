namespace TradingPlatform.Tests.Validators;

public class UserValidatorTests
{
    private readonly UserValidator _validator = new();

    private static RegistrationInput Valid() => new()
    {
        Username        = "nino_123",
        Email           = "nino@example.ge",
        Password        = "SecurePass1!",
        ConfirmPassword = "SecurePass1!"
    };

    [Fact]
    public void ValidInput_PassesValidation()
    {
        _validator.Validate(Valid()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyUsername_FailsValidation()
    {
        var i = Valid(); i.Username = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Username_TooShort_FailsValidation()
    {
        var i = Valid(); i.Username = "ab";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Username_TooLong_FailsValidation()
    {
        var i = Valid(); i.Username = new string('a', 21);
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Username_WithSpecialChars_FailsValidation()
    {
        var i = Valid(); i.Username = "nino@bad";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Username_WithUnderscores_PassesValidation()
    {
        var i = Valid(); i.Username = "nino_456";
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyEmail_FailsValidation()
    {
        var i = Valid(); i.Email = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void InvalidEmailFormat_FailsValidation()
    {
        var i = Valid(); i.Email = "not-an-email";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ValidEmail_WithSubdomain_PassesValidation()
    {
        var i = Valid(); i.Email = "user@mail.example.com";
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Password_TooShort_FailsValidation()
    {
        var i = Valid(); i.Password = i.ConfirmPassword = "Ab1!";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Password_NoUppercase_FailsValidation()
    {
        var i = Valid(); i.Password = i.ConfirmPassword = "lowercase1!";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Password_NoNumber_FailsValidation()
    {
        var i = Valid(); i.Password = i.ConfirmPassword = "NoNumber!";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Password_NoSpecialChar_FailsValidation()
    {
        var i = Valid(); i.Password = i.ConfirmPassword = "NoSpecial1";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void MismatchedPasswords_FailsValidation()
    {
        var i = Valid();
        i.Password        = "SecurePass1!";
        i.ConfirmPassword = "DifferentPass1!";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void MatchingPasswords_PassValidation()
    {
        var i = Valid();
        i.Password = i.ConfirmPassword = "SamePass123!";
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validation_ReturnsUserFriendlyErrorMessages()
    {
        var i = Valid(); i.Email = "bad";
        var result = _validator.Validate(i);
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("valid email"));
    }
}
