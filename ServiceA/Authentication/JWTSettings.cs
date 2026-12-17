using System;

namespace ServiceA.Authentication
{
    public static class JwtSettings
    {
        public const string Issuer = "SCM-4238";
        public const string Audience = "SCM-4238-Clients";

        public static string SecretKey =>
            Environment.GetEnvironmentVariable("JWT_SECRET")
            ?? throw new InvalidOperationException(
                "JWT_SECRET environment variable is not configured.");
    }
}
