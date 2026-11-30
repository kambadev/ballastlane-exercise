using BallastLane.Application.DTOs;
using BallastLane.Application.Services;
using BallastLane.Domain.Common;

namespace BallastLane.Tests.Application;

public sealed class AuthServiceTests
{
    private readonly InMemoryUserRepository _userRepository = new();
    private readonly FakePasswordHasher _passwordHasher = new();
    private readonly FakeClock _clock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _userRepository,
            _passwordHasher,
            new FakeTokenProvider(_clock),
            _clock);
    }

    [Fact]
    public async Task RegisterAsync_ValidInput_NormalizesEmailTrimsNameHashesPasswordAndReturnsJwt()
    {
        var request = new RegisterRequestDto("  Jordan Lee  ", "  Jordan.Lee@Example.COM ", "StrongPass123!");

        var result = await _sut.RegisterAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal("Jordan Lee", result.Value.User.FullName);
        Assert.Equal("jordan.lee@example.com", result.Value.User.Email);
        Assert.Equal("2026-11-30T19:00:00Z", result.Value.User.CreatedAtUtc);
        Assert.Equal("2026-12-01T19:00:00Z", result.Value.ExpiresAtUtc);
        Assert.StartsWith("jwt-for-", result.Value.Token);

        var stored = await _userRepository.GetByEmailAsync("jordan.lee@example.com");
        Assert.NotNull(stored);
        Assert.NotEqual("StrongPass123!", stored.PasswordHash);
        Assert.True(_passwordHasher.VerifyPassword("StrongPass123!", stored.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmailCaseInsensitive_ReturnsEmailAlreadyExists()
    {
        await _sut.RegisterAsync(new RegisterRequestDto("Jordan Lee", "jordan@example.com", "StrongPass123!"));

        var duplicate = await _sut.RegisterAsync(new RegisterRequestDto("Jordan Clone", "JORDAN@example.com", "AnotherPass123!"));

        Assert.True(duplicate.IsFailure);
        Assert.Equal(ErrorCodes.EmailAlreadyExists, duplicate.Error!.Code);
    }

    [Theory]
    [InlineData("", "valid@example.com", "StrongPass123!", "fullName")]
    [InlineData("A", "valid@example.com", "StrongPass123!", "fullName")]
    [InlineData("Valid Name", "not-an-email", "StrongPass123!", "email")]
    [InlineData("Valid Name", "", "StrongPass123!", "email")]
    [InlineData("Valid Name", "valid@example.com", "short", "password")]
    [InlineData("Valid Name", "valid@example.com", "        ", "password")]
    public async Task RegisterAsync_InvalidFields_ReturnsValidationErrorWithFieldKey(
        string fullName,
        string email,
        string password,
        string expectedField)
    {
        var result = await _sut.RegisterAsync(new RegisterRequestDto(fullName, email, password));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.ValidationError, result.Error!.Code);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.True(result.Error.FieldErrors.ContainsKey(expectedField));
    }

    [Fact]
    public async Task RegisterAsync_OverlengthFields_ReturnsValidationErrors()
    {
        var longName = new string('N', 101);
        var longEmail = $"{new string('a', 250)}@ex.com";
        var longPassword = new string('P', 129);

        var result = await _sut.RegisterAsync(new RegisterRequestDto(longName, longEmail, longPassword));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.ValidationError, result.Error!.Code);
        Assert.Contains("fullName", result.Error.FieldErrors!.Keys);
        Assert.Contains("email", result.Error.FieldErrors.Keys);
        Assert.Contains("password", result.Error.FieldErrors.Keys);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenAndUser()
    {
        await _sut.RegisterAsync(new RegisterRequestDto("Alex Rivera", "alex@ballastlane.com", "DemoPass123!"));

        var login = await _sut.LoginAsync(new LoginRequestDto("  ALEX@ballastlane.com ", "DemoPass123!"));

        Assert.True(login.IsSuccess);
        Assert.Equal("alex@ballastlane.com", login.Value.User.Email);
        Assert.NotEmpty(login.Value.Token);
    }

    [Theory]
    [InlineData("unknown@ballastlane.com", "DemoPass123!")]
    [InlineData("alex@ballastlane.com", "WrongPassword123!")]
    public async Task LoginAsync_WrongEmailOrPassword_ReturnsInvalidCredentials(string email, string password)
    {
        await _sut.RegisterAsync(new RegisterRequestDto("Alex Rivera", "alex@ballastlane.com", "DemoPass123!"));

        var login = await _sut.LoginAsync(new LoginRequestDto(email, password));

        Assert.True(login.IsFailure);
        Assert.Equal(ErrorCodes.InvalidCredentials, login.Error!.Code);
    }

    [Theory]
    [InlineData("", "DemoPass123!", "email")]
    [InlineData("alex@ballastlane.com", "", "password")]
    [InlineData("   ", "   ", "email")]
    public async Task LoginAsync_BlankFields_ReturnsValidationError(
        string email,
        string password,
        string expectedField)
    {
        var login = await _sut.LoginAsync(new LoginRequestDto(email, password));

        Assert.True(login.IsFailure);
        Assert.Equal(ErrorCodes.ValidationError, login.Error!.Code);
        Assert.Contains(expectedField, login.Error.FieldErrors!.Keys);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ExistingAndMissingUsers_ReturnsExpectedResult()
    {
        var registered = await _sut.RegisterAsync(new RegisterRequestDto("Alex Rivera", "alex@ballastlane.com", "DemoPass123!"));

        var found = await _sut.GetCurrentUserAsync(registered.Value.User.Id);
        var missing = await _sut.GetCurrentUserAsync(Guid.NewGuid());
        var empty = await _sut.GetCurrentUserAsync(Guid.Empty);

        Assert.True(found.IsSuccess);
        Assert.Equal("Alex Rivera", found.Value.FullName);
        Assert.True(missing.IsFailure);
        Assert.Equal(ErrorCodes.Unauthorized, missing.Error!.Code);
        Assert.True(empty.IsFailure);
        Assert.Equal(ErrorCodes.Unauthorized, empty.Error!.Code);
    }
}
