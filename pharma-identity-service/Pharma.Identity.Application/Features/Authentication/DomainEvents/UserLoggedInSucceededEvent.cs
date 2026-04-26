using MediatR;

namespace Pharma.Identity.Application.Features.Authentication.DomainEvents;

public record UserLoggedInSucceededEvent(Ulid UserId) : INotification;