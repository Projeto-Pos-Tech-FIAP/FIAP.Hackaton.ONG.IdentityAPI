using FIAP.Hackaton.ONG.IdentityAPI.Application.DTOs;

namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;

public interface IDoadorService
{
    Task<DoadorResponse> CadastrarAsync(CadastrarDoadorRequest request, string? correlationId, CancellationToken cancellationToken);
    Task<DoadorResponse> ObterPorIdAsync(string id, CancellationToken cancellationToken);
    Task<PaginaResponse<DoadorResponse>> ListarAsync(int pagina, int tamanhoPagina, CancellationToken cancellationToken);
}

public interface IAuthService
{
    Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<TokenResponse> RenovarAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
}
