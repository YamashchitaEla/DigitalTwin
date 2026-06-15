using BackgroundService.Interfaces;
using BackgroundService.Interfaces.Devices;
using BackgroundService.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Linq; // Додано для трансформації результатів агрегації
using System.Threading;
using System.Threading.Tasks;

namespace BackgroundService.Services
{
    public class TelemetrySimulatorService : Microsoft.Extensions.Hosting.BackgroundService
    {
        private readonly ILogger<TelemetrySimulatorService> _logger;
        private readonly ITelemetryGenerator _telemetryGenerator;
        private readonly IAggregationService _aggregationService;
        private readonly IAlertService _alertService;
        private readonly ISignalRService _signalRService;
        private readonly IMongoCollection<BsonDocument> _telemetryCollection;
        private readonly IOperatingHoursService _operatingHoursService;
        public TelemetrySimulatorService(
            ILogger<TelemetrySimulatorService> logger,
            ITelemetryGenerator telemetryGenerator,
            IAggregationService aggregationService,
            IAlertService alertService,
            ISignalRService signalRService,
            IOperatingHoursService operatingHoursService,
            IMongoDatabase database)
        {
            _logger = logger;
            _telemetryGenerator = telemetryGenerator;
            _aggregationService = aggregationService;
            _alertService = alertService;
            _signalRService = signalRService;
            _operatingHoursService = operatingHoursService;

            _telemetryCollection = database.GetCollection<BsonDocument>("telemetry");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Симулятор телеметрії запущено.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var now = DateTime.UtcNow;

                    // Згенерувати сирі точки для всіх пристроїв
                    var raw = _telemetryGenerator.GenerateTelemetry(now);

                    var hours_motor = await _operatingHoursService.UpdateAsync("motor_01", now, stoppingToken);
                    await _signalRService.SendOperatingHours("motor_01", hours_motor, now, stoppingToken);
                    var hours_pump = await _operatingHoursService.UpdateAsync("pump_01", now, stoppingToken);
                    await _signalRService.SendOperatingHours("pump_01", hours_pump, now, stoppingToken);

                    if (raw != null && raw.Count > 0)
                    {
                        try
                        {
                            await _telemetryCollection.InsertManyAsync(raw, cancellationToken: stoppingToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Не вдалося вставити телеметрію в MongoDB");
                        }

                        // Надіслати сирі точки в реальному часі через SignalR
                        foreach (var doc in raw)
                        {
                            try
                            {
                                await _signalRService.SendTelemetry(doc, stoppingToken);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Помилка відправки сирої телеметрії через SignalR");
                            }
                        }
                    }

                    // Зібрати агреговані дані і обробити алерти
                    var aggregated = await _aggregationService.AggregateAsync(stoppingToken);

                    if (aggregated != null && aggregated.Count > 0)
                    {
                        try
                        {
                            await _alertService.ProcessAlerts(aggregated, now, stoppingToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Помилка обробки алертів");
                        }

                        // Підготувати та відправити агреговані пакети на клієнтів
                        foreach (var item in aggregated)
                        {
                            if (!item.Contains("latest"))
                                continue;

                            var latest = item["latest"].AsBsonDocument;

                            var metrics = latest.Contains("metrics") ? latest["metrics"].AsBsonDocument : new BsonDocument();
                            var rolling = latest.Contains("rollingMetrics") ? latest["rollingMetrics"].AsBsonDocument : new BsonDocument();

                            double GetDoubleSafe(BsonDocument doc, string key) => doc.Contains(key) && !doc[key].IsBsonNull ? doc[key].ToDouble() : 0.0;
                            int GetIntSafe(BsonDocument doc, string key) => doc.Contains(key) && !doc[key].IsBsonNull ? doc[key].ToInt32() : 0;

                            var payload = new
                            {
                                DeviceId = latest.Contains("deviceId") ? latest["deviceId"].AsString : string.Empty,
                                Type = latest.Contains("deviceType") ? latest["deviceType"].AsString : "Unknown",
                                Location = latest.Contains("location") ? latest["location"].AsString : "Unknown",
                                Timestamp = latest.Contains("timestamp") ? latest["timestamp"].ToUniversalTime() : DateTime.UtcNow,
                                Metrics = new
                                {
                                    Temperature = GetDoubleSafe(metrics, "temperature"),
                                    OilTemperature = GetDoubleSafe(metrics, "oil_temperature"),
                                    Vibration = GetDoubleSafe(metrics, "vibration"),
                                    Rpm = GetIntSafe(metrics, "rpm"),
                                    Current = GetDoubleSafe(metrics, "current"),
                                    FlowRate = GetDoubleSafe(metrics, "flow_rate"),
                                    InletPressure = GetDoubleSafe(metrics, "inlet_pressure"),
                                    OutletPressure = GetDoubleSafe(metrics, "outlet_pressure"),
                                    CavitationIndex = GetDoubleSafe(metrics, "cavitation_index"),
                                    VoltageDc = GetDoubleSafe(metrics, "voltage_dc"),
                                    Voltage = GetDoubleSafe(metrics, "voltage"),
                                    CurrentDc = GetDoubleSafe(metrics, "current_dc"),
                                    PowerAc = GetDoubleSafe(metrics, "power_ac"),
                                    Soc = GetDoubleSafe(metrics, "soc"),
                                    LoadPercentage = GetIntSafe(metrics, "load_percentage")
                                },
                                RollingMetrics = new
                                {
                                    RollingAvgTemp = GetDoubleSafe(rolling, "rollingAvgTemp"),
                                    RollingAvgOilTemp = GetDoubleSafe(rolling, "rollingAvgOilTemp"),
                                    RollingMaxVibration = GetDoubleSafe(rolling, "rollingMaxVibration"),
                                    RollingMaxCavitation = GetDoubleSafe(rolling, "rollingMaxCavitation"),
                                    RollingAvgRpm = GetDoubleSafe(rolling, "rollingAvgRpm"),
                                    RollingAvgFlowRate = GetDoubleSafe(rolling, "rollingAvgFlowRate"),
                                    RollingAvgInletPressure = GetDoubleSafe(rolling, "rollingAvgInletPressure"),
                                    RollingAvgOutletPressure = GetDoubleSafe(rolling, "rollingAvgOutletPressure"),
                                    RollingAvgCurrent = GetDoubleSafe(rolling, "rollingAvgCurrent"),
                                    RollingAvgVoltageDc = GetDoubleSafe(rolling, "rollingAvgVoltageDc"),
                                    RollingAvgCurrentDc = GetDoubleSafe(rolling, "rollingAvgCurrentDc"),
                                    RollingAvgPowerAc = GetDoubleSafe(rolling, "rollingAvgPowerAc"),
                                    RollingAvgSoc = GetDoubleSafe(rolling, "rollingAvgSoc"),
                                    RollingAvgLoadPercentage = GetDoubleSafe(rolling, "rollingAvgLoadPercentage")
                                }
                            };

                            try
                            {
                                await _signalRService.SendTelemetry(payload, stoppingToken);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Помилка відправки агрегованої телеметрії через SignalR");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Помилка симулятора");
                }

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}