using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;
using FluentAssertions;

namespace FIAP.Hackaton.ONG.IdentityAPI.Tests.Domain;

public class ValueObjectsTests
{
    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("52998224725", "52998224725")]
    [InlineData(" 111.444.777-35 ", "11144477735")]
    public void Cpf_ValidoComOuSemMascara_DeveNormalizarParaDigitos(string entrada, string esperado)
    {
        var cpf = Cpf.Criar(entrada);

        cpf.Numero.Should().Be(esperado);
        cpf.Formatado.Should().MatchRegex(@"^\d{3}\.\d{3}\.\d{3}-\d{2}$");
    }

    [Theory]
    [InlineData("529.982.247-24")]
    [InlineData("52998224715")]
    [InlineData("111.111.111-11")]
    [InlineData("00000000000")]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    [InlineData("529-982-247.25")]
    [InlineData("529.982.24725")]
    [InlineData("529.982.247-2a")]
    [InlineData("")]
    [InlineData(null)]
    public void Cpf_ComFormatoOuDigitosInvalidos_DeveLancarDomainException(string? entrada)
    {
        var acao = () => Cpf.Criar(entrada);

        acao.Should().Throw<DomainException>();
        Cpf.EhValido(entrada).Should().BeFalse();
    }

    [Fact]
    public void Cpf_Mascarado_NaoDeveExporOsTresPrimeirosNemOsDigitosVerificadores()
    {
        Cpf.Criar("529.982.247-25").Mascarado.Should().Be("***.982.247-**");
    }

    [Theory]
    [InlineData("Maria@Email.COM ", "maria@email.com")]
    [InlineData("joao.silva+ong@empresa.com.br", "joao.silva+ong@empresa.com.br")]
    public void Email_Valido_DeveSerNormalizadoEmMinusculas(string entrada, string esperado)
    {
        Email.Criar(entrada).Valor.Should().Be(esperado);
    }

    [Theory]
    [InlineData("sem-arroba.com")]
    [InlineData("a@b")]
    [InlineData("a b@c.com")]
    [InlineData("")]
    public void Email_Invalido_DeveLancarDomainException(string entrada)
    {
        var acao = () => Email.Criar(entrada);

        acao.Should().Throw<DomainException>();
    }

    [Fact]
    public void NomeCompleto_DeveSepararPrimeiroNomeESobrenome()
    {
        var nome = NomeCompleto.Criar("  Ana   Clara  de Souza ");

        nome.Valor.Should().Be("Ana Clara de Souza");
        nome.PrimeiroNome.Should().Be("Ana");
        nome.Sobrenome.Should().Be("Clara de Souza");
    }

    [Theory]
    [InlineData("Ana")]
    [InlineData("Ana 123")]
    [InlineData("")]
    public void NomeCompleto_SemSobrenomeOuComNumeros_DeveLancarDomainException(string entrada)
    {
        var acao = () => NomeCompleto.Criar(entrada);

        acao.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("Senha123")]
    [InlineData("doar2026!")]
    public void Senha_Valida_NaoDeveLancar(string senha)
    {
        var acao = () => Senha.Validar(senha);

        acao.Should().NotThrow();
    }

    [Theory]
    [InlineData("curta1")]
    [InlineData("somenteletras")]
    [InlineData("12345678")]
    [InlineData("com espaco 1")]
    [InlineData("")]
    public void Senha_Invalida_DeveLancarDomainException(string senha)
    {
        var acao = () => Senha.Validar(senha);

        acao.Should().Throw<DomainException>();
    }
}
