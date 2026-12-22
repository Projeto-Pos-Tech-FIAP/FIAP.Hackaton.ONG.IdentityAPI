using FIAP.Hackaton.ONG.IdentityAPI.Domain.Events;

namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;

public interface IEventPublisher
{
    Task PublicarAsync(IntegrationEvent evento, string routingKey, CancellationToken cancellationToken);
}
