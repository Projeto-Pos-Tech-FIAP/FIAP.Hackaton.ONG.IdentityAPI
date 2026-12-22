using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;

namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;

public sealed class Doador
{
    public string Id { get; private init; } = string.Empty;
    public NomeCompleto NomeCompleto { get; private init; } = null!;
    public Email Email { get; private init; } = null!;
    public Cpf Cpf { get; private init; } = null!;
    public DateTime CadastradoEm { get; private init; }

    private Doador()
    {
    }

    public static Doador Criar(string id, NomeCompleto nomeCompleto, Email email, Cpf cpf, DateTime agora)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new DomainException("O doador precisa do identificador gerado pelo provedor de identidade.");

        return new Doador
        {
            Id = id,
            NomeCompleto = nomeCompleto,
            Email = email,
            Cpf = cpf,
            CadastradoEm = agora
        };
    }

    public static Doador Restaurar(string id, string nomeCompleto, string email, string cpf, DateTime cadastradoEm) => new()
    {
        Id = id,
        NomeCompleto = ValueObjects.NomeCompleto.Criar(nomeCompleto),
        Email = ValueObjects.Email.Criar(email),
        Cpf = ValueObjects.Cpf.Criar(cpf),
        CadastradoEm = DateTime.SpecifyKind(cadastradoEm, DateTimeKind.Utc)
    };
}
