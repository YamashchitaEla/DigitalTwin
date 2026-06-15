using MongoDB.Bson;

namespace BackgroundService.Interfaces
{
    public interface IAlertService
    {
        Task ProcessAlerts(List<BsonDocument> aggregatedDocs, DateTime now, CancellationToken token);
    }
}