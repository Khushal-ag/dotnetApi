using LmsApi.Application.Common;
using LmsApi.Application.DTOs.Users;
using LmsApi.Application.Interfaces;
using LmsApi.Domain.Entities;
using LmsApi.Domain.Constants;

namespace LmsApi.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public UserService(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        return user is null ? null : MapToResponse(user);
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var skip = Math.Max(0, (page - 1) * pageSize);
        var take = Math.Clamp(pageSize, 1, 100);
        var users = await _userRepository.GetAllAsync(skip, take, cancellationToken);
        return users.Select(MapToResponse).ToList();
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);
        if (existing is not null)
            throw new Common.ApplicationException("A user with this email already exists.", "DUPLICATE_EMAIL", 409);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = Roles.Student,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user, cancellationToken);
        return MapToResponse(user);
    }

    public async Task<UserResponse?> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
            return null;

        if (request.FirstName is not null)
            user.FirstName = request.FirstName.Trim();
        if (request.LastName is not null)
            user.LastName = request.LastName.Trim();
        user.UpdatedAtUtc = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);
        return MapToResponse(user);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
            return false;

        await _userRepository.DeleteAsync(user, cancellationToken);
        return true;
    }

    private static UserResponse MapToResponse(User user) =>
        new(user.Id, user.Email, user.FirstName, user.LastName, user.Role, user.CreatedAtUtc);
}
