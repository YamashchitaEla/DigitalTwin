using BackgroundService.Interfaces;
using BackgroundService.Models;
using Microsoft.AspNetCore.SignalR;

namespace BackgroundService.Services
{
    public class SignalRService : ISignalRService
    {
        private readonly IHubContext<TelemetryHubSignalR> _hubContext;

        public SignalRService(IHubContext<TelemetryHubSignalR> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task SendTelemetry(object payload, CancellationToken token)
        {
            await _hubContext.Clients.All.SendAsync("ReceiveTelemetry", payload, token);
        }

        public async Task SendOperatingHours(string deviceId, double hours, DateTime timestamp, CancellationToken token)
        {
            await _hubContext.Clients.All.SendAsync("ReceiveOperatingHours", new {deviceId, totalOperatingHours = hours, lastUpdated = timestamp}, token);
        }

        public async Task SendAlert(DeviceAlert alert, CancellationToken token)
        {
            Console.WriteLine($"SIGNALR SEND ALERT: {alert.DeviceId} - {alert.Message}");
            await _hubContext.Clients.All.SendAsync("ReceiveAlert", alert, token);
        }

        public async Task SendActiveAlerts(IEnumerable<DeviceAlert> alerts, CancellationToken token)
        {
            foreach (var alert in alerts)
            {
                await SendAlert(alert, token);
            }
        }
    }
}