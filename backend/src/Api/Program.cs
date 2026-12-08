using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Controllers;
using Shop.Application;
using Shop.Infrastructure;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;

const string AdminOnlyPolicy = "AdminOnly";
const string FrontendCorsPolicy = "Frontend";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
            });
    });

builder.Services.PostConfigure<FileStorageOptions>(options =>
    options.RootPath = Path.GetFullPath(options.RootPath, builder.Environment.ContentRootPath));

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Read lazily so configuration added by the host is included. Development.json lists the Vite dev
// server; every other environment must name its origins.
static string[] ReadAllowedOrigins(IConfiguration configuration) =>
    (configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .ToArray();

builder.Services.AddCors();
builder.Services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(ReadAllowedOrigins(configuration))
        .AllowCredentials()
        .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
        .WithHeaders("Content-Type", "Accept", "Authorization")));

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AdminOnlyPolicy, policy => policy.RequireRole("Admin"));

// Behind a reverse proxy the API sees the proxy's address, which would put every visitor in one rate-limit
// bucket. Turn this on only when the API is reachable through the proxy alone.
if (builder.Configuration.GetValue<bool>("ForwardedHeaders:Enabled"))
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue("RateLimiting:AuthPermitLimit", 10),
            Window = TimeSpan.FromSeconds(context.RequestServices.GetRequiredService<IConfiguration>().GetValue("RateLimiting:AuthWindowSeconds", 60)),
            QueueLimit = 0,
        }));
});

var app = builder.Build();

// Checked after Build so configuration added by the host (such as test overrides) is included.
if (app.Environment.IsProduction() && ReadAllowedOrigins(app.Configuration).Length == 0)
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins is not set. Set it to the public origin of the web app, " +
        "for example Cors__AllowedOrigins__0=https://shop.example.com.");
}

if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is not set. Set it with user secrets or the ConnectionStrings__Default environment variable.");
}

if (app.Configuration.GetValue<bool>("ForwardedHeaders:Enabled"))
{
    app.UseForwardedHeaders();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
    var problem = new ProblemDetails
    {
        Status = StatusCodes.Status500InternalServerError,
        Title = "An unexpected error occurred.",
    };

    if (env.IsDevelopment())
    {
        problem.Detail = context.Features.Get<IExceptionHandlerFeature>()?.Error.ToString();
    }

    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
}));

app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
}

app.UseHttpsRedirection();

var uploadsRoot = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<FileStorageOptions>>().Value.RootPath;
Directory.CreateDirectory(uploadsRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = FileStorageOptions.RequestPath,
    // File names are generated and never reused, so they can be cached for a year.
    OnPrepareResponse = context =>
        context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable",
});
app.UseCors(FrontendCorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
