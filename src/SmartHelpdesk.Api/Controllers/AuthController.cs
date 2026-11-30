using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartHelpdesk.Api.Data;

namespace SmartHelpdesk.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(SignInManager<AppUser> signIn, UserManager<AppUser> users, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public object Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions { HttpOnly = false, SameSite = SameSiteMode.Strict, Secure = Request.IsHttps, Path = "/" });
        return new { token = tokens.RequestToken };
    }
    [HttpPost("login"), AllowAnonymous]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user == null) return Problem(statusCode: 401, detail: "Email or password is incorrect.");
        var result = await signIn.PasswordSignInAsync(user, request.Password, false, lockoutOnFailure: true);
        return result.Succeeded ? Ok(new { message = "Signed in" }) : Problem(statusCode: 401, detail: "Email or password is incorrect, or the account is temporarily locked.");
    }
    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return NoContent(); }
    [HttpGet("me"), Authorize]
    public async Task<object> Me()
    {
        var user = (await users.GetUserAsync(User))!;
        return new { user.Id, user.Email, user.TeamId, roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value) };
    }
}
