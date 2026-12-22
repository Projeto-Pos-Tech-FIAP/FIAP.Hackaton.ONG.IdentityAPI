using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Services;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FIAP.Hackaton.ONG.IdentityAPI.Tests.Application;

public class AuthServiceTests
{
    private readonly Mock<IIdentityProvider> _identity = new();
    private readonly Mock<IIdentityMetrics> _metrics = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_identity.Object, _metrics.Object, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task LoginAsync_CredenciaisValidas_DeveRetornarTokensEUsuarioComRolesDoSistema()
    {
        var accessToken = JwtFake.Criar(new
        {
            sub = "u-1",
            name = "Gestor ONG",
            email = "gestor@esperancasolidaria.org",
            roles = new[] { "GestorONG", "offline_access", "default-roles-conexaosolidaria" }
        });
        _identity
            .Setup(i => i.AutenticarAsync("gestor@esperancasolidaria.org", "Senha123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TokensIdentidade(accessToken, "refresh", 300, 1800, "Bearer"));

        var resposta = await _service.LoginAsync(new LoginRequest { Email = " Gestor@EsperancaSolidaria.org ", Senha = "Senha123" }, CancellationToken.None);

        resposta.AccessToken.Should().Be(accessToken);
        resposta.RefreshToken.Should().Be("refresh");
        resposta.ExpiresIn.Should().Be(300);
        resposta.Usuario.Id.Should().Be("u-1");
        resposta.Usuario.Nome.Should().Be("Gestor ONG");
        resposta.Usuario.Roles.Should().Equal(RolesSistema.GestorOng);
        _metrics.Verify(m => m.Login("sucesso"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_CredenciaisInvalidas_DevePropagarERegistrarMetrica()
    {
        _identity
            .Setup(i => i.AutenticarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new CredenciaisInvalidasException("E-mail ou senha inválidos."));

        var acao = () => _service.LoginAsync(new LoginRequest { Email = "a@b.com", Senha = "errada" }, CancellationToken.None);

        await acao.Should().ThrowAsync<CredenciaisInvalidasException>();
        _metrics.Verify(m => m.Login("credenciais_invalidas"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_SemEmailOuSenha_DeveLancarDomainException()
    {
        var acao = () => _service.LoginAsync(new LoginRequest { Email = "", Senha = "" }, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>();
        _identity.VerifyNoOtherCalls();
    }

    [Fact]
    public void AccessTokenReader_SemClaimRoles_DeveUsarRealmAccess()
    {
        var token = JwtFake.Criar(new
        {
            sub = "u-2",
            preferred_username = "doador@email.com",
            realm_access = new { roles = new[] { "Doador", "uma_authorization" } }
        });

        var usuario = AccessTokenReader.LerUsuario(token);

        usuario.Email.Should().Be("doador@email.com");
        usuario.Nome.Should().Be("doador@email.com");
        usuario.Roles.Should().Equal(RolesSistema.Doador);
    }

    [Fact]
    public void AccessTokenReader_TokenMalformado_DeveLancarFormatException()
    {
        var acao = () => AccessTokenReader.LerUsuario("nao-e-jwt");

        acao.Should().Throw<FormatException>();
    }
}
