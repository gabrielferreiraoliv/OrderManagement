using MediatR;
using OrderManagement.Application.Auth.Models;

namespace OrderManagement.Application.Auth.Commands.Login;

public record LoginCommand(string Email, string Password) : IRequest<AuthResult>;
