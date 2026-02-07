using System.Text.Json.Serialization;

namespace LmsApi.Application.DTOs.Common;

/// <summary>
/// Unified API response wrapper for consistent JSON structure.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public List<string> Errors { get; init; } = new();

    /// <summary>Included only when set (e.g. for server-side logging); omit for client responses.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TraceId { get; init; }

    public static ApiResponse<T> Ok(T data, string? traceId = null) => new()
    {
        Success = true,
        Data = data,
        TraceId = traceId
    };

    public static ApiResponse<object> Fail(IEnumerable<string> errors, string? traceId = null) => new()
    {
        Success = false,
        Errors = errors.ToList(),
        TraceId = traceId
    };

    public static ApiResponse<object> Fail(string error, string? traceId = null) => Fail(new[] { error }, traceId);
}
