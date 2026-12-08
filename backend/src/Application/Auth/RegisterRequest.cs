namespace Shop.Application.Auth;

public record RegisterRequest(string Email, string Password, string FullName);
