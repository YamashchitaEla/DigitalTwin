using MongoDB.Bson;
using BackgroundService.Interfaces.Devices;

namespace BackgroundService.Services.Devices
{
    public class BessService : IBessService
    {
        private readonly Random _random = new();

        public BsonDocument GenerateTelemetry(DateTime now)
        {
            int hour = now.Hour;

            double soc = 50;
            double bessCurrent = 0;

            if (hour >= 9 && hour <= 15) { soc = 35 + (hour - 9) * 9; bessCurrent = -25; }
            else if ((hour >= 6 && hour < 9) || (hour >= 16 && hour <= 22))
            {
                soc = hour >= 16 ? 85 - (hour - 16) * 11 : 35 - (hour - 6) * 5;
                bessCurrent = 40;
            }
            else
            {
                int nightHour = hour >= 23 ? hour - 23 : hour + 1;
                double baseSoc = 20.0 - (nightHour * 0.83);
                soc = Math.Round(baseSoc + (_random.NextDouble() * 0.2 - 0.1), 1);
                bessCurrent = 0.5;
            }

            soc = Math.Round(soc, 1);
            var bessVolts = Math.Round(384 + (bessCurrent * 0.1), 1);
            var bessTemp = Math.Round(24 + (Math.Abs(bessCurrent) * 0.25) + _random.NextDouble() * 1.5, 2);

            return new BsonDocument
            {
                { "timestamp", now },
                {
                    "metadata", new BsonDocument
                    {
                        { "deviceId", "bess_cell_03" },
                        { "type", "bess" },
                        { "location", "Storage_Room_B" }
                    }
                },
                {
                    "metrics", new BsonDocument
                    {
                        { "soc", Math.Round(soc,1) },
                        { "voltage", bessVolts },
                        { "current", bessCurrent },
                        { "temperature", bessTemp }
                    }
                }
            };
        }
    }
}