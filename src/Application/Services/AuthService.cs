using LmsApi.Application.Common;
using LmsApi.Application.DTOs.Auth;
using LmsApi.Application.Interfaces;
using LmsApi.Domain.Entities;
using LmsApi.Domain.Constants;

namespace LmsApi.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existing is not null)
            throw new Common.ApplicationException("A user with this email already exists.", "DUPLICATE_EMAIL", 409);

        var role = string.IsNullOrWhiteSpace(request.Role) || !Roles.All.Contains(request.Role.Trim())
            ? Roles.Student
            : request.Role.Trim();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = role,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user, cancellationToken);

        var (refreshTokenValue, refreshExpires) = _tokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAtUtc = refreshExpires,
            CreatedAtUtc = DateTime.UtcNow
        };
        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);

        var accessToken = _tokenService.GenerateAccessToken(user);
        var accessExpires = DateTime.UtcNow.AddMinutes(15); // Should match JWT config

        return new AuthResponse(accessToken, refreshTokenValue, accessExpires, user.Id, user.Email, user.Role);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            return null;

        var (refreshTokenValue, refreshExpires) = _tokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAtUtc = refreshExpires,
            CreatedAtUtc = DateTime.UtcNow
        };
        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);

        var accessToken = _tokenService.GenerateAccessToken(user);
        var accessExpires = DateTime.UtcNow.AddMinutes(15);

        return new AuthResponse(accessToken, refreshTokenValue, accessExpires, user.Id, user.Email, user.Role);
    }

    public async Task<AuthResponse?> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var stored = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (stored is null || !stored.IsActive)
            return null;

        stored.RevokedAtUtc = DateTime.UtcNow;
        await _refreshTokenRepository.UpdateAsync(stored, cancellationToken);

        var user = await _userRepository.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null)
            return null;

        var (newRefreshValue, newRefreshExpires) = _tokenService.CreateRefreshToken();
        var newRefresh = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = newRefreshValue,
            ExpiresAtUtc = newRefreshExpires,
            CreatedAtUtc = DateTime.UtcNow,
            ReplacedByToken = null
        };
        await _refreshTokenRepository.AddAsync(newRefresh, cancellationToken);

        var accessToken = _tokenService.GenerateAccessToken(user);
        var accessExpires = DateTime.UtcNow.AddMinutes(15);

        return new AuthResponse(accessToken, newRefreshValue, accessExpires, user.Id, user.Email, user.Role);
    }
}
