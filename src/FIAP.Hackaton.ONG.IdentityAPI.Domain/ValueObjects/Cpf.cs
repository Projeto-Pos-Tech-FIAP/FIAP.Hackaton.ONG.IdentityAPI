using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;

namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;

public sealed record Cpf
{
    public string Numero { get; }

    private Cpf(string numero)
    {
        Numero = numero;
    }

    public string Formatado => $"{Numero[..3]}.{Numero[3..6]}.{Numero[6..9]}-{Numero[9..]}";

    public string Mascarado => $"***.{Numero[3..6]}.{Numero[6..9]}-**";

    public static Cpf Criar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException("O CPF é obrigatório.");

        var texto = valor.Trim();

        if (texto.Any(c => !char.IsDigit(c) && c is not '.' and not '-'))
            throw new DomainException("O CPF deve conter apenas números, pontos e hífen.");

        var digitos = new string(texto.Where(char.IsDigit).ToArray());

        if (digitos.Length != 11)
            throw new DomainException("O CPF deve ter 11 dígitos.");

        if (texto.Length == 14 && (texto[3] != '.' || texto[7] != '.' || texto[11] != '-'))
            throw new DomainException("O CPF deve estar no formato 000.000.000-00 ou conter apenas os 11 dígitos.");

        if (texto.Length is not 11 and not 14)
            throw new DomainException("O CPF deve estar no formato 000.000.000-00 ou conter apenas os 11 dígitos.");

        if (digitos.Distinct().Count() == 1)
            throw new DomainException("CPF inválido.");

        if (!DigitosVerificadoresValidos(digitos))
            throw new DomainException("CPF inválido: dígitos verificadores não conferem.");

        return new Cpf(digitos);
    }

    public static bool EhValido(string? valor)
    {
        try
        {
            Criar(valor);
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    private static bool DigitosVerificadoresValidos(string digitos)
    {
        var numeros = digitos.Select(c => c - '0').ToArray();
        return numeros[9] == CalcularDigito(numeros, 9) && numeros[10] == CalcularDigito(numeros, 10);
    }

    private static int CalcularDigito(int[] numeros, int tamanho)
    {
        var soma = 0;
        for (var i = 0; i < tamanho; i++)
            soma += numeros[i] * (tamanho + 1 - i);

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    public override string ToString() => Mascarado;
}
