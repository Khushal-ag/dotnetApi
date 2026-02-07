using LmsApi.Application.DTOs.Courses;
using LmsApi.Application.Interfaces;
using LmsApi.Domain.Entities;

namespace LmsApi.Application.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courseRepository;

    public CourseService(ICourseRepository courseRepository)
    {
        _courseRepository = courseRepository;
    }

    public async Task<CourseResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await _courseRepository.GetByIdAsync(id, cancellationToken);
        return course is null ? null : MapToResponse(course);
    }

    public async Task<IReadOnlyList<CourseResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var courses = await _courseRepository.GetAllAsync(cancellationToken);
        return courses.Select(MapToResponse).ToList();
    }

    public async Task<CourseResponse> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken = default)
    {
        var course = new Course
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Credits = request.Credits,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _courseRepository.AddAsync(course, cancellationToken);
        return MapToResponse(course);
    }

    public async Task<CourseResponse?> UpdateAsync(Guid id, UpdateCourseRequest request, CancellationToken cancellationToken = default)
    {
        var course = await _courseRepository.GetByIdAsync(id, cancellationToken);
        if (course is null)
            return null;

        if (request.Title is not null)
            course.Title = request.Title.Trim();
        if (request.Description is not null)
            course.Description = request.Description.Trim();
        if (request.Credits.HasValue)
            course.Credits = request.Credits.Value;
        if (request.IsActive.HasValue)
            course.IsActive = request.IsActive.Value;
        course.UpdatedAtUtc = DateTime.UtcNow;

        await _courseRepository.UpdateAsync(course, cancellationToken);
        return MapToResponse(course);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await _courseRepository.GetByIdAsync(id, cancellationToken);
        if (course is null)
            return false;

        await _courseRepository.DeleteAsync(course, cancellationToken);
        return true;
    }

    private static CourseResponse MapToResponse(Course course) =>
        new(course.Id, course.Title, course.Description, course.Credits, course.IsActive, course.CreatedAtUtc);
}
