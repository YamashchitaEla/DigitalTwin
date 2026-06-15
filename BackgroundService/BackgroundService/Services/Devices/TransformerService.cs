using MongoDB.Bson;
using BackgroundService.Interfaces.Devices;

namespace BackgroundService.Services.Devices
{
    public class TransformerService : ITransformerService
    {
        private readonly Random _random = new();

        public BsonDocument GenerateTelemetry(DateTime now)
        {
            int hour = now.Hour;

            var oilTemperature = Math.Round(45 + (hour % 5) + _random.NextDouble() * 2, 2);
            var vibration = Math.Round(0.5 + _random.NextDouble() * 0.5, 2);
            var loadPercentage = _random.Next(60, 95);

            return new BsonDocument
            {
                { "timestamp", now },
                {
                    "metadata", new BsonDocument
                    {
                        { "deviceId", "transformer_04" },
                        { "type", "transformer" },
                        { "location", "Main_Substation" }
                    }
                },
                {
                    "metrics", new BsonDocument
                    {
                        { "oil_temperature", oilTemperature },
                        { "vibration", vibration },
                        { "load_percentage", loadPercentage }
                    }
                }
            };
        }
    }
}