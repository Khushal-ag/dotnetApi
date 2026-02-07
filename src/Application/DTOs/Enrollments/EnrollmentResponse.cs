namespace LmsApi.Application.DTOs.Enrollments;

public record EnrollmentResponse(
    Guid Id,
    Guid UserId,
    Guid CourseId,
    string CourseTitle,
    DateTime EnrolledAtUtc,
    string Status
);
