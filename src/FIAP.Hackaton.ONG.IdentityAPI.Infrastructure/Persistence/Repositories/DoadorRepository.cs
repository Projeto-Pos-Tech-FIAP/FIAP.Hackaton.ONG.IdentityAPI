using FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Documents;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Repositories;

public sealed class DoadorRepository : IDoadorRepository
{
    private readonly IMongoCollection<DoadorDocument> _doadores;
    private readonly OutboxSinal _sinal;

    public DoadorRepository(MongoDbContext context, OutboxSinal sinal)
    {
        _doadores = context.Doadores;
        _sinal = sinal;
    }

    public async Task<bool> ExisteEmailAsync(Email email, CancellationToken cancellationToken) =>
        await _doadores.CountDocumentsAsync(d => d.Email == email.Valor, new CountOptions { Limit = 1 }, cancellationToken) > 0;

    public async Task<bool> ExisteCpfAsync(Cpf cpf, CancellationToken cancellationToken) =>
        await _doadores.CountDocumentsAsync(d => d.Cpf == cpf.Numero, new CountOptions { Limit = 1 }, cancellationToken) > 0;

    public async Task AdicionarAsync(Doador doador, IntegrationEvent evento, string routingKey, CancellationToken cancellationToken)
    {
        var documento = DoadorDocument.FromDomain(doador);
        documento.Outbox = [OutboxEntry.Criar(evento, routingKey)];

        try
        {
            await _doadores.InsertOneAsync(documento, cancellationToken: cancellationToken);
            _sinal.Notificar();
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            var campo = ex.WriteError.Message.Contains(MongoIndexesInitializer.IndiceCpf, StringComparison.Ordinal) ? "CPF" : "e-mail";
            throw new ConflictException($"Já existe um doador cadastrado com este {campo}.");
        }
    }

    public async Task<Doador?> ObterPorIdAsync(string id, CancellationToken cancellationToken)
    {
        var documento = await _doadores.Find(d => d.Id == id).FirstOrDefaultAsync(cancellationToken);
        return documento?.ToDomain();
    }

    public async Task<(IReadOnlyList<Doador> Itens, long Total)> ListarAsync(int pagina, int tamanhoPagina, CancellationToken cancellationToken)
    {
        var total = await _doadores.CountDocumentsAsync(Builders<DoadorDocument>.Filter.Empty, cancellationToken: cancellationToken);
        var documentos = await _doadores
            .Find(Builders<DoadorDocument>.Filter.Empty)
            .SortByDescending(d => d.CadastradoEm)
            .Skip((pagina - 1) * tamanhoPagina)
            .Limit(tamanhoPagina)
            .ToListAsync(cancellationToken);

        return (documentos.Select(d => d.ToDomain()).ToList(), total);
    }
}
