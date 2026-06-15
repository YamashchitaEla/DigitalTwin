using MongoDB.Bson;

namespace BackgroundService.Interfaces.Devices
{
    public interface IBessService
    {
        BsonDocument GenerateTelemetry(DateTime now);
    }
}