using System.Reflection;
using System.Security.Claims;
using FIAP.Hackaton.ONG.IdentityAPI.Api.Controllers;
using FIAP.Hackaton.ONG.IdentityAPI.Api.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace FIAP.Hackaton.ONG.IdentityAPI.Tests.Api;

public class ControllersTests
{
    [Fact]
    public async Task DoadoresController_Post_DeveSerPublicoEResponder201()
    {
        var service = new Mock<IDoadorService>();
        var criado = new DoadorResponse("id-1", "Maria Souza", "maria@email.com", "***.982.247-**", DateTime.UtcNow);
        service.Setup(s => s.CadastrarAsync(It.IsAny<CadastrarDoadorRequest>(), It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(criado);
        var controller = new DoadoresController(service.Object) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

        var resultado = await controller.Cadastrar(new CadastrarDoadorRequest(), CancellationToken.None);

        resultado.Result.Should().BeOfType<CreatedAtActionResult>().Which.Value.Should().Be(criado);
        typeof(DoadoresController).GetMethod(nameof(DoadoresController.Cadastrar))!
            .GetCustomAttribute<AllowAnonymousAttribute>().Should().NotBeNull();
    }

    [Fact]
    public async Task DoadoresController_Me_DeveUsarOSubDoToken()
    {
        var service = new Mock<IDoadorService>();
        service.Setup(s => s.ObterPorIdAsync("sub-99", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DoadorResponse("sub-99", "Ana Lima", "ana@email.com", "***", DateTime.UtcNow));
        var usuario = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "sub-99"), new Claim("email", "ana@email.com")], "Bearer"));
        var controller = new DoadoresController(service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = usuario } }
        };

        var resultado = await controller.ObterMeuPerfil(CancellationToken.None);

        resultado.Result.Should().BeOfType<OkObjectResult>();
        service.Verify(s => s.ObterPorIdAsync("sub-99", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(nameof(DoadoresController.ObterMeuPerfil), Roles.Doador)]
    [InlineData(nameof(DoadoresController.Listar), Roles.GestorOng)]
    public void DoadoresController_EndpointsProtegidos_DevemExigirRole(string metodo, string role)
    {
        typeof(DoadoresController).GetMethod(metodo)!.GetCustomAttribute<AuthorizeAttribute>()!.Roles.Should().Be(role);
    }

    [Fact]
    public void AuthController_DeveSerPublico()
    {
        typeof(AuthController).GetCustomAttribute<AllowAnonymousAttribute>().Should().NotBeNull();
    }
}
