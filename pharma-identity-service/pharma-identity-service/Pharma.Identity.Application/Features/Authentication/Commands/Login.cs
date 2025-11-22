using MediatR;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class Login
{
    public record Command(string Username, string Password) : IRequest<LoginResponse>;
    
    public class Handler : IRequestHandler<Command, LoginResponse>
    {
        public Task<LoginResponse> Handle(Command request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}

public class LoginResponse
{
    public bool IsSuccess { get; set; }

    public string RefreshToken { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;
}