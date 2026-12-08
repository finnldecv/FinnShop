namespace Shop.Application.Auth;

public record AccessToken(string Value, DateTimeOffset ExpiresAt);
