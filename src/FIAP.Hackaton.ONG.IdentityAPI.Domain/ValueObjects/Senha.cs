using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;

namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;

public static class Senha
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    public static void Validar(string? senha)
    {
        if (string.IsNullOrEmpty(senha))
            throw new DomainException("A senha é obrigatória.");

        if (senha.Length < MinLength || senha.Length > MaxLength)
            throw new DomainException($"A senha deve ter entre {MinLength} e {MaxLength} caracteres.");

        if (!senha.Any(char.IsLetter) || !senha.Any(char.IsDigit))
            throw new DomainException("A senha deve conter letras e números.");

        if (senha.Any(char.IsWhiteSpace))
            throw new DomainException("A senha não pode conter espaços.");
    }
}
