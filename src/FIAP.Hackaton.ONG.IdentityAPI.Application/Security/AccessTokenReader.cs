using System.Text.Json;
using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;

namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Security;

public static class AccessTokenReader
{
    public static UsuarioTokenResponse LerUsuario(string accessToken)
    {
        var partes = accessToken.Split('.');
        if (partes.Length < 2)
            throw new FormatException("Access token em formato inválido.");

        using var payload = JsonDocument.Parse(DecodificarBase64Url(partes[1]));
        var raiz = payload.RootElement;

        var id = LerTexto(raiz, "sub") ?? string.Empty;
        var email = LerTexto(raiz, "email") ?? LerTexto(raiz, "preferred_username") ?? string.Empty;
        var nome = LerTexto(raiz, "name") ?? email;

        var roles = new List<string>();
        if (raiz.TryGetProperty("roles", out var lista) && lista.ValueKind == JsonValueKind.Array)
            roles.AddRange(lista.EnumerateArray().Select(r => r.GetString()).OfType<string>());
        else if (raiz.TryGetProperty("realm_access", out var realm) && realm.TryGetProperty("roles", out var realmRoles))
            roles.AddRange(realmRoles.EnumerateArray().Select(r => r.GetString()).OfType<string>());

        return new UsuarioTokenResponse(id, nome, email, roles.Where(RolesSistema.Todas.Contains).Distinct().ToList());
    }

    private static string? LerTexto(JsonElement raiz, string propriedade) =>
        raiz.TryGetProperty(propriedade, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;

    private static byte[] DecodificarBase64Url(string valor)
    {
        var base64 = valor.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
        return Convert.FromBase64String(base64);
    }
}
