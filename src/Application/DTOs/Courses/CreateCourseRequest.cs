namespace LmsApi.Application.DTOs.Courses;

public record CreateCourseRequest(string Title, string? Description, int Credits);
