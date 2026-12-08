namespace Shop.Application.Auth;

/// <summary>Outcome of a sign-in style operation; <see cref="Session"/> is set only on success.</summary>
public record AuthResult(AuthStatus Status, AuthSession? Session = null, string? Message = null)
{
    public bool Succeeded => Status == AuthStatus.Success;
}

public record AuthSession(AuthResponse Response, RefreshTokenGrant RefreshToken);
