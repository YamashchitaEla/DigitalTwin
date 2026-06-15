using MongoDB.Bson;

namespace BackgroundService.Interfaces.Devices
{
    public interface IPumpService
    {
        BsonDocument GenerateTelemetry(DateTime now);
    }
}