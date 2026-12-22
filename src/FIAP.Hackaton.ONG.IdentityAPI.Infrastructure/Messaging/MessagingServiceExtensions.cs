using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Messaging;

public static class MessagingServiceExtensions
{
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));
        services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
        services.AddSingleton<RabbitMqTopologyState>();
        services.AddSingleton<RabbitMqEventPublisher>();
        services.AddSingleton<IEventPublisher>(sp => sp.GetRequiredService<RabbitMqEventPublisher>());
        services.AddSingleton<IMensagemPublisher>(sp => sp.GetRequiredService<RabbitMqEventPublisher>());
        services.AddHostedService<RabbitMqTopologyInitializer>();
        return services;
    }
}
