namespace Pharma.Identity.Application.Interfaces;

public interface IHasher
{
    string HashValue(string value);

    bool IsValueValid(string value, string hash);
}