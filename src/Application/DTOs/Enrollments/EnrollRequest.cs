namespace LmsApi.Application.DTOs.Enrollments;

public record EnrollRequest(Guid UserId, Guid CourseId);
