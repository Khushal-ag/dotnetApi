using System.Net;
using System.Text.Json;
using LmsApi.Application.DTOs.Common;

namespace LmsApi.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;

        if (exception is LmsApi.Application.Common.ApplicationException appEx)
        {
            _logger.LogWarning("Business rule / validation: {Message}. TraceId: {TraceId}", appEx.Message, traceId);
        }
        else
        {
            _logger.LogError(exception, "Unhandled exception: {Message}. TraceId: {TraceId}. StackTrace: {StackTrace}",
                exception.Message, traceId, exception.StackTrace);
        }

        var (statusCode, errors) = exception switch
        {
            LmsApi.Application.Common.ApplicationException ex => (ex.StatusCode, new List<string> { ex.Message }),
            _ => ((int)HttpStatusCode.InternalServerError, new List<string> { "An unexpected error occurred." })
        };

        var response = ApiResponse<object>.Fail(errors, traceId: null);
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
