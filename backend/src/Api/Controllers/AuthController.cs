using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop.Application.Auth;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    IAuthService auth,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    public const string RefreshCookieName = "refresh_token";
    public const string RateLimitPolicy = "auth";
    private const string RefreshCookiePath = "/api/auth";

    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var validation = await registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return InvalidRequest(validation);
        }

        return ToActionResult(await auth.RegisterAsync(request, cancellationToken));
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var validation = await loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return InvalidRequest(validation);
        }

        return ToActionResult(await auth.LoginAsync(request, cancellationToken));
    }

    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var refreshToken) || string.IsNullOrEmpty(refreshToken))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid refresh token.");
        }

        return ToActionResult(await auth.RefreshAsync(refreshToken, cancellationToken));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshCookieName, out var refreshToken) && !string.IsNullOrEmpty(refreshToken))
        {
            await auth.LogoutAsync(refreshToken, cancellationToken);
        }

        Response.Cookies.Delete(RefreshCookieName, CookieOptions());
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken)
    {
        var subject = User.FindFirstValue("sub");
        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        var user = await auth.GetUserAsync(userId, cancellationToken);
        return user is null ? Unauthorized() : user;
    }

    private IActionResult ToActionResult(AuthResult result)
    {
        switch (result.Status)
        {
            case AuthStatus.Success:
                var session = result.Session!;
                Response.Cookies.Append(RefreshCookieName, session.RefreshToken.Value, CookieOptions(session.RefreshToken.ExpiresAt));
                return Ok(session.Response);

            case AuthStatus.DuplicateEmail:
                return Problem(statusCode: StatusCodes.Status409Conflict, title: result.Message);

            case AuthStatus.WeakPassword:
                return ValidationProblem(new ValidationProblemDetails(
                    new Dictionary<string, string[]> { ["password"] = [result.Message ?? "Password is too weak."] }));

            case AuthStatus.InvalidRefreshToken:
                Response.Cookies.Delete(RefreshCookieName, CookieOptions());
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: result.Message);

            default:
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: result.Message);
        }
    }

    private ActionResult InvalidRequest(ValidationResult validation)
    {
        var errors = validation.Errors
            .GroupBy(e => CamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return ValidationProblem(new ValidationProblemDetails(errors));
    }

    private static string CamelCase(string property) =>
        property.Length == 0 ? property : char.ToLowerInvariant(property[0]) + property[1..];

    private CookieOptions CookieOptions(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = RefreshCookiePath,
        // Optional. Leave unset (host-only cookie) when the web app and API share one origin.
        Domain = configuration["Auth:RefreshCookieDomain"] is { Length: > 0 } domain ? domain : null,
        Expires = expires,
    };
}
