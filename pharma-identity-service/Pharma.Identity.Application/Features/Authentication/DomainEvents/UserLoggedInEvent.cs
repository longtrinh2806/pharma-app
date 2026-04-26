using MediatR;
using Pharma.Identity.Application.Features.Authentication.DTOs;

namespace Pharma.Identity.Application.Features.Authentication.DomainEvents;

public record UserLoggedInEvent(Ulid UserId, LoginAction LoginAction) : INotification;