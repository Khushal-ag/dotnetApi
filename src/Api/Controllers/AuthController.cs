using LmsApi.Application.DTOs.Auth;
using LmsApi.Application.DTOs.Common;
using LmsApi.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LmsApi.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;
    private readonly IWebHostEnvironment _env;

    public AuthController(IAuthService authService, ILogger<AuthController> logger, IWebHostEnvironment env)
    {
        _authService = authService;
        _logger = logger;
        _env = env;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        // Only allow client-specified role in Development (e.g. register as Admin for testing)
        var effectiveRequest = _env.IsDevelopment() ? request : request with { Role = null };
        var response = await _authService.RegisterAsync(effectiveRequest, cancellationToken);
        _logger.LogInformation("User registered: {Email}", response.Email);
        return Ok(ApiResponse<AuthResponse>.Ok(response));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(request, cancellationToken);
        if (response is null)
        {
            _logger.LogWarning("Login failed for email: {Email}", request.Email);
            return Unauthorized(ApiResponse<object>.Fail("Invalid email or password."));
        }
        return Ok(ApiResponse<AuthResponse>.Ok(response));
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.RefreshTokenAsync(request, cancellationToken);
        if (response is null)
            return Unauthorized(ApiResponse<object>.Fail("Invalid or expired refresh token."));
        return Ok(ApiResponse<AuthResponse>.Ok(response));
    }
}
