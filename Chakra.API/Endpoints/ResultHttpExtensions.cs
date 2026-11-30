using Chakra.Application.Common;

namespace Chakra.API.Endpoints;

// Satu-satunya penerjemah Result -> IResult. Endpoint tidak membangun Results.Ok/BadRequest sendiri.
// Sukses dibungkus ApiResponse<T>, gagal dibungkus ApiErrorResponse (lihat rest-api-design §8).
public static class ResultHttpExtensions
{
    // 200 OK
    public static IResult ToHttpResult<T>(this Result<T> result, string message = "Request successful") =>
        result.IsSuccess
            ? Results.Ok(ApiResponse<T>.Success(result.Data!, StatusCodes.Status200OK, message))
            : result.ToErrorResult();

    // 201 Created + Location, untuk POST yang membuat resource dengan GET /{id} sendiri
    public static IResult ToCreatedHttpResult<T>(this Result<T> result, Func<T, string> location,
        string message = "Data created successfully") =>
        result.IsSuccess
            ? Results.Created(location(result.Data!), ApiResponse<T>.Success(result.Data!, StatusCodes.Status201Created, message))
            : result.ToErrorResult();

    // 202 Accepted, untuk pekerjaan yang hanya diantrikan (rest-api-design §9)
    public static IResult ToAcceptedHttpResult<T>(this Result<T> result, string message, string? statusUri = null) =>
        result.IsSuccess
            ? Results.Accepted(statusUri, ApiResponse<T>.Success(result.Data!, StatusCodes.Status202Accepted, message))
            : result.ToErrorResult();

    private static IResult ToErrorResult<T>(this Result<T> result)
    {
        var code = result.ErrorType switch
        {
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ when result.Errors != null => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status422UnprocessableEntity
        };

        var body = result.Errors != null
            ? ApiErrorResponse.Validation(result.Error!, result.Errors, code)
            : ApiErrorResponse.Error(result.Error!, code);

        return Results.Json(body, statusCode: code);
    }
}
