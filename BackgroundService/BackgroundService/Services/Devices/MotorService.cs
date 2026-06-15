using BackgroundService.Interfaces.Devices;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BackgroundService.Services.Devices
{
    public class MotorService : IMotorService
    {
        private readonly Random _random = new();

        public BsonDocument GenerateTelemetry(DateTime now)
        {
            var isRunning = _random.NextDouble() > 0.1;


            var motorTemp = Math.Round(85 + _random.NextDouble() * 30, 2);
            var motorVib = Math.Round(1.5 + _random.NextDouble() * 0.3, 2);
            var motorRpm = isRunning ? 1470 + _random.Next(0, 10) : 0;
            var motorCurrent = isRunning ? Math.Round(22.4 + (motorVib * 0.4), 2) : 0;

            return new BsonDocument
            {
                { "timestamp", now },
                {
                    "metadata",
                    new BsonDocument
                    {
                        { "deviceId", "motor_01" },
                        { "type", "motor" },
                        { "location", "Sector_A" }
                    }
                },
                {
                    "metrics",
                    new BsonDocument
                    {
                        { "temperature", motorTemp },
                        { "vibration", motorVib },
                        { "rpm", motorRpm },
                        { "current", motorCurrent }
                    }
                }
            };
        }
    }
}