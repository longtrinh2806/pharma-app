namespace Pharma.Identity.Application.Common.Abstractions;

public interface IPasswordHasher
{
    string HashPassword(string password);

    bool IsPasswordValid(string password, string hash);
}