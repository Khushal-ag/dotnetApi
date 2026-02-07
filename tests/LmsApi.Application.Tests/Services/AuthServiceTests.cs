using FluentAssertions;
using LmsApi.Application.DTOs.Auth;
using LmsApi.Application.Interfaces;
using LmsApi.Application.Services;
using LmsApi.Domain.Entities;
using Moq;
using Xunit;

namespace LmsApi.Application.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IRefreshTokenRepository> _refreshRepo;
    private readonly Mock<IPasswordHasher> _passwordHasher;
    private readonly Mock<ITokenService> _tokenService;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _userRepo = new Mock<IUserRepository>();
        _refreshRepo = new Mock<IRefreshTokenRepository>();
        _passwordHasher = new Mock<IPasswordHasher>();
        _tokenService = new Mock<ITokenService>();
        _sut = new AuthService(_userRepo.Object, _refreshRepo.Object, _passwordHasher.Object, _tokenService.Object);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailNotTaken_ReturnsAuthResponseWithUserInfo()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);
        _tokenService.Setup(t => t.CreateRefreshToken()).Returns(("refresh123", DateTime.UtcNow.AddDays(7)));
        _tokenService.Setup(t => t.GenerateAccessToken(It.IsAny<User>())).Returns("access123");
        _refreshRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>())).ReturnsAsync((RefreshToken rt, CancellationToken _) => rt);

        var request = new RegisterRequest("user@example.com", "Pass123!", "Jane", "Doe");
        var result = await _sut.RegisterAsync(request);

        result.Should().NotBeNull();
        result!.Email.Should().Be("user@example.com");
        result.AccessToken.Should().Be("access123");
        result.RefreshToken.Should().Be("refresh123");
        result.Role.Should().Be("Student");
        result.UserId.Should().NotBeEmpty();
        _userRepo.Verify(r => r.AddAsync(It.Is<User>(u => u.Email == "user@example.com" && u.Role == "Student"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsApplicationException()
    {
        var existing = new User { Id = Guid.NewGuid(), Email = "user@example.com" };
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var request = new RegisterRequest("user@example.com", "Pass123!", "Jane", "Doe");
        var act = () => _sut.RegisterAsync(request);

        await act.Should().ThrowAsync<LmsApi.Application.Common.ApplicationException>()
            .Where(e => e.Code == "DUPLICATE_EMAIL" && e.StatusCode == 409);
        _userRepo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WhenCredentialsValid_ReturnsAuthResponse()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            PasswordHash = "hashed",
            FirstName = "Jane",
            LastName = "Doe",
            Role = "Student"
        };
        _userRepo.Setup(r => r.GetByEmailAsync("user@example.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("Pass123!", "hashed")).Returns(true);
        _tokenService.Setup(t => t.CreateRefreshToken()).Returns(("refresh456", DateTime.UtcNow.AddDays(7)));
        _tokenService.Setup(t => t.GenerateAccessToken(user)).Returns("access456");
        _refreshRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>())).ReturnsAsync((RefreshToken rt, CancellationToken _) => rt);

        var request = new LoginRequest("user@example.com", "Pass123!");
        var result = await _sut.LoginAsync(request);

        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.Email.Should().Be("user@example.com");
        result.AccessToken.Should().Be("access456");
        result.RefreshToken.Should().Be("refresh456");
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordWrong_ReturnsNull()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "user@example.com", PasswordHash = "hashed" };
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var result = await _sut.LoginAsync(new LoginRequest("user@example.com", "WrongPass"));

        result.Should().BeNull();
    }

    [Fact]
    public async Task LoginAsync_WhenUserNotFound_ReturnsNull()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await _sut.LoginAsync(new LoginRequest("nobody@example.com", "Pass123!"));

        result.Should().BeNull();
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenTokenValid_ReturnsNewAuthResponse()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "user@example.com", Role = "Student" };
        var stored = new RefreshToken { Id = Guid.NewGuid(), UserId = user.Id, Token = "old-refresh", ExpiresAtUtc = DateTime.UtcNow.AddDays(1) };
        _refreshRepo.Setup(r => r.GetByTokenAsync("old-refresh", It.IsAny<CancellationToken>())).ReturnsAsync(stored);
        _refreshRepo.Setup(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _userRepo.Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _tokenService.Setup(t => t.CreateRefreshToken()).Returns(("new-refresh", DateTime.UtcNow.AddDays(7)));
        _tokenService.Setup(t => t.GenerateAccessToken(user)).Returns("new-access");
        _refreshRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>())).ReturnsAsync((RefreshToken rt, CancellationToken _) => rt);

        var result = await _sut.RefreshTokenAsync(new RefreshTokenRequest("old-refresh"));

        result.Should().NotBeNull();
        result!.RefreshToken.Should().Be("new-refresh");
        result.AccessToken.Should().Be("new-access");
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenTokenInvalid_ReturnsNull()
    {
        _refreshRepo.Setup(r => r.GetByTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((RefreshToken?)null);

        var result = await _sut.RefreshTokenAsync(new RefreshTokenRequest("invalid-token"));

        result.Should().BeNull();
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenTokenRevoked_ReturnsNull()
    {
        var stored = new RefreshToken { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Token = "revoked", RevokedAtUtc = DateTime.UtcNow };
        _refreshRepo.Setup(r => r.GetByTokenAsync("revoked", It.IsAny<CancellationToken>())).ReturnsAsync(stored);

        var result = await _sut.RefreshTokenAsync(new RefreshTokenRequest("revoked"));

        result.Should().BeNull();
    }
}
