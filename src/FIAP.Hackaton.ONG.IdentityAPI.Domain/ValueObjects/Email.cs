using System.Text.RegularExpressions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;

namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;

public sealed partial record Email
{
    public const int MaxLength = 254;

    public string Valor { get; }

    private Email(string valor)
    {
        Valor = valor;
    }

    public static Email Criar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException("O e-mail é obrigatório.");

        var normalizado = valor.Trim().ToLowerInvariant();

        if (normalizado.Length > MaxLength || !Formato().IsMatch(normalizado))
            throw new DomainException("E-mail inválido.");

        return new Email(normalizado);
    }

    public override string ToString() => Valor;

    [GeneratedRegex(@"^[a-z0-9._%+\-]+@[a-z0-9.\-]+\.[a-z]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex Formato();
}
