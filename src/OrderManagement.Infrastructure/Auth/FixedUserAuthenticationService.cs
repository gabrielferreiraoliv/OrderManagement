using OrderManagement.Application.Auth.Models;
using OrderManagement.Application.Common.Interfaces;

namespace OrderManagement.Infrastructure.Auth;

// Single hard-coded user, as the spec asks. Behind IUserAuthenticationService so a real
// user store can drop in later without touching the Application layer.
public class FixedUserAuthenticationService : IUserAuthenticationService
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string Email = "dev@martech.com";
    private const string Password = "Senha@123";

    public AuthenticatedUser? Authenticate(string email, string password)
    {
        // Constant-time compare so we don't leak anything through timing.
        var emailMatches = FixedTimeEquals(email?.Trim() ?? string.Empty, Email);
        var passwordMatches = FixedTimeEquals(password ?? string.Empty, Password);

        return emailMatches && passwordMatches
            ? new AuthenticatedUser(UserId, Email)
            : null;
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var bytesA = System.Text.Encoding.UTF8.GetBytes(a);
        var bytesB = System.Text.Encoding.UTF8.GetBytes(b);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }
}
