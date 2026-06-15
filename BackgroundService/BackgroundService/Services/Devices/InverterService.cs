using MongoDB.Bson;
using BackgroundService.Interfaces.Devices;

namespace BackgroundService.Services.Devices
{
    public class InverterService : IInverterService
    {
        private readonly Random _random = new();

        public BsonDocument GenerateTelemetry(DateTime now)
        {
            int hour = now.Hour;

            bool isSunny = hour > 6 && hour < 19;

            double solarFactor = !isSunny ? 0 : (hour < 12 ? (hour - 7) / 5.0 : (19 - hour) / 7.0);

            var powerAc = Math.Round(solarFactor * 20, 2);
            var temperature = Math.Round(25 + (solarFactor * 20) + _random.NextDouble() * 5, 2);
            var voltageDc = isSunny ? Math.Round(600 + _random.NextDouble() * 20, 1) : 0;
            var currentDc = Math.Round(solarFactor * 35, 2);

            return new BsonDocument
            {
                { "timestamp", now },
                {
                    "metadata", new BsonDocument
                    {
                        { "deviceId", "inv_solar_02" },
                        { "type", "inverter" },
                        { "location", "Solar_Field_1" }
                    }
                },
                {
                    "metrics", new BsonDocument
                    {
                        { "voltage_dc", voltageDc },
                        { "current_dc", currentDc },
                        { "power_ac", powerAc },
                        { "temperature", temperature }
                    }
                }
            };
        }
    }
}
