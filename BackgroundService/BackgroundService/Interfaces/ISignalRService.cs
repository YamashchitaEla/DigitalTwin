using BackgroundService.Models;

namespace BackgroundService.Interfaces
{
    public interface ISignalRService
    {
        Task SendTelemetry(object payload, CancellationToken token);

        Task SendOperatingHours(string deviceId, double hours, DateTime timestamp, CancellationToken token);

        Task SendAlert(DeviceAlert alert, CancellationToken token);

        Task SendActiveAlerts(IEnumerable<DeviceAlert> alerts, CancellationToken token);
    }
}