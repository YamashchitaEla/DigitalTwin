namespace BackgroundService.Interfaces.Devices
{
    public interface IOperatingHoursService
    {
        Task<double> UpdateAsync(string deviceId, DateTime now, CancellationToken token);
    }
}
