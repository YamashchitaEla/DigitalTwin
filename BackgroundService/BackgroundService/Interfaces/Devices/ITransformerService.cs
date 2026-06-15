using MongoDB.Bson;

namespace BackgroundService.Interfaces.Devices
{
    public interface ITransformerService
    {
        BsonDocument GenerateTelemetry(DateTime now);
    }
}