namespace LmsApi.Application.DTOs.Users;

public record CreateUserRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName
);
