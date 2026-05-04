namespace MassageProject.Api.Services;

public enum ServiceResultStatus
{
    Success,
    NotFound,
    BadRequest,
    Conflict,
    Unauthorized,
    Forbid
}

public sealed class ServiceResult
{
    private ServiceResult(ServiceResultStatus status, string? message = null)
    {
        Status = status;
        Message = message;
    }

    public ServiceResultStatus Status { get; }
    public string? Message { get; }

    public static ServiceResult Success() => new(ServiceResultStatus.Success);
    public static ServiceResult NotFound(string? message = null) => new(ServiceResultStatus.NotFound, message);
    public static ServiceResult BadRequest(string message) => new(ServiceResultStatus.BadRequest, message);
    public static ServiceResult Conflict(string message) => new(ServiceResultStatus.Conflict, message);
    public static ServiceResult Unauthorized(string message) => new(ServiceResultStatus.Unauthorized, message);
    public static ServiceResult Forbid() => new(ServiceResultStatus.Forbid);
}

public sealed class ServiceResult<T>
{
    private ServiceResult(ServiceResultStatus status, T? value = default, string? message = null)
    {
        Status = status;
        Value = value;
        Message = message;
    }

    public ServiceResultStatus Status { get; }
    public T? Value { get; }
    public string? Message { get; }

    public static ServiceResult<T> Success(T value) => new(ServiceResultStatus.Success, value);
    public static ServiceResult<T> NotFound(string? message = null) => new(ServiceResultStatus.NotFound, message: message);
    public static ServiceResult<T> BadRequest(string message) => new(ServiceResultStatus.BadRequest, message: message);
    public static ServiceResult<T> Conflict(string message) => new(ServiceResultStatus.Conflict, message: message);
    public static ServiceResult<T> Unauthorized(string message) => new(ServiceResultStatus.Unauthorized, message: message);
    public static ServiceResult<T> Forbid() => new(ServiceResultStatus.Forbid);
}
