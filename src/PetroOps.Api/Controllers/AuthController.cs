using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;
using PetroOps.Api.Services;

namespace PetroOps.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService service) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var response = await service.LoginAsync(request, ct);

        return response is null
            ? Problem(statusCode: 401, title: "Unauthorized", detail: "Invalid username or password.")
            : response;
    }

    /// <summary>There is no public sign-up: accounts are created by an admin.</summary>
    [HttpPost("users")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<UserResponse>> CreateUser(
        CreateUserRequest request, CancellationToken ct) =>
        StatusCode(201, await service.CreateUserAsync(request, ct));
}
