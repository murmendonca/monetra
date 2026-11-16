namespace Monetra.Domain.Models;

public enum ErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Forbidden = 3
}

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public ErrorType ErrorType { get; }
    public IReadOnlyList<string> Errors { get; }

    protected Result(bool isSuccess, ErrorType errorType, IEnumerable<string>? errors)
    {
        IsSuccess = isSuccess;
        ErrorType = errorType;
        Errors = errors?.ToList() ?? [];
    }

    public static Result Success() => new(true, ErrorType.None, null);
    public static Result Failure(string error, ErrorType type = ErrorType.Validation) => new(false, type, [error]);
    public static Result NotFound(string error) => Failure(error, ErrorType.NotFound);
    public static Result Forbidden(string error) => Failure(error, ErrorType.Forbidden);

    public static Result<T> Success<T>(T value) => new(value, true, ErrorType.None, null);
    public static Result<T> Failure<T>(string error, ErrorType type = ErrorType.Validation) => new(default, false, type, [error]);
    public static Result<T> Failure<T>(Result source) => new(default, false, source.ErrorType, source.Errors);
    public static Result<T> NotFound<T>(string error) => Failure<T>(error, ErrorType.NotFound);
    public static Result<T> Forbidden<T>(string error) => Failure<T>(error, ErrorType.Forbidden);
}

public class Result<T> : Result
{
    public T? Value { get; }

    internal Result(T? value, bool isSuccess, ErrorType errorType, IEnumerable<string>? errors)
        : base(isSuccess, errorType, errors)
    {
        Value = value;
    }
}
