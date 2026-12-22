using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Services;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;
using FIAP.Hackaton.ONG.IdentityAPI.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FIAP.Hackaton.ONG.IdentityAPI.Tests.Application;

public class DoadorServiceTests
{
    private const string UsuarioId = "6f1c2d3e-0000-4000-8000-000000000001";

    private readonly Mock<IDoadorRepository> _repository = new();
    private readonly Mock<IIdentityProvider> _identity = new();
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly Mock<IIdentityMetrics> _metrics = new();
    private readonly DoadorService _service;

    public DoadorServiceTests()
    {
        _identity
            .Setup(i => i.CriarUsuarioAsync(It.IsAny<NovoUsuarioIdentidade>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UsuarioId);

        _service = new DoadorService(
            _repository.Object,
            _identity.Object,
            _publisher.Object,
            _metrics.Object,
            new FixedTimeProvider(TestTime.Agora),
            NullLogger<DoadorService>.Instance);
    }

    private static CadastrarDoadorRequest Request() => new()
    {
        NomeCompleto = "Maria Aparecida Souza",
        Email = "Maria@Email.com",
        Cpf = "529.982.247-25",
        Senha = "Doar2026"
    };

    [Fact]
    public async Task CadastrarAsync_DadosValidos_DeveCriarNoKeycloakComRoleDoadorGravarNoMongoEPublicarEvento()
    {
        var resposta = await _service.CadastrarAsync(Request(), "corr-1", CancellationToken.None);

        resposta.Id.Should().Be(UsuarioId);
        resposta.Email.Should().Be("maria@email.com");
        resposta.CpfMascarado.Should().Be("***.982.247-**");
        resposta.CadastradoEm.Should().Be(TestTime.Agora);

        _identity.Verify(i => i.CriarUsuarioAsync(
            It.Is<NovoUsuarioIdentidade>(u => u.Email == "maria@email.com" && u.PrimeiroNome == "Maria" && u.Sobrenome == "Aparecida Souza" && u.Senha == "Doar2026"),
            It.IsAny<CancellationToken>()), Times.Once);
        _identity.Verify(i => i.AtribuirRoleAsync(UsuarioId, RolesSistema.Doador, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.AdicionarAsync(It.Is<Doador>(d => d.Id == UsuarioId && d.Cpf.Numero == "52998224725"), It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(
            It.Is<DoadorCadastradoEvent>(e => e.DoadorId == UsuarioId && e.NomeCompleto == "Maria Aparecida Souza" && e.CorrelationId == "corr-1"),
            RoutingKeys.DoadorCadastrado,
            It.IsAny<CancellationToken>()), Times.Once);
        _metrics.Verify(m => m.DoadorCadastrado(), Times.Once);
    }

    [Fact]
    public async Task CadastrarAsync_EmailJaCadastrado_DeveLancarConflictSemCriarUsuario()
    {
        _repository.Setup(r => r.ExisteEmailAsync(It.Is<Email>(e => e.Valor == "maria@email.com"), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var acao = () => _service.CadastrarAsync(Request(), null, CancellationToken.None);

        await acao.Should().ThrowAsync<ConflictException>().WithMessage("*e-mail*");
        _identity.Verify(i => i.CriarUsuarioAsync(It.IsAny<NovoUsuarioIdentidade>(), It.IsAny<CancellationToken>()), Times.Never);
        _metrics.Verify(m => m.CadastroRecusado("email_duplicado"), Times.Once);
    }

    [Fact]
    public async Task CadastrarAsync_CpfJaCadastrado_DeveLancarConflict()
    {
        _repository.Setup(r => r.ExisteCpfAsync(It.IsAny<Cpf>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var acao = () => _service.CadastrarAsync(Request(), null, CancellationToken.None);

        await acao.Should().ThrowAsync<ConflictException>().WithMessage("*CPF*");
    }

    [Theory]
    [InlineData("Maria", "maria@email.com", "529.982.247-25", "Doar2026")]
    [InlineData("Maria Souza", "email-invalido", "529.982.247-25", "Doar2026")]
    [InlineData("Maria Souza", "maria@email.com", "123.456.789-00", "Doar2026")]
    [InlineData("Maria Souza", "maria@email.com", "529.982.247-25", "fraca")]
    public async Task CadastrarAsync_DadosInvalidos_DeveLancarDomainExceptionSemConsultarNada(string nome, string email, string cpf, string senha)
    {
        var acao = () => _service.CadastrarAsync(new CadastrarDoadorRequest { NomeCompleto = nome, Email = email, Cpf = cpf, Senha = senha }, null, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>();
        _repository.VerifyNoOtherCalls();
        _identity.Verify(i => i.CriarUsuarioAsync(It.IsAny<NovoUsuarioIdentidade>(), It.IsAny<CancellationToken>()), Times.Never);
        _metrics.Verify(m => m.CadastroRecusado("dados_invalidos"), Times.Once);
    }

    [Fact]
    public async Task CadastrarAsync_FalhaAoGravarNoMongo_DeveRemoverUsuarioDoKeycloak()
    {
        _repository
            .Setup(r => r.AdicionarAsync(It.IsAny<Doador>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException("Já existe um doador cadastrado com este CPF."));

        var acao = () => _service.CadastrarAsync(Request(), null, CancellationToken.None);

        await acao.Should().ThrowAsync<ConflictException>();
        _identity.Verify(i => i.RemoverUsuarioAsync(UsuarioId, It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CadastrarAsync_FalhaAoAtribuirRole_DeveRemoverUsuarioDoKeycloak()
    {
        _identity
            .Setup(i => i.AtribuirRoleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IdentityProviderException("falhou"));

        var acao = () => _service.CadastrarAsync(Request(), null, CancellationToken.None);

        await acao.Should().ThrowAsync<IdentityProviderException>();
        _identity.Verify(i => i.RemoverUsuarioAsync(UsuarioId, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.AdicionarAsync(It.IsAny<Doador>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CadastrarAsync_FalhaAoPublicarEvento_NaoDeveDesfazerOCadastro()
    {
        _publisher
            .Setup(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EventPublishException("broker fora", new Exception()));

        var resposta = await _service.CadastrarAsync(Request(), null, CancellationToken.None);

        resposta.Id.Should().Be(UsuarioId);
        _identity.Verify(i => i.RemoverUsuarioAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObterPorIdAsync_Inexistente_DeveLancarNotFound()
    {
        var acao = () => _service.ObterPorIdAsync("nao-existe", CancellationToken.None);

        await acao.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(2, 500, 2, 100)]
    public async Task ListarAsync_DeveNormalizarPaginacao(int pagina, int tamanho, int paginaEsperada, int tamanhoEsperado)
    {
        _repository
            .Setup(r => r.ListarAsync(paginaEsperada, tamanhoEsperado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Doador.Restaurar(UsuarioId, "Maria Souza", "maria@email.com", "52998224725", TestTime.Agora)], 1L));

        var resultado = await _service.ListarAsync(pagina, tamanho, CancellationToken.None);

        resultado.Pagina.Should().Be(paginaEsperada);
        resultado.TamanhoPagina.Should().Be(tamanhoEsperado);
        resultado.Total.Should().Be(1);
        resultado.Itens.Single().CpfMascarado.Should().Be("***.982.247-**");
    }
}
