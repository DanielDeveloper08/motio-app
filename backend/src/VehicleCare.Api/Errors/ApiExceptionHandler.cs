using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VehicleCare.Application.Common;

namespace VehicleCare.Api.Errors;

public sealed class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && ct.IsCancellationRequested) return false;
        ProblemDetails problem;
        if (exception is ValidationException validation)
        {
            problem = new ValidationProblemDetails(validation.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => char.ToLowerInvariant(g.Key[0]) + g.Key[1..], g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
            { Status = 400, Title = "Revisa los datos ingresados." };
            problem.Extensions["code"] = "validation_failed";
        }
        else if (exception is AppException app)
        {
            problem = new ProblemDetails { Status = app.Status, Title = app.Message };
            problem.Extensions["code"] = app.Code;
        }
        else
        {
            logger.LogError(exception, "Unhandled request error {TraceId}", context.TraceIdentifier);
            problem = new ProblemDetails { Status = 500, Title = "Ocurrió un error. Intenta nuevamente." };
            problem.Extensions["code"] = "unexpected_error";
            problem.Extensions["debugException"] = exception.ToString();
        }
        problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = problem.Status!.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }
}
