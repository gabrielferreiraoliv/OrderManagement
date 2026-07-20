using NSubstitute;
using OrderManagement.Application.Auth.Commands.Login;
using OrderManagement.Application.Auth.Models;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Common.Interfaces;

namespace OrderManagement.UnitTests.Application;

public class LoginCommandHandlerTests
{
    private readonly IUserAuthenticationService _auth = Substitute.For<IUserAuthenticationService>();
    private readonly IJwtTokenGenerator _tokens = Substitute.For<IJwtTokenGenerator>();

    private LoginCommandHandler CreateSut() => new(_auth, _tokens);

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsToken()
    {
        var user = new AuthenticatedUser(Guid.NewGuid(), "dev@martech.com");
        _auth.Authenticate("dev@martech.com", "Senha@123").Returns(user);
        _tokens.GenerateToken(user).Returns(AuthResult.Bearer("jwt-token", DateTime.UtcNow.AddHours(1)));

        var result = await CreateSut().Handle(new LoginCommand("dev@martech.com", "Senha@123"), CancellationToken.None);

        Assert.Equal("jwt-token", result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);
    }

    [Fact]
    public async Task Handle_InvalidCredentials_ThrowsUnauthorized()
    {
        _auth.Authenticate(Arg.Any<string>(), Arg.Any<string>()).Returns((AuthenticatedUser?)null);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => CreateSut().Handle(new LoginCommand("x@y.com", "wrong"), CancellationToken.None));

        _tokens.DidNotReceive().GenerateToken(Arg.Any<AuthenticatedUser>());
    }
}
