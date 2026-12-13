using System.Security.Claims;
using ECommerce.API.Identity;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController(UserManager<ApplicationUser> users, ITokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(new { errors = created.Errors.Select(error => error.Description) });
        return Ok(ToResponse(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
            return Unauthorized();
        if (!await users.CheckPasswordAsync(user, request.Password)) return Unauthorized();
        return Ok(ToResponse(user));
    }

    [HttpGet("emailexists")]
    public async Task<ActionResult<bool>> EmailExists([FromQuery] string email) =>
        Ok(await users.FindByEmailAsync(email) is not null);

    [Authorize]
    [HttpGet("currentuser")]
    public async Task<ActionResult<UserProfile>> CurrentUser()
    {
        var user = await CurrentUserAsync();
        return user is null ? Unauthorized() : Ok(Profile(user));
    }

    [Authorize]
    [HttpGet("address")]
    public async Task<ActionResult<AddressDto>> GetAddress()
    {
        var user = await CurrentUserAsync();
        return user is null ? Unauthorized() : Ok(Address(user));
    }

    [Authorize]
    [HttpPut("address")]
    public async Task<ActionResult<AddressDto>> UpdateAddress(AddressDto address)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Unauthorized();
        user.AddressLine = address.AddressLine;
        user.City = address.City;
        user.State = address.State;
        user.ZipCode = address.ZipCode;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(error => error.Description) });
        return Ok(Address(user));
    }

    private Task<ApplicationUser?> CurrentUserAsync() =>
        users.FindByIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty);

    private AuthResponse ToResponse(ApplicationUser user) => new(tokens.CreateToken(user), Profile(user));
    private static UserProfile Profile(ApplicationUser user) => new(user.Id, user.Email ?? string.Empty);
    private static AddressDto Address(ApplicationUser user) => new(user.AddressLine, user.City, user.State, user.ZipCode);
}

public sealed record RegisterRequest(string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record AuthResponse(string Token, UserProfile User);
public sealed record UserProfile(string Id, string Email);
public sealed record AddressDto(string? AddressLine, string? City, string? State, string? ZipCode);
