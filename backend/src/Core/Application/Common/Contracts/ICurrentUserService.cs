namespace Application.Common.Contracts
{
    public interface ICurrentUserService
    {
        string? UserId { get; }
        int? ProviderId { get; }
        bool IsAuthenticated { get; }
        bool IsInRole(string role);
        int GetRequiredUserId();
    }
}