namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Security;

public static class RolesSistema
{
    public const string GestorOng = "GestorONG";
    public const string Doador = "Doador";

    public static readonly IReadOnlySet<string> Todas = new HashSet<string>(StringComparer.Ordinal) { GestorOng, Doador };
}
