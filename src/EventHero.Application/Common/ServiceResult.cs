namespace EventHero.Application.Common;

public enum ServiceError
{
    None,
    BadRequest, // wrong data -> 400
    NotFound,   // does not exist -> 404
    Forbidden   // not allowed -> 403
}

// One answer shape for every service: it worked (with a value), or why it failed.
// The controller turns it into 200 / 400 / 403 / 404.
public class ServiceResult<T>
{
    public bool Succeeded { get; init; }
    public T? Value { get; init; }
    public string? Error { get; init; }
    public ServiceError ErrorType { get; init; }

    public static ServiceResult<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public static ServiceResult<T> Fail(string error) => new() { Error = error, ErrorType = ServiceError.BadRequest };
    public static ServiceResult<T> NotFound(string error) => new() { Error = error, ErrorType = ServiceError.NotFound };
    public static ServiceResult<T> Forbidden(string error) => new() { Error = error, ErrorType = ServiceError.Forbidden };
}

// Who is calling the API (read from the JWT token in the controller)
public record Caller(int UserId, bool IsAdmin, bool IsSuperAdmin, bool IsFieldTeam = false);
