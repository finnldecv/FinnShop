namespace Shop.Application.Auth;

/// <summary>The raw refresh token handed to the client. Only its hash is stored.</summary>
public record RefreshTokenGrant(string Value, DateTimeOffset ExpiresAt);
