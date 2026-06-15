using MongoDB.Bson;

namespace BackgroundService.Interfaces
{
    public interface IAggregationService
    {
        Task<List<BsonDocument>> AggregateAsync(CancellationToken token);
    }
}