using Microsoft.AspNetCore.Mvc;
using QuoteBoosters.Api.Auth;
using QuoteBoosters.Api.Dtos;
using QuoteBoosters.Core.Services;

namespace QuoteBoosters.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(AuthService auth, JwtTokenService tokens) : ApiControllerBase
{
    /// <summary>Crée un compte (avec le solde de départ) et renvoie un jeton JWT.</summary>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = await auth.RegisterAsync(request.Username, request.Password, ct);
        var (token, expiresAt) = tokens.CreateToken(user);
        return Created("/api/me", new AuthResponse(token, expiresAt, user.Id, user.Username));
    }

    /// <summary>Connexion par pseudo + mot de passe.</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await auth.LoginAsync(request.Username, request.Password, ct);
        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Username);
    }
}
