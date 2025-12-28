using Pharma.Identity.Application.Common.Abstractions;

namespace Pharma.Identity.Infrastructure.Services;

public class PasswordHasher : IPasswordHasher
{
    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool IsPasswordValid(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}