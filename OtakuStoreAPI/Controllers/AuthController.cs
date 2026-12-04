using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using OtakuStoreAPI.DTO_s;
using OtakuStoreAPI.DTO_s.Auth;
using OtakuStoreAPI.Features.Auth.Commands;
using OtakuStoreAPI.Models;
using OtakuStoreAPI.Services.AuthServices;

namespace OtakuStoreAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly IMediator _mediator;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        ITokenService tokenService,
        IMediator mediator,
        IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _mediator = mediator;
        _environment = environment;
    }

    [HttpPost("register", Name = "RegisterV1")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthUserDto>> Register(
        [FromBody] RegisterDto request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new RegisterCMD(request), cancellationToken);

        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Description).ToArray());

            return BadRequest(new ValidationProblemDetails(errors)
            {
                Title = "Не вдалося створити обліковий запис",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Problem(
                title: "Не вдалося завантажити створений обліковий запис",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        var token = await _tokenService.CreateAccessTokenAsync(user, cancellationToken);
        SetAccessTokenCookie(token);

        return StatusCode(StatusCodes.Status201Created, ToAuthUserDto(user));
    }

    [HttpPost("login", Name = "LoginV1")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Невірний email або пароль",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = result.IsLockedOut
                    ? "Акаунт тимчасово заблоковано"
                    : "Невірний email або пароль",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var token = await _tokenService.CreateAccessTokenAsync(user, cancellationToken);
        SetAccessTokenCookie(token);

        return Ok(ToAuthUserDto(user));
    }

    [HttpGet("me", Name = "GetCurrentUserV1")]
    [Authorize]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserDto>> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                     ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? Unauthorized() : Ok(ToAuthUserDto(user));
    }

    [HttpPost("logout", Name = "LogoutV1")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(AuthCookieDefaults.AccessTokenName, new CookieOptions
        {
            HttpOnly = true,
            Secure = UseSecureCookies,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        return NoContent();
    }

    private bool UseSecureCookies => !_environment.IsDevelopment() || Request.IsHttps;

    private void SetAccessTokenCookie(AccessTokenResult token)
    {
        Response.Cookies.Append(AuthCookieDefaults.AccessTokenName, token.Token, new CookieOptions
        {
            HttpOnly = true,
            Secure = UseSecureCookies,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true,
            Expires = new DateTimeOffset(token.ExpiresAtUtc, TimeSpan.Zero)
        });
    }

    private static AuthUserDto ToAuthUserDto(AppUser user) => new(
        user.Id,
        user.Email ?? string.Empty,
        user.UserName ?? string.Empty,
        user.Address);
}
