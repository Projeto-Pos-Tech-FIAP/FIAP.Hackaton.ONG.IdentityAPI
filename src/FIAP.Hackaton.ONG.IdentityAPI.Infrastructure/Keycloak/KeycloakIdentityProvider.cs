using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Keycloak;

public sealed class KeycloakIdentityProvider : IIdentityProvider
{
    private static readonly ConcurrentDictionary<string, JsonElement> RolesEmCache = new(StringComparer.Ordinal);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly KeycloakAdminTokenProvider _adminToken;
    private readonly KeycloakSettings _settings;
    private readonly ILogger<KeycloakIdentityProvider> _logger;

    public KeycloakIdentityProvider(
        IHttpClientFactory httpClientFactory,
        KeycloakAdminTokenProvider adminToken,
        IOptions<KeycloakSettings> options,
        ILogger<KeycloakIdentityProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _adminToken = adminToken;
        _settings = options.Value;
        _logger = logger;
    }

    private string AdminRealm => $"admin/realms/{_settings.Realm}";

    private string TokenEndpoint => $"realms/{_settings.Realm}/protocol/openid-connect/token";

    public async Task<string> CriarUsuarioAsync(NovoUsuarioIdentidade usuario, CancellationToken cancellationToken)
    {
        var corpo = new
        {
            username = usuario.Email,
            email = usuario.Email,
            firstName = usuario.PrimeiroNome,
            lastName = usuario.Sobrenome,
            enabled = true,
            emailVerified = true,
            credentials = new[] { new { type = "password", value = usuario.Senha, temporary = false } }
        };

        using var resposta = await EnviarComoAdminAsync(HttpMethod.Post, $"{AdminRealm}/users", corpo, cancellationToken);

        if (resposta.StatusCode == HttpStatusCode.Conflict)
            throw new ConflictException("Já existe um doador cadastrado com este e-mail.");

        if (resposta.StatusCode == HttpStatusCode.BadRequest)
            throw new DomainException($"Cadastro recusado pelo provedor de identidade: {await LerErroAsync(resposta, cancellationToken)}");

        await GarantirSucessoAsync(resposta, "criar usuário", cancellationToken);

        var id = resposta.Headers.Location?.Segments.LastOrDefault()?.Trim('/');
        if (string.IsNullOrWhiteSpace(id))
            throw new IdentityProviderException("Keycloak criou o usuário mas não retornou o identificador.");

        return id;
    }

    public async Task AtribuirRoleAsync(string usuarioId, string role, CancellationToken cancellationToken)
    {
        var representacao = await ObterRoleAsync(role, cancellationToken);

        using var resposta = await EnviarComoAdminAsync(
            HttpMethod.Post,
            $"{AdminRealm}/users/{usuarioId}/role-mappings/realm",
            new[] { representacao },
            cancellationToken);

        await GarantirSucessoAsync(resposta, $"atribuir a role {role}", cancellationToken);
    }

    public async Task RemoverUsuarioAsync(string usuarioId, CancellationToken cancellationToken)
    {
        using var resposta = await EnviarComoAdminAsync(HttpMethod.Delete, $"{AdminRealm}/users/{usuarioId}", null, cancellationToken);

        if (resposta.StatusCode != HttpStatusCode.NotFound)
            await GarantirSucessoAsync(resposta, "remover usuário", cancellationToken);
    }

    public Task<TokensIdentidade> AutenticarAsync(string email, string senha, CancellationToken cancellationToken) =>
        SolicitarTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = _settings.ClientId,
            ["client_secret"] = _settings.ClientSecret,
            ["username"] = email,
            ["password"] = senha,
            ["scope"] = "openid profile email"
        }, "E-mail ou senha inválidos.", cancellationToken);

    public Task<TokensIdentidade> RenovarAsync(string refreshToken, CancellationToken cancellationToken) =>
        SolicitarTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = _settings.ClientId,
            ["client_secret"] = _settings.ClientSecret,
            ["refresh_token"] = refreshToken
        }, "Sessão expirada. Faça login novamente.", cancellationToken);

    private async Task<TokensIdentidade> SolicitarTokenAsync(
        Dictionary<string, string> parametros,
        string mensagemCredencialInvalida,
        CancellationToken cancellationToken)
    {
        using var conteudo = new FormUrlEncodedContent(parametros);
        using var resposta = await EnviarAsync(new HttpRequestMessage(HttpMethod.Post, TokenEndpoint) { Content = conteudo }, cancellationToken);

        if (resposta.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
        {
            var erro = await LerErroAsync(resposta, cancellationToken);
            _logger.LogInformation("Keycloak recusou a emissão de token: {Erro}", erro);
            throw new CredenciaisInvalidasException(mensagemCredencialInvalida);
        }

        await GarantirSucessoAsync(resposta, "emitir token", cancellationToken);

        var token = await resposta.Content.ReadFromJsonAsync<KeycloakTokenResponse>(cancellationToken)
            ?? throw new IdentityProviderException("Resposta vazia do Keycloak ao emitir token.");

        return new TokensIdentidade(token.AccessToken, token.RefreshToken ?? string.Empty, token.ExpiresIn, token.RefreshExpiresIn, token.TokenType);
    }

    private async Task<JsonElement> ObterRoleAsync(string role, CancellationToken cancellationToken)
    {
        if (RolesEmCache.TryGetValue(role, out var emCache))
            return emCache;

        using var resposta = await EnviarComoAdminAsync(HttpMethod.Get, $"{AdminRealm}/roles/{Uri.EscapeDataString(role)}", null, cancellationToken);
        await GarantirSucessoAsync(resposta, $"consultar a role {role}", cancellationToken);

        var representacao = await resposta.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        RolesEmCache[role] = representacao;
        return representacao;
    }

    private async Task<HttpResponseMessage> EnviarComoAdminAsync(HttpMethod metodo, string caminho, object? corpo, CancellationToken cancellationToken)
    {
        var resposta = await EnviarAsync(await MontarRequisicaoAdminAsync(metodo, caminho, corpo, cancellationToken), cancellationToken);
        if (resposta.StatusCode != HttpStatusCode.Unauthorized)
            return resposta;

        resposta.Dispose();
        _adminToken.Invalidar();
        return await EnviarAsync(await MontarRequisicaoAdminAsync(metodo, caminho, corpo, cancellationToken), cancellationToken);
    }

    private async Task<HttpRequestMessage> MontarRequisicaoAdminAsync(HttpMethod metodo, string caminho, object? corpo, CancellationToken cancellationToken)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _adminToken.ObterAsync(cancellationToken));
        if (corpo is not null)
            requisicao.Content = JsonContent.Create(corpo);
        return requisicao;
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpRequestMessage requisicao, CancellationToken cancellationToken)
    {
        using (requisicao)
        {
            try
            {
                return await _httpClientFactory.CreateClient(KeycloakSettings.HttpClientName).SendAsync(requisicao, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                throw new IdentityProviderException("Provedor de identidade indisponível.", ex);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new IdentityProviderException("Provedor de identidade não respondeu a tempo.", ex);
            }
        }
    }

    private async Task GarantirSucessoAsync(HttpResponseMessage resposta, string operacao, CancellationToken cancellationToken)
    {
        if (resposta.IsSuccessStatusCode)
            return;

        var erro = await LerErroAsync(resposta, cancellationToken);
        _logger.LogError("Keycloak falhou ao {Operacao}: {Status} {Erro}", operacao, (int)resposta.StatusCode, erro);
        throw new IdentityProviderException($"Falha no provedor de identidade ao {operacao} ({(int)resposta.StatusCode}).");
    }

    private static async Task<string> LerErroAsync(HttpResponseMessage resposta, CancellationToken cancellationToken)
    {
        var texto = await resposta.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            var erro = JsonSerializer.Deserialize<KeycloakErrorResponse>(texto);
            return erro?.ErrorDescription ?? erro?.ErrorMessage ?? erro?.Error ?? texto;
        }
        catch (JsonException)
        {
            return texto;
        }
    }
}
