namespace LmsApi.Application.DTOs.Courses;

public record CourseResponse(
    Guid Id,
    string Title,
    string? Description,
    int Credits,
    bool IsActive,
    DateTime CreatedAtUtc
);
