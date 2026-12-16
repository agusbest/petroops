using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PetroOps.Api.Common;
using PetroOps.Api.Data;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;

namespace PetroOps.Api.Services;

public class AuthService(
    AppDbContext db,
    IConfiguration configuration,
    SiteClock clock,
    ILogger<AuthService> logger)
{
    private readonly PasswordHasher<User> _hasher = new();

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username, ct);

        if (user is null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Failed login attempt");
            return null;
        }

        var jwt = configuration.GetSection("Jwt");
        var expiresAt = clock.UtcNow.AddMinutes(jwt.GetValue("ExpirationMinutes", 60));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

        var token = new JwtSecurityToken(
            jwt["Issuer"],
            jwt["Audience"],
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            ],
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new LoginResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt,
            user.Id,
            user.FullName,
            user.Role);
    }

    public async Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken ct)
    {
        if (!Roles.All.Contains(request.Role))
            throw new BusinessRuleException($"Role must be one of: {string.Join(", ", Roles.All)}.");

        var user = new User
        {
            Username = request.Username.Trim().ToLowerInvariant(),
            FullName = request.FullName.Trim(),
            Role = request.Role,
            CreatedAt = clock.UtcNow
        };

        if (await db.Users.AnyAsync(u => u.Username == user.Username, ct))
            throw new ConflictException("Username already exists.");

        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return new UserResponse(user.Id, user.Username, user.FullName, user.Role);
    }
}
