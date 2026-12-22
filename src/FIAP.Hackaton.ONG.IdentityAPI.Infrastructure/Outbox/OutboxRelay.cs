using System.Text;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Prometheus;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;

public sealed class OutboxRelay : BackgroundService
{
    public const int LoteMaximo = 50;
    public static readonly TimeSpan IntervaloVarredura = TimeSpan.FromSeconds(5);

    private static readonly Counter Publicados = Metrics.CreateCounter(
        "conexao_outbox_publicados_total",
        "Eventos do outbox publicados no RabbitMQ e removidos do documento.",
        "evento");

    private static readonly Gauge Pendentes = Metrics.CreateGauge(
        "conexao_outbox_pendentes",
        "Eventos gravados no outbox que ainda aguardam publicação.");

    private readonly IMongoCollection<DoadorDocument> _doadores;
    private readonly IMensagemPublisher _publisher;
    private readonly OutboxSinal _sinal;
    private readonly RabbitMqTopologyState _topologia;
    private readonly ILogger<OutboxRelay> _logger;

    public OutboxRelay(
        MongoDbContext context,
        IMensagemPublisher publisher,
        OutboxSinal sinal,
        RabbitMqTopologyState topologia,
        ILogger<OutboxRelay> logger)
    {
        _doadores = context.Doadores;
        _publisher = publisher;
        _sinal = sinal;
        _topologia = topologia;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var falhasSeguidas = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var espera = IntervaloVarredura;
            try
            {
                if (_topologia.Pronta)
                {
                    var publicados = await PublicarPendentesAsync(stoppingToken);
                    falhasSeguidas = 0;
                    if (publicados == LoteMaximo)
                        espera = TimeSpan.Zero;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                falhasSeguidas++;
                espera = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, Math.Min(falhasSeguidas, 5))));
                _logger.LogWarning(ex, "Falha ao publicar o outbox (tentativa {Tentativa}); nova tentativa em {Espera}", falhasSeguidas, espera);
            }

            try
            {
                await _sinal.AguardarAsync(espera, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    public async Task<int> PublicarPendentesAsync(CancellationToken cancellationToken)
    {
        var comPendencias = Builders<DoadorDocument>.Filter.SizeGt(d => d.Outbox, 0);

        var documentos = await _doadores
            .Find(comPendencias)
            .Project(d => new { d.Id, d.Outbox })
            .Limit(LoteMaximo)
            .ToListAsync(cancellationToken);

        var publicados = 0;
        foreach (var documento in documentos)
        {
            foreach (var entrada in documento.Outbox.OrderBy(e => e.CriadoEm))
            {
                await _publisher.PublicarBrutoAsync(
                    new MensagemSaida(entrada.Id, entrada.Tipo, entrada.RoutingKey, entrada.CorrelationId, Encoding.UTF8.GetBytes(entrada.Payload)),
                    cancellationToken);

                await _doadores.UpdateOneAsync(
                    d => d.Id == documento.Id,
                    Builders<DoadorDocument>.Update.PullFilter(d => d.Outbox, e => e.Id == entrada.Id),
                    cancellationToken: cancellationToken);

                Publicados.WithLabels(entrada.Tipo).Inc();
                publicados++;
            }
        }

        Pendentes.Set(await _doadores.CountDocumentsAsync(comPendencias, cancellationToken: cancellationToken));
        return publicados;
    }
}
