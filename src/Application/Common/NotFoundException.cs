namespace LmsApi.Application.Common;

public class NotFoundException : ApplicationException
{
    public NotFoundException(string resource, object key)
        : base($"{resource} with key '{key}' was not found.", "NOT_FOUND", 404)
    {
    }
}
