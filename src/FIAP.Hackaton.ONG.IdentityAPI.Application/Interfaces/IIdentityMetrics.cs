namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;

public interface IIdentityMetrics
{
    void DoadorCadastrado();
    void CadastroRecusado(string motivo);
    void Login(string resultado);
}
