using LmsApi.Application.DTOs.Common;
using LmsApi.Application.DTOs.Enrollments;
using LmsApi.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsApi.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize(Roles = "Admin,Instructor,Student")]
[Produces("application/json")]
public class EnrollmentsController : ControllerBase
{
    private readonly IEnrollmentService _enrollmentService;
    private readonly ILogger<EnrollmentsController> _logger;

    public EnrollmentsController(IEnrollmentService enrollmentService, ILogger<EnrollmentsController> logger)
    {
        _enrollmentService = enrollmentService;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<EnrollmentResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Enroll([FromBody] EnrollRequest request, CancellationToken cancellationToken)
    {
        var enrollment = await _enrollmentService.EnrollAsync(request, cancellationToken);
        _logger.LogInformation("User {UserId} enrolled in course {CourseId}", request.UserId, request.CourseId);
        return CreatedAtAction(nameof(GetUserEnrollments), new { userId = request.UserId }, ApiResponse<EnrollmentResponse>.Ok(enrollment));
    }

    [HttpGet("user/{userId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EnrollmentResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserEnrollments(Guid userId, CancellationToken cancellationToken)
    {
        var enrollments = await _enrollmentService.GetUserEnrollmentsAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<EnrollmentResponse>>.Ok(enrollments));
    }
}
