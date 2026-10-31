namespace ECMS.Core;

public interface IMonitoringService
{
    IReadOnlyList<DeviceMonitoringStatus> GetDevices();

    DeviceMonitoringStatus? GetDevice(int deviceId);
}
