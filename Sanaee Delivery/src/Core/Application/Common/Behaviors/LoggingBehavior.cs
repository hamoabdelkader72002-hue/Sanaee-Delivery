using Application.Common.Contracts;
using Core.Application.Common.Contracts;
using MediatR.Pipeline;
using Microsoft.Extensions.Logging;

namespace Core.Application.Common.Behaviors
{
    /// <summary>
    /// يسجل كل طلب MediatR مع المستخدم وCorrelationId.
    /// أوامر الكتابة تُسجّل Information، والاستعلامات تُسجّل Debug لتقليل الضوضاء.
    /// </summary>
    internal sealed class LoggingBehavior<TRequest>(
        ILogger<TRequest> logger,
        ICurrentUserService currentUserService,
        ICorrelationContext correlationContext) : IRequestPreProcessor<TRequest>
        where TRequest : notnull
    {
        public Task Process(TRequest request, CancellationToken cancellationToken)
        {
            var requestName = typeof(TRequest).Name;
            var userId = currentUserService.UserId ?? "Anonymous";
            var correlationId = string.IsNullOrWhiteSpace(correlationContext.CorrelationId)
                ? "N/A"
                : correlationContext.CorrelationId;

            if (requestName.EndsWith("Command", StringComparison.Ordinal))
            {
                logger.LogInformation(
                    "Processing Command: {RequestName} | UserId: {UserId} | CorrelationId: {CorrelationId} | Data: {@Request}",
                    requestName,
                    userId,
                    correlationId,
                    request);
            }
            else
            {
                logger.LogDebug(
                    "Processing Query: {RequestName} | UserId: {UserId} | CorrelationId: {CorrelationId}",
                    requestName,
                    userId,
                    correlationId);
            }

            return Task.CompletedTask;
        }
    }
}
