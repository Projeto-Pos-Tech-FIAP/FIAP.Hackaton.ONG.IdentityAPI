using System.Text;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Messaging;
using MongoDB.Bson.Serialization.Attributes;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;

public sealed class OutboxEntry
{
    [BsonId]
    public Guid Id { get; set; }
    public string RoutingKey { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
    public DateTime CriadoEm { get; set; }

    public static OutboxEntry Criar(IntegrationEvent evento, string routingKey) => new()
    {
        Id = evento.EventId,
        RoutingKey = routingKey,
        Tipo = evento.GetType().Name,
        Payload = Encoding.UTF8.GetString(MessageSerializer.Serializar(evento)),
        CorrelationId = evento.CorrelationId,
        CriadoEm = evento.OcorridoEm
    };
}
