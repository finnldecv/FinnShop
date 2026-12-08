namespace Shop.Application.Auth;

public interface ITokenService
{
    AccessToken CreateAccessToken(UserDto user);

    /// <summary>Creates a random 64-byte refresh token that is valid for the configured lifetime.</summary>
    RefreshTokenGrant CreateRefreshToken();

    string HashRefreshToken(string refreshToken);
}
