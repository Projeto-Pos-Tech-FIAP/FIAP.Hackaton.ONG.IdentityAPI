using System.Text.Json.Serialization;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Keycloak;

public sealed class KeycloakSettings
{
    public const string SectionName = "Keycloak";
    public const string HttpClientName = "keycloak";

    public string BaseUrl { get; set; } = "http://localhost:8081/";
    public string Realm { get; set; } = "ConexaoSolidaria";
    public string ClientId { get; set; } = "conexao-api";
    public string ClientSecret { get; set; } = string.Empty;
}

public sealed record KeycloakTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("expires_in")] int ExpiresIn,
    [property: JsonPropertyName("refresh_expires_in")] int RefreshExpiresIn,
    [property: JsonPropertyName("token_type")] string TokenType);

public sealed record KeycloakErrorResponse(
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("error_description")] string? ErrorDescription,
    [property: JsonPropertyName("errorMessage")] string? ErrorMessage);
