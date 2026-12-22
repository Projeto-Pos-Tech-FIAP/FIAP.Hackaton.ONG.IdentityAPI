using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityProvider _identityProvider;
    private readonly IIdentityMetrics _metrics;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IIdentityProvider identityProvider, IIdentityMetrics metrics, ILogger<AuthService> logger)
    {
        _identityProvider = identityProvider;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Senha))
            throw new DomainException("Informe e-mail e senha.");

        try
        {
            var tokens = await _identityProvider.AutenticarAsync(request.Email.Trim().ToLowerInvariant(), request.Senha, cancellationToken);
            var resposta = Montar(tokens);
            _metrics.Login("sucesso");
            _logger.LogInformation("Login do usuário {UsuarioId} com roles {Roles}", resposta.Usuario.Id, string.Join(',', resposta.Usuario.Roles));
            return resposta;
        }
        catch (CredenciaisInvalidasException)
        {
            _metrics.Login("credenciais_invalidas");
            throw;
        }
        catch (IdentityProviderException)
        {
            _metrics.Login("erro");
            throw;
        }
    }

    public async Task<TokenResponse> RenovarAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new DomainException("Informe o refresh token.");

        var tokens = await _identityProvider.RenovarAsync(request.RefreshToken, cancellationToken);
        return Montar(tokens);
    }

    private static TokenResponse Montar(TokensIdentidade tokens) => new(
        tokens.AccessToken,
        tokens.RefreshToken,
        tokens.ExpiresIn,
        tokens.RefreshExpiresIn,
        tokens.TokenType,
        AccessTokenReader.LerUsuario(tokens.AccessToken));
}
