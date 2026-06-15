using MongoDB.Bson;

namespace BackgroundService.Interfaces.Devices
{
    public interface IMotorService
    {
        BsonDocument GenerateTelemetry(DateTime now);
    }
}
