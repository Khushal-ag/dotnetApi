using LmsApi.Application.Common;
using LmsApi.Application.DTOs.Enrollments;
using LmsApi.Application.Interfaces;
using LmsApi.Domain.Entities;

namespace LmsApi.Application.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICourseRepository _courseRepository;

    public EnrollmentService(
        IEnrollmentRepository enrollmentRepository,
        IUserRepository userRepository,
        ICourseRepository courseRepository)
    {
        _enrollmentRepository = enrollmentRepository;
        _userRepository = userRepository;
        _courseRepository = courseRepository;
    }

    public async Task<EnrollmentResponse> EnrollAsync(EnrollRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
            throw new NotFoundException("User", request.UserId);

        var course = await _courseRepository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course is null)
            throw new NotFoundException("Course", request.CourseId);

        if (!course.IsActive)
            throw new Common.ApplicationException("Cannot enroll in an inactive course.", "COURSE_INACTIVE", 400);

        var existing = await _enrollmentRepository.GetByUserAndCourseAsync(request.UserId, request.CourseId, cancellationToken);
        if (existing is not null && existing.Status == EnrollmentStatus.Active)
            throw new Common.ApplicationException("User is already enrolled in this course.", "ALREADY_ENROLLED", 409);

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            CourseId = request.CourseId,
            EnrolledAtUtc = DateTime.UtcNow,
            Status = EnrollmentStatus.Active
        };

        await _enrollmentRepository.AddAsync(enrollment, cancellationToken);

        return new EnrollmentResponse(
            enrollment.Id,
            enrollment.UserId,
            enrollment.CourseId,
            course.Title,
            enrollment.EnrolledAtUtc,
            enrollment.Status.ToString());
    }

    public async Task<IReadOnlyList<EnrollmentResponse>> GetUserEnrollmentsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var enrollments = await _enrollmentRepository.GetByUserIdAsync(userId, cancellationToken);
        var result = new List<EnrollmentResponse>();

        foreach (var e in enrollments)
        {
            var course = await _courseRepository.GetByIdAsync(e.CourseId, cancellationToken);
            result.Add(new EnrollmentResponse(
                e.Id,
                e.UserId,
                e.CourseId,
                course?.Title ?? "Unknown",
                e.EnrolledAtUtc,
                e.Status.ToString()));
        }

        return result;
    }
}
