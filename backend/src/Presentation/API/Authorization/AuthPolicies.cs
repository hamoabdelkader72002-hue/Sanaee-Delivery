namespace API.Authorization
{
    public static class AuthPolicies
    {
        public const string AdminOnly = "AdminOnly";
        public const string CustomerOnly = "CustomerOnly";
        public const string ProviderOnly = "ProviderOnly";
        public const string ProviderOrAdmin = "ProviderOrAdmin";
    }
}