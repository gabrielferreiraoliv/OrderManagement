using OrderManagement.Application.Auth.Models;

namespace OrderManagement.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    AuthResult GenerateToken(AuthenticatedUser user);
}
