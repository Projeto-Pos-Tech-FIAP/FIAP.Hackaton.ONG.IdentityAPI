using FIAP.Hackaton.ONG.IdentityAPI.Application.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Prometheus;
using RabbitMQ.Client;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher : IEventPublisher, IMensagemPublisher, IAsyncDisposable
{
    private readonly IRabbitMqConnection _connection;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly string _appId;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IChannel? _channel;

    public RabbitMqEventPublisher(
        IRabbitMqConnection connection,
        IOptions<RabbitMqSettings> options,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _connection = connection;
        _logger = logger;
        _appId = options.Value.ClientName;
    }

    public Task PublicarAsync(IntegrationEvent evento, string routingKey, CancellationToken cancellationToken) =>
        PublicarBrutoAsync(
            new MensagemSaida(evento.EventId, evento.GetType().Name, routingKey, evento.CorrelationId, MessageSerializer.Serializar(evento)),
            cancellationToken);

    public async Task PublicarBrutoAsync(MensagemSaida mensagem, CancellationToken cancellationToken)
    {
        MessagingMetrics.Inicializar(mensagem.Tipo);
        var propriedades = new BasicProperties
        {
            MessageId = mensagem.MessageId.ToString(),
            Type = mensagem.Tipo,
            CorrelationId = mensagem.CorrelationId,
            ContentType = "application/json",
            ContentEncoding = "utf-8",
            DeliveryMode = DeliveryModes.Persistent,
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            AppId = _appId
        };

        await _lock.WaitAsync(cancellationToken);
        try
        {
            using var timer = MessagingMetrics.DuracaoPublicacao.WithLabels(mensagem.Tipo).NewTimer();
            var channel = await ObterCanalAsync(cancellationToken);

            await channel.BasicPublishAsync(
                RabbitMqTopology.EventsExchange,
                mensagem.RoutingKey,
                mandatory: true,
                basicProperties: propriedades,
                body: mensagem.Corpo,
                cancellationToken: cancellationToken);

            MessagingMetrics.EventosPublicados.WithLabels(mensagem.Tipo).Inc();
            _logger.LogInformation(
                "Evento {Evento} {EventId} publicado em {Exchange} com routing key {RoutingKey} (correlação {CorrelationId})",
                mensagem.Tipo, mensagem.MessageId, RabbitMqTopology.EventsExchange, mensagem.RoutingKey, mensagem.CorrelationId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            MessagingMetrics.FalhasPublicacao.WithLabels(mensagem.Tipo).Inc();
            _logger.LogError(ex, "Falha ao publicar o evento {Evento} {EventId}", mensagem.Tipo, mensagem.MessageId);
            await DescartarCanalAsync();
            throw new EventPublishException("Não foi possível publicar o evento no broker de mensageria.", ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IChannel> ObterCanalAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        await DescartarCanalAsync();

        var connection = await _connection.GetConnectionAsync(cancellationToken);
        _channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        return _channel;
    }

    private async Task DescartarCanalAsync()
    {
        if (_channel is null)
            return;

        try
        {
            await _channel.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Falha ao descartar o canal de publicação");
        }

        _channel = null;
    }

    public async ValueTask DisposeAsync()
    {
        await DescartarCanalAsync();
        _lock.Dispose();
    }
}
