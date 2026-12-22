using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    public const string DoadoresCollection = "doadores";

    public MongoDbContext(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        Database = client.GetDatabase(options.Value.Database);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<DoadorDocument> Doadores => Database.GetCollection<DoadorDocument>(DoadoresCollection);
}
