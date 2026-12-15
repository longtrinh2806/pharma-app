namespace Pharma.Identity.Application.Services;

public interface IHasher
{
    string HashValue(string value);

    bool IsValueValid(string value, string hash);
}