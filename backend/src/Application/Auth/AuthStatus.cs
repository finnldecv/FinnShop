namespace Shop.Application.Auth;

public enum AuthStatus
{
    Success,
    InvalidCredentials,
    DuplicateEmail,
    InvalidRefreshToken,
    NotFound,
    WeakPassword,
}
