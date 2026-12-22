using FIAP.Hackaton.ONG.IdentityAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Keycloak;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Observability;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        MongoConfiguration.Registrar();

        services.Configure<MongoDbSettings>(configuration.GetSection(MongoDbSettings.SectionName));
        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
            var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            clientSettings.ApplicationName = "identity-api";
            return new MongoClient(clientSettings);
        });
        services.AddSingleton<MongoDbContext>();
        services.AddScoped<IDoadorRepository, DoadorRepository>();
        services.AddHostedService<MongoIndexesInitializer>();

        services.Configure<KeycloakSettings>(configuration.GetSection(KeycloakSettings.SectionName));
        services.AddHttpClient(KeycloakSettings.HttpClientName, (sp, http) =>
        {
            var settings = sp.GetRequiredService<IOptions<KeycloakSettings>>().Value;
            http.BaseAddress = new Uri(settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/");
            http.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddSingleton<KeycloakAdminTokenProvider>();
        services.AddScoped<IIdentityProvider, KeycloakIdentityProvider>();

        services.AddRabbitMqMessaging(configuration);
        services.AddSingleton<OutboxSinal>();
        services.AddHostedService<OutboxRelay>();
        services.AddSingleton<IIdentityMetrics, IdentityMetrics>();

        return services;
    }

    public static IHealthChecksBuilder AddInfrastructureChecks(this IHealthChecksBuilder builder) =>
        builder
            .AddCheck<MongoHealthCheck>("mongodb", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<KeycloakHealthCheck>("keycloak", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5));
}
