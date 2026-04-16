namespace Pharma.SharedKernel.Application.Interfaces;

public interface ICurrentUser
{
    Ulid UserId { get; }

    string? UserEmail { get; }
}
