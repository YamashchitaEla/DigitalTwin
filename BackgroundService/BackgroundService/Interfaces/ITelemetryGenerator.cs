using MongoDB.Bson;

namespace BackgroundService.Interfaces
{
    public interface ITelemetryGenerator
    {
        List<BsonDocument> GenerateTelemetry(DateTime now);
    }
}