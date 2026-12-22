using FIAP.Hackaton.ONG.IdentityAPI.Api.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FIAP.Hackaton.ONG.IdentityAPI.Api.Controllers;

[ApiController]
[Route("api/doadores")]
[Produces("application/json")]
[SwaggerTag("Cadastro de doadores")]
public sealed class DoadoresController : ControllerBase
{
    private readonly IDoadorService _service;

    public DoadoresController(IDoadorService service)
    {
        _service = service;
    }

    [HttpPost]
    [AllowAnonymous]
    [SwaggerOperation(
        Summary = "Cadastra um novo doador (público)",
        Description = "Valida o formato e os dígitos do CPF, garante e-mail e CPF únicos no MongoDB e cria o usuário no Keycloak com a role Doador. A senha nunca é gravada pela API: o Keycloak guarda apenas o hash.")]
    [ProducesResponseType<DoadorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DoadorResponse>> Cadastrar([FromBody] CadastrarDoadorRequest request, CancellationToken cancellationToken)
    {
        var doador = await _service.CadastrarAsync(request, HttpContext.ObterCorrelationId(), cancellationToken);
        return CreatedAtAction(nameof(ObterMeuPerfil), null, doador);
    }

    [HttpGet("me")]
    [Authorize(Roles = Roles.Doador)]
    [SwaggerOperation(Summary = "Retorna o perfil do doador logado")]
    [ProducesResponseType<DoadorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DoadorResponse>> ObterMeuPerfil(CancellationToken cancellationToken) =>
        Ok(await _service.ObterPorIdAsync(User.ObterUsuario().Id, cancellationToken));

    [HttpGet]
    [Authorize(Roles = Roles.GestorOng)]
    [SwaggerOperation(Summary = "Lista os doadores cadastrados (GestorONG)", Description = "Paginado; o CPF é sempre retornado mascarado.")]
    [ProducesResponseType<PaginaResponse<DoadorResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaResponse<DoadorResponse>>> Listar(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanhoPagina = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListarAsync(pagina, tamanhoPagina, cancellationToken));
}
