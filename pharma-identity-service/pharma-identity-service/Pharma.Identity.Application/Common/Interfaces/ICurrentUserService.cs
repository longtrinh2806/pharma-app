namespace Pharma.Identity.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Ulid UserId { get; }
    
    string? UserEmail { get; }
}