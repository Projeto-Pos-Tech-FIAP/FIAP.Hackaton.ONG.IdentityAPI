using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Services;

public sealed class DoadorService : IDoadorService
{
    public const int TamanhoPaginaMaximo = 100;

    private readonly IDoadorRepository _repository;
    private readonly IIdentityProvider _identityProvider;
    private readonly IEventPublisher _publisher;
    private readonly IIdentityMetrics _metrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DoadorService> _logger;

    public DoadorService(
        IDoadorRepository repository,
        IIdentityProvider identityProvider,
        IEventPublisher publisher,
        IIdentityMetrics metrics,
        TimeProvider timeProvider,
        ILogger<DoadorService> logger)
    {
        _repository = repository;
        _identityProvider = identityProvider;
        _publisher = publisher;
        _metrics = metrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<DoadorResponse> CadastrarAsync(CadastrarDoadorRequest request, string? correlationId, CancellationToken cancellationToken)
    {
        NomeCompleto nome;
        Email email;
        Cpf cpf;

        try
        {
            nome = NomeCompleto.Criar(request.NomeCompleto);
            email = Email.Criar(request.Email);
            cpf = Cpf.Criar(request.Cpf);
            Senha.Validar(request.Senha);
        }
        catch (DomainException)
        {
            _metrics.CadastroRecusado("dados_invalidos");
            throw;
        }

        if (await _repository.ExisteEmailAsync(email, cancellationToken))
        {
            _metrics.CadastroRecusado("email_duplicado");
            throw new ConflictException("Já existe um doador cadastrado com este e-mail.");
        }

        if (await _repository.ExisteCpfAsync(cpf, cancellationToken))
        {
            _metrics.CadastroRecusado("cpf_duplicado");
            throw new ConflictException("Já existe um doador cadastrado com este CPF.");
        }

        var usuarioId = await _identityProvider.CriarUsuarioAsync(
            new NovoUsuarioIdentidade(email.Valor, nome.PrimeiroNome, nome.Sobrenome, request.Senha),
            cancellationToken);

        Doador doador;
        try
        {
            await _identityProvider.AtribuirRoleAsync(usuarioId, RolesSistema.Doador, cancellationToken);
            doador = Doador.Criar(usuarioId, nome, email, cpf, _timeProvider.GetUtcNow().UtcDateTime);
            await _repository.AdicionarAsync(doador, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cadastro do doador {Email} falhou após criar o usuário {UsuarioId} no Keycloak; desfazendo", email.Valor, usuarioId);
            await CompensarAsync(usuarioId);
            throw;
        }

        await PublicarCadastroAsync(doador, correlationId, cancellationToken);
        _metrics.DoadorCadastrado();

        _logger.LogInformation("Doador {DoadorId} cadastrado com CPF {Cpf}", doador.Id, doador.Cpf.Mascarado);

        return ToResponse(doador);
    }

    public async Task<DoadorResponse> ObterPorIdAsync(string id, CancellationToken cancellationToken)
    {
        var doador = await _repository.ObterPorIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Doador não encontrado.");

        return ToResponse(doador);
    }

    public async Task<PaginaResponse<DoadorResponse>> ListarAsync(int pagina, int tamanhoPagina, CancellationToken cancellationToken)
    {
        var paginaValida = Math.Max(1, pagina);
        var tamanhoValido = Math.Clamp(tamanhoPagina, 1, TamanhoPaginaMaximo);

        var (itens, total) = await _repository.ListarAsync(paginaValida, tamanhoValido, cancellationToken);
        return new PaginaResponse<DoadorResponse>(itens.Select(ToResponse).ToList(), paginaValida, tamanhoValido, total);
    }

    private async Task CompensarAsync(string usuarioId)
    {
        try
        {
            await _identityProvider.RemoverUsuarioAsync(usuarioId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Não foi possível remover o usuário {UsuarioId} do Keycloak durante a compensação", usuarioId);
        }
    }

    private async Task PublicarCadastroAsync(Doador doador, string? correlationId, CancellationToken cancellationToken)
    {
        try
        {
            await _publisher.PublicarAsync(new DoadorCadastradoEvent
            {
                DoadorId = doador.Id,
                NomeCompleto = doador.NomeCompleto.Valor,
                Email = doador.Email.Valor,
                CadastradoEm = doador.CadastradoEm,
                CorrelationId = correlationId
            }, RoutingKeys.DoadorCadastrado, cancellationToken);
        }
        catch (EventPublishException ex)
        {
            _logger.LogError(ex, "Doador {DoadorId} cadastrado, mas DoadorCadastradoEvent não foi publicado", doador.Id);
        }
    }

    private static DoadorResponse ToResponse(Doador doador) => new(
        doador.Id,
        doador.NomeCompleto.Valor,
        doador.Email.Valor,
        doador.Cpf.Mascarado,
        doador.CadastradoEm);
}
