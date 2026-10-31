using System.Collections.Concurrent;
using ECMS.Contracts;

namespace ECMS.Core;

public sealed class MonitoringState : IMonitoringService
{
    private readonly ConcurrentDictionary<int, DeviceMonitoringStatus> _devices = new();

    public void Apply(CollectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess && result.Data is null)
            throw new ArgumentException(
                "A successful collection result must contain data.",
                nameof(result));

        _devices.AddOrUpdate(
            result.DeviceId,
            _ => CreateStatus(result),
            (_, current) => result.IsSuccess
                ? CreateStatus(result)
                : current with
                {
                    Kind = result.Kind,
                    LastAttemptAt = result.Timestamp,
                    IsSuccess = false,
                    Error = result.Error
                });
    }

    public IReadOnlyList<DeviceMonitoringStatus> GetDevices()
    {
        return _devices.Values
            .OrderBy(device => device.DeviceId)
            .ToArray();
    }

    public DeviceMonitoringStatus? GetDevice(int deviceId)
    {
        return _devices.GetValueOrDefault(deviceId);
    }

    private static DeviceMonitoringStatus CreateStatus(CollectionResult result)
    {
        return new DeviceMonitoringStatus(
            result.DeviceId,
            result.Kind,
            result.Timestamp,
            result.IsSuccess ? result.Timestamp : null,
            result.Data?.Data,
            result.IsSuccess,
            result.Error);
    }
}
