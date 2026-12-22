namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;

public sealed record NovoUsuarioIdentidade(string Email, string PrimeiroNome, string Sobrenome, string Senha);

public sealed record TokensIdentidade(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    int RefreshExpiresIn,
    string TokenType);

public interface IIdentityProvider
{
    Task<string> CriarUsuarioAsync(NovoUsuarioIdentidade usuario, CancellationToken cancellationToken);
    Task AtribuirRoleAsync(string usuarioId, string role, CancellationToken cancellationToken);
    Task RemoverUsuarioAsync(string usuarioId, CancellationToken cancellationToken);
    Task<TokensIdentidade> AutenticarAsync(string email, string senha, CancellationToken cancellationToken);
    Task<TokensIdentidade> RenovarAsync(string refreshToken, CancellationToken cancellationToken);
}
