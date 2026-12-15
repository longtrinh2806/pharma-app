namespace Pharma.Identity.Application.Features.UserProfile.DTOs;

public class UserProfileDto
{
    public required Ulid UserId { get; set; }
    
    public required string Email { get; set; }
    
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
    
    public bool IsTwoFactorEnabled { get; set; }
}