using MediatR;
using OrderManagement.Application.Auth.Models;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Common.Interfaces;

namespace OrderManagement.Application.Auth.Commands.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResult>
{
    private readonly IUserAuthenticationService _authenticationService;
    private readonly IJwtTokenGenerator _tokenGenerator;

    public LoginCommandHandler(
        IUserAuthenticationService authenticationService,
        IJwtTokenGenerator tokenGenerator)
    {
        _authenticationService = authenticationService;
        _tokenGenerator = tokenGenerator;
    }

    public Task<AuthResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = _authenticationService.Authenticate(request.Email, request.Password)
            ?? throw new UnauthorizedException("Invalid email or password.");

        return Task.FromResult(_tokenGenerator.GenerateToken(user));
    }
}
