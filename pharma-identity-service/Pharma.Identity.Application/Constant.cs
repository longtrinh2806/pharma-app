namespace Pharma.Identity.Application;

public static class Constant
{
    public static class CacheKeys
    {
        public static string PendingUser(string email) => $"pending-user:{email}";
        public static string RefreshToken(Ulid userId, string jti) => $"refresh-token:{userId}:{jti}";
        public static string TwoFactorSetup(Ulid userId) => $"two-factor-setup:{userId}";
        public static string TwoFactorLoginSession(string token) => $"two-factor-login-session:{token}";
        public static string GoogleSignupSession(string setupToken) => $"google-signup-session:{setupToken}";
    }

    public static class CacheExpiration
    {
        public const int PendingUserMinutes = 5;
        public const int EmailOtpMinutes = 2;
        public const int TwoFactorSetupMinutes = 10;
        public const int TwoFactorLoginSessionMinutes = 5;
        public const int GoogleSignupSessionMinutes = 15;
    }
    
    public const string IdentityDatabaseSchema = "pharma_identity";

    public const string ApplicationName = "PharmaApp";
}