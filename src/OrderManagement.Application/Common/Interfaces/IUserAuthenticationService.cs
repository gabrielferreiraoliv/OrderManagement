using OrderManagement.Application.Auth.Models;

namespace OrderManagement.Application.Common.Interfaces;

public interface IUserAuthenticationService
{
    // Returns the user, or null when the credentials don't match.
    AuthenticatedUser? Authenticate(string email, string password);
}
