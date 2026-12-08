using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Auth;
using Shop.Infrastructure.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Auth;

public class AuthService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    ITokenService tokens,
    TimeProvider clock) : IAuthService
{
    private const string CustomerRole = DbSeeder.CustomerRole;
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return new AuthResult(AuthStatus.DuplicateEmail, Message: "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
        };

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            // A parallel registration with the same email can pass the check above.
            return created.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName))
                ? new AuthResult(AuthStatus.DuplicateEmail, Message: "An account with this email already exists.")
                : new AuthResult(AuthStatus.WeakPassword, Message: string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        // Registration always grants Customer; nothing in the request can choose a role.
        if (!await roleManager.RoleExistsAsync(CustomerRole))
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(CustomerRole));
        }

        await userManager.AddToRoleAsync(user, CustomerRole);

        return await StartSessionAsync(user, cancellationToken);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var failure = new AuthResult(AuthStatus.InvalidCredentials, Message: InvalidCredentialsMessage);

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return failure;
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            return failure;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return await StartSessionAsync(user, cancellationToken);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var failure = new AuthResult(AuthStatus.InvalidRefreshToken, Message: "Invalid refresh token.");
        var now = clock.GetUtcNow();

        var hash = tokens.HashRefreshToken(refreshToken);
        var stored = await db.RefreshTokens.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null)
        {
            return failure;
        }

        if (stored.RevokedAt is not null)
        {
            await RevokeAllActiveAsync(stored.UserId, now, cancellationToken);
            return failure;
        }

        if (stored.ExpiresAt <= now)
        {
            return failure;
        }

        // Conditional update: only one concurrent request can win the rotation.
        var revoked = await db.RefreshTokens
            .Where(t => t.Id == stored.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
        if (revoked == 0)
        {
            await RevokeAllActiveAsync(stored.UserId, now, cancellationToken);
            return failure;
        }

        var user = await userManager.FindByIdAsync(stored.UserId.ToString());
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return failure;
        }

        return await StartSessionAsync(user, cancellationToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = tokens.HashRefreshToken(refreshToken);
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    public async Task<UserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : await ToDtoAsync(user);
    }

    private async Task<AuthResult> StartSessionAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var dto = await ToDtoAsync(user);
        var accessToken = tokens.CreateAccessToken(dto);
        var refreshToken = tokens.CreateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.HashRefreshToken(refreshToken.Value),
            CreatedAt = clock.GetUtcNow(),
            ExpiresAt = refreshToken.ExpiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);

        var response = new AuthResponse(accessToken.Value, accessToken.ExpiresAt, dto);
        return new AuthResult(AuthStatus.Success, new AuthSession(response, refreshToken));
    }

    private async Task<UserDto> ToDtoAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UserDto(user.Id, user.Email!, user.FullName, roles.ToList());
    }

    private Task<int> RevokeAllActiveAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
}
