using FIAP.Hackaton.ONG.IdentityAPI.Domain.Entities;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.ValueObjects;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.IdentityAPI.Tests.Integration;

[Collection(MongoCollection.Nome)]
public class DoadorRepositoryIntegrationTests
{
    private readonly MongoFixture _mongo;

    public DoadorRepositoryIntegrationTests(MongoFixture mongo)
    {
        _mongo = mongo;
    }

    private sealed class PublisherFake : IMensagemPublisher
    {
        public List<MensagemSaida> Publicadas { get; } = [];

        public Task PublicarBrutoAsync(MensagemSaida mensagem, CancellationToken cancellationToken)
        {
            Publicadas.Add(mensagem);
            return Task.CompletedTask;
        }
    }

    private async Task<(MongoDbContext Contexto, DoadorRepository Repositorio, OutboxRelay Relay, PublisherFake Publisher)> MontarAsync()
    {
        var contexto = _mongo.NovoContexto();
        var indices = new MongoIndexesInitializer(contexto, NullLogger<MongoIndexesInitializer>.Instance);
        await indices.StartAsync(CancellationToken.None);
        await indices.ExecuteTask!;

        var sinal = new OutboxSinal();
        var publisher = new PublisherFake();
        var topologia = new RabbitMqTopologyState();
        topologia.MarcarPronta();
        return (
            contexto,
            new DoadorRepository(contexto, sinal),
            new OutboxRelay(contexto, publisher, sinal, topologia, NullLogger<OutboxRelay>.Instance),
            publisher);
    }

    private static Doador NovoDoador(string email, string cpf) =>
        Doador.Criar(Guid.NewGuid().ToString(), NomeCompleto.Criar("Maria Souza"), Email.Criar(email), Cpf.Criar(cpf), DateTime.UtcNow);

    private static DoadorCadastradoEvent Evento(Doador doador) => new()
    {
        DoadorId = doador.Id,
        NomeCompleto = doador.NomeCompleto.Valor,
        Email = doador.Email.Valor,
        CadastradoEm = doador.CadastradoEm,
        CorrelationId = "corr-1"
    };

    [SkippableFact]
    public async Task Cadastro_DeveGravarDoadorEEventoJuntosEORelayDevePublicar()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, relay, publisher) = await MontarAsync();
        var doador = NovoDoador("maria@email.com", "529.982.247-25");
        var evento = Evento(doador);

        await repositorio.AdicionarAsync(doador, evento, RoutingKeys.DoadorCadastrado, CancellationToken.None);

        (await contexto.Doadores.Find(d => d.Id == doador.Id).FirstAsync()).Outbox.Should().ContainSingle();
        var lido = await repositorio.ObterPorIdAsync(doador.Id, CancellationToken.None);
        lido!.Cpf.Numero.Should().Be("52998224725");

        (await relay.PublicarPendentesAsync(CancellationToken.None)).Should().Be(1);
        publisher.Publicadas.Should().ContainSingle(m => m.MessageId == evento.EventId && m.RoutingKey == RoutingKeys.DoadorCadastrado && m.CorrelationId == "corr-1");
        (await contexto.Doadores.Find(d => d.Id == doador.Id).FirstAsync()).Outbox.Should().BeEmpty();
    }

    [SkippableFact]
    public async Task EmailDuplicado_DeveSerBarradoPeloIndiceUnico()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (_, repositorio, _, _) = await MontarAsync();
        var primeiro = NovoDoador("ana@email.com", "529.982.247-25");
        await repositorio.AdicionarAsync(primeiro, Evento(primeiro), RoutingKeys.DoadorCadastrado, CancellationToken.None);

        var mesmoEmail = NovoDoador("ana@email.com", "111.444.777-35");
        var acao = () => repositorio.AdicionarAsync(mesmoEmail, Evento(mesmoEmail), RoutingKeys.DoadorCadastrado, CancellationToken.None);

        await acao.Should().ThrowAsync<ConflictException>().WithMessage("*e-mail*");
    }

    [SkippableFact]
    public async Task CpfDuplicado_DeveSerBarradoPeloIndiceUnico()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (_, repositorio, _, _) = await MontarAsync();
        var primeiro = NovoDoador("bia@email.com", "529.982.247-25");
        await repositorio.AdicionarAsync(primeiro, Evento(primeiro), RoutingKeys.DoadorCadastrado, CancellationToken.None);

        var mesmoCpf = NovoDoador("outra@email.com", "52998224725");
        var acao = () => repositorio.AdicionarAsync(mesmoCpf, Evento(mesmoCpf), RoutingKeys.DoadorCadastrado, CancellationToken.None);

        await acao.Should().ThrowAsync<ConflictException>().WithMessage("*CPF*");
    }

    [SkippableFact]
    public async Task CadastrosConcorrentesComMesmoEmail_ApenasUmDeveSerGravado()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, _, _) = await MontarAsync();
        string[] cpfs = ["529.982.247-25", "111.444.777-35", "390.533.447-05", "123.456.789-09"];

        var tentativas = cpfs.Select(async cpf =>
        {
            var doador = NovoDoador("concorrente@email.com", cpf);
            try
            {
                await repositorio.AdicionarAsync(doador, Evento(doador), RoutingKeys.DoadorCadastrado, CancellationToken.None);
                return true;
            }
            catch (ConflictException)
            {
                return false;
            }
        });

        var resultados = await Task.WhenAll(tentativas);

        resultados.Count(r => r).Should().Be(1);
        (await contexto.Doadores.CountDocumentsAsync(d => d.Email == "concorrente@email.com")).Should().Be(1);
    }

    [SkippableFact]
    public async Task Listar_DevePaginarDoMaisRecenteParaOMaisAntigo()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (_, repositorio, _, _) = await MontarAsync();
        var antigo = Doador.Criar("a", NomeCompleto.Criar("Ana Lima"), Email.Criar("a@email.com"), Cpf.Criar("529.982.247-25"), DateTime.UtcNow.AddDays(-2));
        var recente = Doador.Criar("b", NomeCompleto.Criar("Bia Melo"), Email.Criar("b@email.com"), Cpf.Criar("111.444.777-35"), DateTime.UtcNow);
        await repositorio.AdicionarAsync(antigo, Evento(antigo), RoutingKeys.DoadorCadastrado, CancellationToken.None);
        await repositorio.AdicionarAsync(recente, Evento(recente), RoutingKeys.DoadorCadastrado, CancellationToken.None);

        var (itens, total) = await repositorio.ListarAsync(1, 1, CancellationToken.None);

        total.Should().Be(2);
        itens.Should().ContainSingle().Which.Id.Should().Be("b");
    }
}
