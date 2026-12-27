using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Utilities;
using Core.Application.Resources;
using Core.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Exceptions
{
    /// <summary>
    /// يعيد استجابات أخطاء موحّدة، ويسجّل كل استثناء مع CorrelationId.
    /// لا يكشف تفاصيل الاستثناءات الداخلية للعميل، ويحوّل أخطاء النطاق
    /// وأخطاء قاعدة البيانات المتوقعة إلى 400/409 بدل 500/406.
    /// </summary>
    public sealed class GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var correlationId = ResolveCorrelationId(httpContext);

            httpContext.Response.Headers["X-Correlation-ID"] = correlationId;

            using var logScope = logger.BeginScope(
                new Dictionary<string, object?>
                {
                    ["CorrelationId"] = correlationId
                });

            var problem = exception switch
            {
                ValidationException ex => CreateValidationProblem(ex),

                NotFoundException ex => CreateProblem(
                    StatusCodes.Status404NotFound,
                    ErrorMessages.NotFound,
                    ex.Message,
                    ex.Code),

                BadRequestException ex => CreateProblem(
                    StatusCodes.Status400BadRequest,
                    ErrorMessages.BadRequest,
                    ex.Message,
                    ex.Code),

                ConflictException ex => CreateProblem(
                    StatusCodes.Status409Conflict,
                    ErrorMessages.Conflict,
                    ex.Message,
                    ex.Code),

                // تعارض التزامن يجب أن يسبق DbUpdateException لأنه يرث منها.
                DbUpdateConcurrencyException => CreateProblem(
                    StatusCodes.Status409Conflict,
                    ErrorMessages.ConcurrencyConflict,
                    ErrorMessages.ConcurrencyConflict,
                    ErrorCodes.ConcurrencyConflict),

                DbUpdateException ex when ex.IsUniqueConstraintViolation() => CreateProblem(
                    StatusCodes.Status409Conflict,
                    ErrorMessages.Conflict,
                    ErrorMessages.UniqueConstraint,
                    ErrorCodes.UniqueConstraint),

                DbUpdateException => CreateProblem(
                    StatusCodes.Status500InternalServerError,
                    ErrorMessages.DatabaseError,
                    ErrorMessages.DatabaseError,
                    ErrorCodes.DatabaseError),

                ExternalServiceException ex => CreateProblem(
                    StatusCodes.Status503ServiceUnavailable,
                    ErrorMessages.ExternalServiceUnavailable,
                    ex.Message,
                    ex.Code),

                // لا نعرض نص InvalidOperationException لأنه غالبًا تفاصيل داخلية.
                InvalidOperationException => CreateProblem(
                    StatusCodes.Status500InternalServerError,
                    ErrorMessages.InvalidOperation,
                    ErrorMessages.InvalidOperation,
                    ErrorCodes.InvalidOperation),

                // أخطاء قواعد العمل يجب أن تكون 400 وليس 406.
                DomainException ex => CreateProblem(
                    StatusCodes.Status400BadRequest,
                    ErrorMessages.DomainError,
                    ex.Message,
                    ex.Code),

                // بعض الكيانات القديمة ترمي ArgumentException للتحقق من المدخلات.
                ArgumentException => CreateProblem(
                    StatusCodes.Status400BadRequest,
                    ErrorMessages.BadRequest,
                    ErrorMessages.BadRequest,
                    ErrorCodes.BadRequest),

                ForbiddenAccessException ex => CreateProblem(
                    StatusCodes.Status403Forbidden,
                    ErrorMessages.Forbidden,
                    ex.Message,
                    ex.Code),

                UnauthorizedException ex => CreateProblem(
                    StatusCodes.Status401Unauthorized,
                    ErrorMessages.Forbidden,
                    ex.Message,
                    ex.Code),

                TooManyRequestsException ex => CreateProblem(
                    StatusCodes.Status429TooManyRequests,
                    "طلبات كثيرة جدًا",
                    ex.Message,
                    ex.Code),

                _ => CreateProblem(
                    StatusCodes.Status500InternalServerError,
                    ErrorMessages.InternalServerError,
                    ErrorMessages.InternalServerError,
                    ErrorCodes.Unhandled)
            };

            var statusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            problem.Status = statusCode;
            problem.Extensions["correlationId"] = correlationId;

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(
                    exception,
                    "فشل الطلب {Method} {Path} بالحالة {StatusCode} وكود {Code}. CorrelationId: {CorrelationId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    statusCode,
                    problem.Extensions["code"],
                    correlationId);
            }
            else
            {
                logger.LogWarning(
                    exception,
                    "رُفض الطلب {Method} {Path} بالحالة {StatusCode} وكود {Code}. CorrelationId: {CorrelationId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    statusCode,
                    problem.Extensions["code"],
                    correlationId);
            }

            httpContext.Response.StatusCode = statusCode;

            await problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem
            });

            return true;
        }

        private static string ResolveCorrelationId(HttpContext httpContext)
        {
            if (httpContext.Request.Headers.TryGetValue("X-Correlation-ID", out var header) &&
                !string.IsNullOrWhiteSpace(header))
            {
                var value = header.ToString().Trim();
                return value.Length <= 100 ? value : value[..100];
            }

            return httpContext.TraceIdentifier;
        }

        private static ProblemDetails CreateProblem(
            int statusCode,
            string title,
            string detail,
            string code)
        {
            var problem = new ProblemDetails
            {
                Title = title,
                Detail = detail,
                Status = statusCode
            };

            problem.Extensions["code"] = code;
            return problem;
        }

        private static ValidationProblemDetails CreateValidationProblem(ValidationException exception)
        {
            var problem = new ValidationProblemDetails(
                exception.Errors
                    .GroupBy(error => error.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(error => error.ErrorMessage).ToArray()))
            {
                Title = ErrorMessages.ValidationFailed,
                Status = StatusCodes.Status400BadRequest
            };

            problem.Extensions["code"] = ErrorCodes.ValidationFailed;
            return problem;
        }
    }
}
