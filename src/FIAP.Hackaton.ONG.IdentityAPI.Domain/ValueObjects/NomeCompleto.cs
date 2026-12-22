using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;

namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;

public sealed record NomeCompleto
{
    public const int MaxLength = 150;

    public string Valor { get; }
    public string PrimeiroNome { get; }
    public string Sobrenome { get; }

    private NomeCompleto(string valor, string primeiroNome, string sobrenome)
    {
        Valor = valor;
        PrimeiroNome = primeiroNome;
        Sobrenome = sobrenome;
    }

    public static NomeCompleto Criar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException("O nome completo é obrigatório.");

        var partes = valor.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var normalizado = string.Join(' ', partes);

        if (normalizado.Length > MaxLength)
            throw new DomainException($"O nome completo deve ter no máximo {MaxLength} caracteres.");

        if (partes.Length < 2)
            throw new DomainException("Informe o nome completo (nome e sobrenome).");

        if (partes.Any(p => p.Any(c => !char.IsLetter(c) && c is not '\'' and not '-' and not '.')))
            throw new DomainException("O nome completo deve conter apenas letras.");

        return new NomeCompleto(normalizado, partes[0], string.Join(' ', partes[1..]));
    }

    public override string ToString() => Valor;
}
