namespace OrderManagement.Application.Auth.Models;

public record AuthResult(string AccessToken, string TokenType, DateTime ExpiresAtUtc)
{
    public static AuthResult Bearer(string token, DateTime expiresAtUtc)
        => new(token, "Bearer", expiresAtUtc);
}
