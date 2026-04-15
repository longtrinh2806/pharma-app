namespace Pharma.Identity.Application.Features.UserProfile.DTOs;

public class UpdateUserProfileRequest
{
    public required string FirstName { get; set; }

    public required string LastName { get; set; }
}