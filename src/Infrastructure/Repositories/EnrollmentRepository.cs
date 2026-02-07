using LmsApi.Application.Interfaces;
using LmsApi.Domain.Entities;
using LmsApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LmsApi.Infrastructure.Repositories;

public class EnrollmentRepository : IEnrollmentRepository
{
    private readonly ApplicationDbContext _context;

    public EnrollmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Enrollment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _context.Enrollments.FindAsync([id], cancellationToken);

    public async Task<Enrollment?> GetByUserAndCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default) =>
        await _context.Enrollments
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId, cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await _context.Enrollments
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.EnrolledAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<Enrollment> AddAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        await _context.Enrollments.AddAsync(enrollment, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return enrollment;
    }

    public async Task UpdateAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        _context.Enrollments.Update(enrollment);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
