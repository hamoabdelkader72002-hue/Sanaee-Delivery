using MediatR;

namespace API.Services
{
    /// <summary>
    /// يمرر HttpContext.RequestAborted تلقائيًا إلى MediatR عندما لا يمرر
    /// الـ Controller رمز إلغاء صريحًا، مع احترام أي رمز يمرره المستدعي.
    /// </summary>
    public sealed class RequestAbortedSender(
        IMediator mediator,
        IHttpContextAccessor httpContextAccessor) : ISender
    {
        public Task<TResponse> Send<TResponse>(
            IRequest<TResponse> request,
            CancellationToken cancellationToken = default)
            => mediator.Send(request, Resolve(cancellationToken));

        public Task Send<TRequest>(
            TRequest request,
            CancellationToken cancellationToken = default)
            where TRequest : IRequest
            => mediator.Send(request, Resolve(cancellationToken));

        public Task<object?> Send(
            object request,
            CancellationToken cancellationToken = default)
            => mediator.Send(request, Resolve(cancellationToken));

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default)
            => mediator.CreateStream(request, Resolve(cancellationToken));

        public IAsyncEnumerable<object?> CreateStream(
            object request,
            CancellationToken cancellationToken = default)
            => mediator.CreateStream(request, Resolve(cancellationToken));

        private CancellationToken Resolve(CancellationToken cancellationToken)
            => cancellationToken.CanBeCanceled
                ? cancellationToken
                : httpContextAccessor.HttpContext?.RequestAborted ?? cancellationToken;
    }
}
