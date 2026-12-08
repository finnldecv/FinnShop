using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Auth;
using Shop.Infrastructure.Identity;

namespace Shop.Api.Tests.Auth;

[Collection(ApiCollection.Name)]
public class AuthEndpointTests(ApiFixture factory)
{
    private const string Password = "Correct-horse-9";

    // Cookies are handled by hand so tests can replay an old refresh token.
    private readonly HttpClient _client = CreateClient(factory);

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.test";

    private static RegisterRequest NewRegistration(string? email = null) =>
        new(email ?? NewEmail(), Password, "Test User");

    private static string? RefreshCookieValue(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Where(v => v.StartsWith("refresh_token=")).Select(v => v.Split(';')[0]["refresh_token=".Length..]).FirstOrDefault()
            : null;

    private async Task<(AuthResponse Body, string RefreshToken)> RegisterAsync(string? email = null)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration(email));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>() ?? throw new InvalidOperationException(),
            RefreshCookieValue(response)!);
    }

    private Task<HttpResponseMessage> SendWithCookieAsync(string path, string? refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (refreshToken is not null)
        {
            request.Headers.Add("Cookie", $"refresh_token={refreshToken}");
        }

        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> GetWithBearerAsync(string path, string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return _client.SendAsync(request);
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsTokenUserAndRefreshCookie()
    {
        var email = NewEmail();

        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration(email));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.ExpiresAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMinutes(15), TimeSpan.FromMinutes(1));
        body.User.Email.Should().Be(email);
        body.User.Roles.Should().Equal("Customer");

        var cookie = response.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("refresh_token="));
        cookie.ToLowerInvariant().Should().Contain("httponly").And.Contain("secure")
            .And.Contain("samesite=lax").And.Contain("path=/api/auth");
    }

    [Fact]
    public async Task Register_RoleInRequestBody_StillCreatesCustomer()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { email = NewEmail(), password = Password, fullName = "Sneaky", roles = new[] { "Admin" }, role = "Admin" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        body!.User.Roles.Should().Equal("Customer");
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration(email.ToUpperInvariant()));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("nodigitsinthispassword")]
    [InlineData("1234567890123")]
    public async Task Register_WeakPassword_ReturnsBadRequest(string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(NewEmail(), password, "Test User"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_InvalidEmail_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("not-an-email", Password, "Test User"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenAndMeReturnsCustomer()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        RefreshCookieValue(response).Should().NotBeNullOrEmpty();
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();

        var me = await GetWithBearerAsync("/api/auth/me", body!.AccessToken);

        me.StatusCode.Should().Be(HttpStatusCode.OK);
        var user = await me.Content.ReadFromJsonAsync<UserDto>();
        user!.Email.Should().Be(email);
        user.FullName.Should().Be("Test User");
        user.Roles.Should().Equal("Customer");
    }

    [Fact]
    public async Task Login_WrongPasswordOrUnknownEmail_ReturnsSameGenericUnauthorized()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var wrongPassword = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Wrong-password-1"));
        var unknownEmail = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(NewEmail(), Password));

        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknownEmail.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var wrongBody = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var unknownBody = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        wrongBody!.Title.Should().Be("Invalid email or password.").And.Be(unknownBody!.Title);
    }

    [Fact]
    public async Task Login_EmptyBody_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("", ""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/test/protected");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithToken_ReturnsOk()
    {
        var (body, _) = await RegisterAsync();

        var response = await GetWithBearerAsync("/api/test/protected", body.AccessToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTamperedToken_ReturnsUnauthorized()
    {
        var (body, _) = await RegisterAsync();

        var response = await GetWithBearerAsync("/api/test/protected", body.AccessToken + "x");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_AsCustomer_ReturnsForbidden()
    {
        var (body, _) = await RegisterAsync();

        var response = await GetWithBearerAsync("/api/test/admin", body.AccessToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_AsAdmin_ReturnsOk()
    {
        var email = NewEmail();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            if (!await roles.RoleExistsAsync("Admin"))
            {
                await roles.CreateAsync(new IdentityRole<Guid>("Admin"));
            }

            var admin = new ApplicationUser { UserName = email, Email = email, FullName = "Admin" };
            (await users.CreateAsync(admin, Password)).Succeeded.Should().BeTrue();
            await users.AddToRoleAsync(admin, "Admin");
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        var body = await login.Content.ReadFromJsonAsync<AuthResponse>();

        var response = await GetWithBearerAsync("/api/test/admin", body!.AccessToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ValidCookie_RotatesRefreshTokenAndReturnsNewAccessToken()
    {
        var (_, refreshToken) = await RegisterAsync();

        var response = await SendWithCookieAsync("/api/auth/refresh", refreshToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = RefreshCookieValue(response);
        rotated.Should().NotBeNullOrEmpty().And.NotBe(refreshToken);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        (await GetWithBearerAsync("/api/auth/me", body!.AccessToken)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SendWithCookieAsync("/api/auth/refresh", rotated)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ReusedOldToken_FailsAndRevokesActiveTokens()
    {
        var (_, original) = await RegisterAsync();
        var rotated = RefreshCookieValue(await SendWithCookieAsync("/api/auth/refresh", original))!;

        var reuse = await SendWithCookieAsync("/api/auth/refresh", original);
        var afterReuse = await SendWithCookieAsync("/api/auth/refresh", rotated);

        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        afterReuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_ReturnsUnauthorized()
    {
        var response = await SendWithCookieAsync("/api/auth/refresh", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_UnknownToken_ReturnsUnauthorized()
    {
        var response = await SendWithCookieAsync("/api/auth/refresh", "not-a-real-token");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_ValidCookie_InvalidatesRefreshTokenAndClearsCookie()
    {
        var (_, refreshToken) = await RegisterAsync();

        var logout = await SendWithCookieAsync("/api/auth/logout", refreshToken);
        var refresh = await SendWithCookieAsync("/api/auth/refresh", refreshToken);

        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        logout.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("refresh_token="))
            .ToLowerInvariant().Should().Contain("expires=");
        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_TooManyRequests_ReturnsTooManyRequests()
    {
        using var limited = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:AuthPermitLimit"] = "2" })));
        var client = CreateClient(limited);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(NewEmail(), Password));
            statuses.Add(response.StatusCode);
        }

        statuses.Should().Equal(HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests);
    }
}
