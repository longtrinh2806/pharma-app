namespace Pharma.Identity.Application;

public static class Constant
{
    public static class QueueNames
    {
        public const string SendOtpMail = "queue:send-otp-mail";
    }

    public static class CacheKeys
    {
        public static string PendingUser(string email) => $"pending-user:{email}";
        public static string RefreshToken(Ulid userId) => $"refresh-token:{userId}";
    }
}