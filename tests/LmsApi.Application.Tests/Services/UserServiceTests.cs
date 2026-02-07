using FluentAssertions;
using LmsApi.Application.Common;
using LmsApi.Application.DTOs.Users;
using LmsApi.Application.Interfaces;
using LmsApi.Application.Services;
using LmsApi.Domain.Entities;
using Moq;
using Xunit;

namespace LmsApi.Application.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IPasswordHasher> _passwordHasher;
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _userRepo = new Mock<IUserRepository>();
        _passwordHasher = new Mock<IPasswordHasher>();
        _sut = new UserService(_userRepo.Object, _passwordHasher.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserExists_ReturnsUserResponse()
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = "u@test.com",
            FirstName = "John",
            LastName = "Doe",
            Role = "Student",
            CreatedAtUtc = DateTime.UtcNow
        };
        _userRepo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await _sut.GetByIdAsync(id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(id);
        result.Email.Should().Be("u@test.com");
        result.FirstName.Should().Be("John");
        result.LastName.Should().Be("Doe");
        result.Role.Should().Be("Student");
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserNotFound_ReturnsNull()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await _sut.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsPaginatedUserResponses()
    {
        var users = new List<User>
        {
            new() { Id = Guid.NewGuid(), Email = "a@test.com", FirstName = "A", LastName = "A", Role = "Student", CreatedAtUtc = DateTime.UtcNow },
            new() { Id = Guid.NewGuid(), Email = "b@test.com", FirstName = "B", LastName = "B", Role = "Student", CreatedAtUtc = DateTime.UtcNow }
        };
        _userRepo.Setup(r => r.GetAllAsync(20, 20, It.IsAny<CancellationToken>())).ReturnsAsync(users);

        var result = await _sut.GetAllAsync(2, 20);

        result.Should().HaveCount(2);
        result[0].Email.Should().Be("a@test.com");
        result[1].Email.Should().Be("b@test.com");
    }

    [Fact]
    public async Task CreateAsync_WhenEmailNotTaken_ReturnsUserResponse()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);

        var request = new CreateUserRequest("new@test.com", "Pass123!", "New", "User");
        var result = await _sut.CreateAsync(request);

        result.Should().NotBeNull();
        result.Email.Should().Be("new@test.com");
        result.FirstName.Should().Be("New");
        result.LastName.Should().Be("User");
        result.Role.Should().Be("Student");
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateAsync_WhenEmailExists_ThrowsApplicationException()
    {
        var existing = new User { Id = Guid.NewGuid(), Email = "existing@test.com" };
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var request = new CreateUserRequest("existing@test.com", "Pass123!", "First", "Last");
        var act = () => _sut.CreateAsync(request);

        await act.Should().ThrowAsync<LmsApi.Application.Common.ApplicationException>()
            .Where(e => e.Code == "DUPLICATE_EMAIL" && e.StatusCode == 409);
        _userRepo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenUserExists_ReturnsUpdatedUserResponse()
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = "u@test.com",
            FirstName = "Old",
            LastName = "Name",
            Role = "Student",
            CreatedAtUtc = DateTime.UtcNow
        };
        _userRepo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var request = new UpdateUserRequest("NewFirst", "NewLast");
        var result = await _sut.UpdateAsync(id, request);

        result.Should().NotBeNull();
        result!.FirstName.Should().Be("NewFirst");
        result.LastName.Should().Be("NewLast");
        user.FirstName.Should().Be("NewFirst");
        user.LastName.Should().Be("NewLast");
    }

    [Fact]
    public async Task UpdateAsync_WhenUserNotFound_ReturnsNull()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await _sut.UpdateAsync(Guid.NewGuid(), new UpdateUserRequest("A", "B"));

        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WhenUserExists_ReturnsTrue()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "u@test.com" };
        _userRepo.Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _userRepo.Setup(r => r.DeleteAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _sut.DeleteAsync(user.Id);

        result.Should().BeTrue();
        _userRepo.Verify(r => r.DeleteAsync(user, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenUserNotFound_ReturnsFalse()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await _sut.DeleteAsync(Guid.NewGuid());

        result.Should().BeFalse();
        _userRepo.Verify(r => r.DeleteAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
