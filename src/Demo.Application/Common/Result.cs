namespace Demo.Application.Common;

/// <summary>
/// Kutilgan biznes xatosini exception ishlatmasdan ifodalaydi.
/// HTTP status kodlari WebAPI qatlamida belgilanadi.
/// </summary>
public sealed class Result<T>
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result<T> Success(T value)
    {
        return new Result<T>(value, null);
    }

    public static Result<T> Failure(string code, string message)
    {
        return new Result<T>(default, new Error(code, message));
    }
}
