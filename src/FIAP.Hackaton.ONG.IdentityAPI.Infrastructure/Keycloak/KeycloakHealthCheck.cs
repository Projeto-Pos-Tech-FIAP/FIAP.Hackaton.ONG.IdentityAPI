using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Keycloak;

public sealed class KeycloakHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly KeycloakSettings _settings;

    public KeycloakHealthCheck(IHttpClientFactory httpClientFactory, IOptions<KeycloakSettings> options)
    {
        _httpClientFactory = httpClientFactory;
        _settings = options.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var resposta = await _httpClientFactory
                .CreateClient(KeycloakSettings.HttpClientName)
                .GetAsync($"realms/{_settings.Realm}/.well-known/openid-configuration", cancellationToken);

            return resposta.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"Realm {_settings.Realm} disponível no Keycloak.")
                : new HealthCheckResult(context.Registration.FailureStatus, $"Keycloak respondeu {(int)resposta.StatusCode} para o realm {_settings.Realm}.");
        }
        catch (Exception ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "Keycloak indisponível.", ex);
        }
    }
}
