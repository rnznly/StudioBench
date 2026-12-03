namespace StudioBench.Models;

/// <summary>
/// Non-generic operation result wrapper conveying success or a canonical <see cref="ErrorResponse"/>.
/// </summary>
public class ServiceResult
{
    protected ServiceResult(bool isSuccess, ErrorResponse? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public ErrorResponse? Error { get; }

    public static ServiceResult Ok() => new(true, null);

    public static ServiceResult Fail(ErrorResponse error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(false, error);
    }

    public static ServiceResult Fail(
        string errorCode,
        string message,
        IReadOnlyList<FieldError>? fieldErrors = null) =>
        Fail(new ErrorResponse
        {
            ErrorCode = errorCode,
            Message = message,
            FieldErrors = fieldErrors
        });
}

/// <summary>
/// Typed operation result wrapper conveying payload data on success or an <see cref="ErrorResponse"/> on failure.
/// </summary>
public sealed class ServiceResult<T> : ServiceResult
{
    private ServiceResult(bool isSuccess, T? data, ErrorResponse? error)
        : base(isSuccess, error)
    {
        Data = data;
    }

    public T? Data { get; }

    public static ServiceResult<T> Ok(T data) => new(true, data, null);

    public static new ServiceResult<T> Fail(ErrorResponse error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(false, default, error);
    }

    public static new ServiceResult<T> Fail(
        string errorCode,
        string message,
        IReadOnlyList<FieldError>? fieldErrors = null) =>
        Fail(new ErrorResponse
        {
            ErrorCode = errorCode,
            Message = message,
            FieldErrors = fieldErrors
        });
}
