using LmsApi.Domain.Entities;

namespace LmsApi.Application.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(User user);
    (string Token, DateTime ExpiresAtUtc) CreateRefreshToken();
}
