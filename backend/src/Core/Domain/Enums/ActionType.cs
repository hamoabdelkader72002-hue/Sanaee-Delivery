namespace Core.Domain.Enums
{
    public enum ActionType
    {
        DeActivate = 1,
        Activate = 2,
        Delete = 3,
        Restore = 4,
        Canellation = 5,
        CashCollected = 6,
        DisputeResolved = 7,
        AmendmentApproved = 8,
        AmendmentRejected = 9,
        PaymentRefunded = 10,
        PaymentCreated = 11,
        PaymentConfirmed = 12,
        PaymentFailed = 13,
        AdminWalletAdjustment = 14,
        Update = 15,
        DocumentStatusChanged = 16,
        ProviderPenalized = 17,
        ComplaintOpened = 18,
        ComplaintResolved = 19,
        LoginSucceeded = 20,
        LoginFailed = 21,
        TokenRefreshed = 22,
        RefreshTokenReused = 23,
        Logout = 24,
        PasswordChanged = 25,
        PasswordResetRequested = 26,
        PasswordReset = 27,
        AccountLocked = 28,
        SecurityAlert = 29
    }
}
