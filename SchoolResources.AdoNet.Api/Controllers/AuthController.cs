using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolResources.AdoNet.Api.Data;
using SchoolResources.AdoNet.Api.Models;

namespace SchoolResources.AdoNet.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(SqlUserRepository users, IConfiguration configuration)
    : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest input, CancellationToken cancellationToken)
    {
        if (input.DateOfBirth is not DateOnly dob ||
            dob > DateOnly.FromDateTime(DateTime.Today))
        {
            return BadRequest(new { message = "Enter a valid date of birth." });
        }

        if (input.Role is not ("Student" or "Teacher"))
        {
            return BadRequest(new { message = "Select Student or Teacher." });
        }

        if (input.Role == "Teacher")
        {
            var expectedCode = configuration["Registration:TeacherCode"];
            if (string.IsNullOrWhiteSpace(expectedCode) ||
                !string.Equals(input.TeacherCode, expectedCode, StringComparison.Ordinal))
            {
                return StatusCode(403, new { message = "Invalid teacher enrollment code." });
            }
        }

        var email = input.Email.Trim().ToLowerInvariant();
        var passwordHash = new PasswordHasher<string>().HashPassword(email, input.Password);

        var registered = await users.RegisterAsync(
            input.Name.Trim(), dob, email, passwordHash, input.Role, cancellationToken);

        return registered
            ? StatusCode(201, new { message = "Account created." })
            : Conflict(new { message = "That email is already registered." });
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(
    [FromBody] LoginRequest input, CancellationToken cancellationToken)
    {
        var email = input.Email.Trim().ToLowerInvariant();
        var account = await users.FindByEmailAsync(email, cancellationToken);

        if (account is not { } user ||
            new PasswordHasher<string>().VerifyHashedPassword(
                email, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var keyText = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Missing Jwt:SigningKey in User Secrets.");
        var signingKey = new SymmetricSecurityKey(Convert.FromBase64String(keyText));

        var token = new JwtSecurityToken(
            issuer: "SchoolResources",
            audience: "SchoolResources.Api",
            claims: new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim("role", user.Role)
            },
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return Ok(new
        {
            token = new JwtSecurityTokenHandler().WriteToken(token),
            role = user.Role
        });
    }
}