namespace LmsApi.Application.DTOs.Courses;

public record UpdateCourseRequest(string? Title, string? Description, int? Credits, bool? IsActive);
