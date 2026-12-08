using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Tests.Auth;

/// <summary>Test-only endpoints that exercise authentication and the AdminOnly policy. Not part of the API.</summary>
[ApiController]
[Route("api/test")]
public class TestEndpointsController : ControllerBase
{
    [HttpGet("protected")]
    [Authorize]
    public IActionResult Protected() => Ok();

    [HttpGet("admin")]
    [Authorize(Policy = "AdminOnly")]
    public IActionResult Admin() => Ok();
}
