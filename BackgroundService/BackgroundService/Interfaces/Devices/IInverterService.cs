using MongoDB.Bson;

namespace BackgroundService.Interfaces.Devices
{
    public interface IInverterService
    {
        BsonDocument GenerateTelemetry(DateTime now);
    }
}