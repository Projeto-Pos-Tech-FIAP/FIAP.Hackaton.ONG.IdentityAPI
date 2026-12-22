using System.Text;
using System.Text.Json;

namespace FIAP.Hackaton.ONG.IdentityAPI.Tests.Support;

public static class TestTime
{
    public static readonly DateTime Agora = new(2026, 12, 22, 10, 30, 0, DateTimeKind.Utc);
}

public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _agora;

    public FixedTimeProvider(DateTime agoraUtc)
    {
        _agora = new DateTimeOffset(DateTime.SpecifyKind(agoraUtc, DateTimeKind.Utc));
    }

    public override DateTimeOffset GetUtcNow() => _agora;
}

public static class JwtFake
{
    public static string Criar(object payload)
    {
        static string Codificar(string json) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        return $"{Codificar("{\"alg\":\"RS256\",\"typ\":\"JWT\"}")}.{Codificar(JsonSerializer.Serialize(payload))}.assinatura";
    }
}
