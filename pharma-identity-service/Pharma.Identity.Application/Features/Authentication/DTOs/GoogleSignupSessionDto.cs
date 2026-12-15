namespace Pharma.Identity.Application.Features.Authentication.DTOs;

public record GoogleSignupSessionDto(string Email, string ExternalId, string? FirstName, string? LastName);