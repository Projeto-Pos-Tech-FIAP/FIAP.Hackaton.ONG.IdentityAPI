using System.Net.Http.Json;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Keycloak;

public sealed class KeycloakAdminTokenProvider : IDisposable
{
    private static readonly TimeSpan MargemExpiracao = TimeSpan.FromSeconds(30);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly KeycloakSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _token;
    private DateTimeOffset _expiraEm;

    public KeycloakAdminTokenProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<KeycloakSettings> options,
        TimeProvider timeProvider)
    {
        _httpClientFactory = httpClientFactory;
        _settings = options.Value;
        _timeProvider = timeProvider;
    }

    public async Task<string> ObterAsync(CancellationToken cancellationToken)
    {
        if (_token is not null && _timeProvider.GetUtcNow() < _expiraEm)
            return _token;

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_token is not null && _timeProvider.GetUtcNow() < _expiraEm)
                return _token;

            var http = _httpClientFactory.CreateClient(KeycloakSettings.HttpClientName);
            using var conteudo = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = _settings.ClientId,
                ["client_secret"] = _settings.ClientSecret
            });

            using var resposta = await http.PostAsync($"realms/{_settings.Realm}/protocol/openid-connect/token", conteudo, cancellationToken);

            if (!resposta.IsSuccessStatusCode)
                throw new IdentityProviderException($"Keycloak recusou as credenciais de serviço do client {_settings.ClientId} ({(int)resposta.StatusCode}).");

            var token = await resposta.Content.ReadFromJsonAsync<KeycloakTokenResponse>(cancellationToken)
                ?? throw new IdentityProviderException("Resposta vazia do Keycloak ao obter token de serviço.");

            _token = token.AccessToken;
            _expiraEm = _timeProvider.GetUtcNow().AddSeconds(token.ExpiresIn) - MargemExpiracao;
            return _token;
        }
        catch (HttpRequestException ex)
        {
            throw new IdentityProviderException("Provedor de identidade indisponível.", ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Invalidar() => _token = null;

    public void Dispose() => _lock.Dispose();
}
