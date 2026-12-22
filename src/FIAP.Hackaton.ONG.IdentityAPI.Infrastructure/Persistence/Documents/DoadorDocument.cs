using FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;
using MongoDB.Bson.Serialization.Attributes;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Documents;

public sealed class DoadorDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string NomeCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public DateTime CadastradoEm { get; set; }
    public List<OutboxEntry> Outbox { get; set; } = [];

    public static DoadorDocument FromDomain(Doador doador) => new()
    {
        Id = doador.Id,
        NomeCompleto = doador.NomeCompleto.Valor,
        Email = doador.Email.Valor,
        Cpf = doador.Cpf.Numero,
        CadastradoEm = doador.CadastradoEm
    };

    public Doador ToDomain() => Doador.Restaurar(Id, NomeCompleto, Email, Cpf, CadastradoEm);
}
