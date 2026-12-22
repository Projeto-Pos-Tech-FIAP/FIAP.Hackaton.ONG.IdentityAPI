using FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;

namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.Interfaces;

public interface IDoadorRepository
{
    Task<bool> ExisteEmailAsync(Email email, CancellationToken cancellationToken);
    Task<bool> ExisteCpfAsync(Cpf cpf, CancellationToken cancellationToken);
    Task AdicionarAsync(Doador doador, CancellationToken cancellationToken);
    Task<Doador?> ObterPorIdAsync(string id, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Doador> Itens, long Total)> ListarAsync(int pagina, int tamanhoPagina, CancellationToken cancellationToken);
}
