namespace HomeSpaceApi.Services;

public enum ServiceError
{
    None,
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict
}

public sealed record ServiceResult<T>(T? Value, ServiceError Error, string? Message)
{
    public bool IsSuccess => Error == ServiceError.None;

    public static ServiceResult<T> Success(T value)
    {
        return new ServiceResult<T>(value, ServiceError.None, null);
    }

    public static ServiceResult<T> Fail(ServiceError error, string message)
    {
        return new ServiceResult<T>(default, error, message);
    }
}

public sealed record ServiceResult(ServiceError Error, string? Message)
{
    public bool IsSuccess => Error == ServiceError.None;

    public static ServiceResult Success()
    {
        return new ServiceResult(ServiceError.None, null);
    }

    public static ServiceResult Fail(ServiceError error, string message)
    {
        return new ServiceResult(error, message);
    }
}
