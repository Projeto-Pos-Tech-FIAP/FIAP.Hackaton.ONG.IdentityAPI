using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FIAP.Hackaton.ONG.IdentityAPI.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[Produces("application/json")]
[SwaggerTag("Autenticação — emite o JWT (Keycloak) com as roles GestorONG ou Doador")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _service;

    public AuthController(IAuthService service)
    {
        _service = service;
    }

    [HttpPost("login")]
    [SwaggerOperation(
        Summary = "Autentica com e-mail e senha",
        Description = "Retorna o access token JWT (Bearer) emitido pelo Keycloak, o refresh token e os dados do usuário com as roles.")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<TokenResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.LoginAsync(request, cancellationToken));

    [HttpPost("refresh")]
    [SwaggerOperation(Summary = "Renova o access token a partir do refresh token")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.RenovarAsync(request, cancellationToken));
}
