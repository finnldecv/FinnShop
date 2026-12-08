namespace Shop.Application.Auth;

public record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);
