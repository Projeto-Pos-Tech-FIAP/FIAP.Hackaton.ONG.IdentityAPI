using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence;

public sealed class MongoIndexesInitializer : BackgroundService
{
    public const string IndiceEmail = "ux_email";
    public const string IndiceCpf = "ux_cpf";

    private readonly MongoDbContext _context;
    private readonly ILogger<MongoIndexesInitializer> _logger;

    public MongoIndexesInitializer(MongoDbContext context, ILogger<MongoIndexesInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tentativa = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _context.Doadores.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<DoadorDocument>(
                        Builders<DoadorDocument>.IndexKeys.Ascending(d => d.Email),
                        new CreateIndexOptions { Name = IndiceEmail, Unique = true }),
                    new CreateIndexModel<DoadorDocument>(
                        Builders<DoadorDocument>.IndexKeys.Ascending(d => d.Cpf),
                        new CreateIndexOptions { Name = IndiceCpf, Unique = true }),
                    new CreateIndexModel<DoadorDocument>(
                        Builders<DoadorDocument>.IndexKeys.Descending(d => d.CadastradoEm),
                        new CreateIndexOptions { Name = "ix_cadastradoEm" })
                ], stoppingToken);

                _logger.LogInformation("Índices únicos de e-mail e CPF garantidos na coleção {Colecao}", MongoDbContext.DoadoresCollection);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                tentativa++;
                var espera = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, Math.Min(tentativa, 5))));
                _logger.LogWarning(ex, "Falha ao criar índices do MongoDB (tentativa {Tentativa}). Nova tentativa em {Espera}", tentativa, espera);
                await Task.Delay(espera, stoppingToken);
            }
        }
    }
}
