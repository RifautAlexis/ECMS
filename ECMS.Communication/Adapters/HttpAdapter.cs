using ECMS.Contracts.Configuration;
using ECMS.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECMS.Communication.Adapters;

public sealed class HttpAdapter : ICommunicationAdapter
{
    public string Name => CommunicationConfiguration.AllowedProtocolNames
        [0]; // "Http" => To Improve: use nameof(HttpAdapter) or a constant

    public void Configure(
        WebApplication application,
        CommunicationConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(configuration);

        var httpConfiguration = configuration.Http
         ?? throw new InvalidOperationException(
                "HTTP protocol is enabled but its configuration is missing.");

        application.Urls.Add(httpConfiguration.ListenUrl);

        var devices = application.MapGroup("/api/devices");
        devices.MapGet(
            "",
            ([FromServices] IMonitoringService monitoring) =>
                Results.Ok(
                    monitoring.GetDevices()
                        .Select(ToResponse)));
        devices.MapGet(
            "/{deviceId:int}",
            (int deviceId,
                [FromServices] IMonitoringService monitoring) =>
            {
                var device = monitoring.GetDevice(deviceId);
                return device is null
                    ? Results.NotFound()
                    : Results.Ok(ToResponse(device));
            });
    }

    private static DeviceStatusResponse ToResponse(DeviceMonitoringStatus device)
    {
        return new DeviceStatusResponse(
            device.DeviceId,
            device.Kind,
            device.LastAttemptAt,
            device.LastSuccessAt,
            device.Data,
            device.IsSuccess);
    }
}
