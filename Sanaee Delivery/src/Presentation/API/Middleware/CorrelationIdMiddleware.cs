using Core.Application.Common.Context;
using Microsoft.Extensions.Logging;

namespace API.Middleware
{
    /// <summary>
    /// يقرأ CorrelationId من الهيدر أو ينشئ واحدًا، ويعيده في الاستجابة،
    /// ويضعه في TraceIdentifier وفي نطاق التسجيل لكل الطلبات.
    /// </summary>
    public sealed class CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        public const string HeaderName = "X-Correlation-ID";

        public async Task InvokeAsync(HttpContext context, CorrelationContext correlationContext)
        {
            var correlationId = ResolveCorrelationId(context);

            correlationContext.CorrelationId = correlationId;
            context.TraceIdentifier = correlationId;
            context.Response.Headers[HeaderName] = correlationId;

            using (logger.BeginScope(new Dictionary<string, object?>
            {
                ["CorrelationId"] = correlationId
            }))
            {
                await next(context);
            }
        }

        private static string ResolveCorrelationId(HttpContext context)
        {
            foreach (var headerName in new[] { HeaderName, "X-Correlation-Id", "X-Request-Id" })
            {
                if (context.Request.Headers.TryGetValue(headerName, out var header) &&
                    !string.IsNullOrWhiteSpace(header))
                {
                    var value = header.ToString().Trim();
                    return value.Length <= 100 ? value : value[..100];
                }
            }

            return context.TraceIdentifier;
        }
    }
}
