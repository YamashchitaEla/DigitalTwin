using BackgroundService.Interfaces;
using BackgroundService.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using static MongoDB.Driver.WriteConcern;

namespace BackgroundService.Services
{
    public class AlertService : IAlertService
    {
        private readonly IMongoCollection<DeviceAlert> _alertsCollection;
        private readonly ISignalRService _signalRService;

        // КЕШ АКТИВНИХ АЛЕРТІВ
        private Dictionary<string, DeviceAlert> _activeAlertsCache = new();

        public AlertService(IMongoDatabase database, ISignalRService signalRService)
        {
            _alertsCollection = database?.GetCollection<DeviceAlert>("alerts")?? throw new ArgumentNullException(nameof(database));

            _signalRService = signalRService ?? throw new ArgumentNullException(nameof(signalRService));
        }

        private async Task LoadActiveAlertsAsync(CancellationToken token)
        {
            var activeAlerts = await _alertsCollection
                .Find(a => a.IsActive)
                .ToListAsync(token);

            _activeAlertsCache = activeAlerts.ToDictionary(a => a.DeviceId, a => a);

            foreach (var alert in activeAlerts)
            {
                await _signalRService.SendAlert(alert, token);
            }
        }

        public async Task ProcessAlerts(List<BsonDocument> aggregatedDocs, DateTime now, CancellationToken token)
        {
            await LoadActiveAlertsAsync(token);

            foreach (var res in aggregatedDocs)
            {
                var latestDoc = res["latest"].AsBsonDocument;

                var deviceId = latestDoc["deviceId"].AsString;
                var type = latestDoc["deviceType"].AsString;
                var rollingMetrics = latestDoc["rollingMetrics"].AsBsonDocument;

                switch (type)
                {
                    case "motor":
                        {
                            double temp = rollingMetrics["rollingAvgTemp"].ToDouble();

                            if (temp > 85.0)
                            {
                                await CreateAlertIfNotExists(deviceId,
                                    $"Перегрів двигуна! {temp:F2}°C",
                                    "Critical",
                                    now,
                                    token);
                            }
                            else await CloseAlertIfExists(deviceId, token);

                            break;
                        }

                    case "pump":
                        {
                            double pressure = rollingMetrics["rollingAvgOutletPressure"].ToDouble();

                            if (pressure < 5.15)
                            {
                                await CreateAlertIfNotExists(deviceId,
                                    $"Падіння тиску насоса! {pressure:F2} бар",
                                    "Warning",
                                    now,
                                    token);
                            }
                            else await CloseAlertIfExists(deviceId, token);

                            break;
                        }

                    case "inverter":
                        {
                            double temp = rollingMetrics["rollingAvgTemp"].ToDouble();

                            if (temp > 45.0)
                            {
                                await CreateAlertIfNotExists(deviceId,
                                    $"Перегрів інвертора: {temp:F2}°C",
                                    "Critical",
                                    now,
                                    token);
                            }
                            else await CloseAlertIfExists(deviceId, token);

                            break;
                        }

                    case "bess":
                        {
                            double soc = rollingMetrics["rollingAvgSoc"].ToDouble();

                            if (soc <= 15.0)
                            {
                                await CreateAlertIfNotExists(deviceId,
                                    $"Критичний заряд BESS: {soc:F2}%",
                                    "Critical",
                                    now,
                                    token);
                            }
                            else await CloseAlertIfExists(deviceId, token);

                            break;
                        }

                    case "transformer":
                        {
                            double load = rollingMetrics["rollingAvgLoadPercentage"].ToDouble();

                            if (load > 90.0)
                            {
                                await CreateAlertIfNotExists(deviceId,
                                    $"Перевантаження трансформатора: {load:F2}%",
                                    "Warning",
                                    now,
                                    token);
                            }
                            else await CloseAlertIfExists(deviceId, token);

                            break;
                        }
                }
            }
        }

        private async Task CreateAlertIfNotExists(
            string deviceId,
            string message,
            string severity,
            DateTime now,
            CancellationToken token)
        {
            if (_activeAlertsCache.ContainsKey(deviceId))
            {
                return;
            }

            var alert = new DeviceAlert
            {
                DeviceId = deviceId,
                Message = message,
                Severity = severity,
                Timestamp = now,
                IsActive = true
            };

            await _alertsCollection.InsertOneAsync(alert, cancellationToken: token);

            _activeAlertsCache[deviceId] = alert;

            await _signalRService.SendAlert(alert, token);
        }

        private async Task CloseAlertIfExists(string deviceId, CancellationToken token)
        {
            if (!_activeAlertsCache.TryGetValue(deviceId, out var existing))
            {
                return;
            }

            var filter = Builders<DeviceAlert>.Filter.And(
                Builders<DeviceAlert>.Filter.Eq(a => a.DeviceId, deviceId),
                Builders<DeviceAlert>.Filter.Eq(a => a.IsActive, true));

            var update = Builders<DeviceAlert>.Update.Set(a => a.IsActive, false);

            var closed = await _alertsCollection.FindOneAndUpdateAsync(
                filter,
                update,
                new FindOneAndUpdateOptions<DeviceAlert>
                {
                    ReturnDocument = ReturnDocument.After
                },
                token);

            if (closed != null)
            {
                _activeAlertsCache.Remove(deviceId);
                await _signalRService.SendAlert(closed, token);
            }
        }
    }
}