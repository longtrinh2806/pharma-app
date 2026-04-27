namespace Pharma.Identity.Application.Features.Authentication.DTOs;

public record TwoFactorLoginSessionDto(Ulid UserId, string Email);
