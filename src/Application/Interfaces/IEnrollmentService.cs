using LmsApi.Application.DTOs.Enrollments;

namespace LmsApi.Application.Interfaces;

public interface IEnrollmentService
{
    Task<EnrollmentResponse> EnrollAsync(EnrollRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EnrollmentResponse>> GetUserEnrollmentsAsync(Guid userId, CancellationToken cancellationToken = default);
}
