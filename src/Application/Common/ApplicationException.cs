namespace LmsApi.Application.Common;

public class ApplicationException : Exception
{
    public string Code { get; }
    public int StatusCode { get; }

    public ApplicationException(string message, string code = "APPLICATION_ERROR", int statusCode = 400)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }
}
