using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Contracts;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController, EnableRateLimiting("auth")]
[Route("api/auth")]
public sealed class AuthController(
    RoshanDbContext db,
    IPasswordHasher<Customer> passwordHasher,
    ITokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Customers.AnyAsync(x => x.Email == email, ct))
            return Conflict(new { message = "این ایمیل قبلاً ثبت شده است." });

        var customer = new Customer { FullName = request.FullName.Trim(), Email = email, Role = "Customer" };
        customer.PasswordHash = passwordHasher.HashPassword(customer, request.Password);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        var token = tokenService.Create(customer);
        return StatusCode(StatusCodes.Status201Created,
            new AuthResponse(token.Token, token.ExpiresAtUtc, new UserDto(customer.Id, customer.FullName, customer.Email, customer.Role)));
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var customer = await db.Customers.SingleOrDefaultAsync(x => x.Email == email, ct);
        if (customer is null || passwordHasher.VerifyHashedPassword(customer, customer.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "ایمیل یا گذرواژه صحیح نیست." });

        var token = tokenService.Create(customer);
        return Ok(new AuthResponse(token.Token, token.ExpiresAtUtc, new UserDto(customer.Id, customer.FullName, customer.Email, customer.Role)));
    }
}
