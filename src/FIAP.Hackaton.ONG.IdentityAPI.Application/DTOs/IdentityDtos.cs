using System.ComponentModel.DataAnnotations;

namespace FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;

public sealed record CadastrarDoadorRequest
{
    [Required(ErrorMessage = "O nome completo é obrigatório.")]
    public string NomeCompleto { get; init; } = string.Empty;

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "O CPF é obrigatório.")]
    public string Cpf { get; init; } = string.Empty;

    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Senha { get; init; } = string.Empty;
}

public sealed record DoadorResponse(
    string Id,
    string NomeCompleto,
    string Email,
    string CpfMascarado,
    DateTime CadastradoEm);

public sealed record PaginaResponse<T>(IReadOnlyList<T> Itens, int Pagina, int TamanhoPagina, long Total);

public sealed record LoginRequest
{
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Senha { get; init; } = string.Empty;
}

public sealed record RefreshTokenRequest
{
    [Required(ErrorMessage = "O refresh token é obrigatório.")]
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed record UsuarioTokenResponse(string Id, string Nome, string Email, IReadOnlyList<string> Roles);

public sealed record TokenResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    int RefreshExpiresIn,
    string TokenType,
    UsuarioTokenResponse Usuario);

public sealed record UsuarioAutenticado(string Id, string Nome, string Email);
