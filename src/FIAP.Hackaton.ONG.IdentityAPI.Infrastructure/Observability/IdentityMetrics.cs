using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using Prometheus;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Observability;

public sealed class IdentityMetrics : IIdentityMetrics
{
    private static readonly Counter DoadoresCadastrados = Metrics.CreateCounter(
        "conexao_doadores_cadastrados_total",
        "Doadores cadastrados com sucesso (Keycloak + MongoDB).");

    private static readonly Counter CadastrosRecusados = Metrics.CreateCounter(
        "conexao_cadastros_recusados_total",
        "Cadastros de doador recusados, por motivo.",
        "motivo");

    private static readonly Counter Logins = Metrics.CreateCounter(
        "conexao_logins_total",
        "Tentativas de login, por resultado.",
        "resultado");

    public void DoadorCadastrado() => DoadoresCadastrados.Inc();

    public void CadastroRecusado(string motivo) => CadastrosRecusados.WithLabels(motivo).Inc();

    public void Login(string resultado) => Logins.WithLabels(resultado).Inc();
}
