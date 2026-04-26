using System.ComponentModel.DataAnnotations.Schema;
using Pharma.SharedKernel.Domain;

namespace Pharma.Identity.Domain.Entities;

public class User : AuditableEntity
{
    public required Ulid UserId { get; set; }

    public required string Email { get; set; }

    public required string Password { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public bool IsTwoFactorEnabled { get; set; }

    public string? TotpSecretEncrypted { get; set; }

    [Column(TypeName = "jsonb")]
    public string? HashedBackupCodes { get; set; }

    public bool IsAccountLocked { get; set; }

    public int LoginFailedAttempt { get; set; }

    private const int MaxLoginAttempts = 5;

    public int RemainingLoginAttempts => Math.Max(0, MaxLoginAttempts - LoginFailedAttempt);

    public void RecordFailedAttempt()
    {
        LoginFailedAttempt++;

        if (LoginFailedAttempt >= MaxLoginAttempts)
        {
            IsAccountLocked = true;
        }
    }

    public void RecordSuccessfulLogin() => LoginFailedAttempt = 0;
}