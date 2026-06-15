using BackgroundService.Interfaces.Devices;
using MongoDB.Bson;
using MongoDB.Driver;
using System;

namespace BackgroundService.Services.Devices
{
    public class PumpService : IPumpService
    {
        private readonly Random _random = new();

        public BsonDocument GenerateTelemetry(DateTime now)
        {
            var pumpActive = _random.NextDouble() > 0.2;

            var pumpFlow = pumpActive ? Math.Round(45.5 + _random.NextDouble() * 2, 1) : 0;

            var inletPressure = pumpActive ? Math.Round(1.2 + _random.NextDouble() * 0.2, 2) : 0;

            // Залежність від температури двигуна
            var outletPressure = pumpActive ? Math.Round(5.3 + _random.NextDouble() * 0.2, 2) : 0;

            var cavitationIndex = pumpActive ? Math.Round(0.15 + _random.NextDouble() * 0.05, 3) : 0;

            return new BsonDocument
            {
                { "timestamp", now },
                {
                    "metadata",
                    new BsonDocument
                    {
                        { "deviceId", "pump_01" },
                        { "type", "pump" },
                        { "location", "Sector_A" }
                    }
                },
                {
                    "metrics",
                    new BsonDocument
                    {
                        { "flow_rate", pumpFlow },
                        { "inlet_pressure", inletPressure },
                        { "outlet_pressure", outletPressure },
                        { "cavitation_index", cavitationIndex }
                    }
                }
            };
        }
    }
}