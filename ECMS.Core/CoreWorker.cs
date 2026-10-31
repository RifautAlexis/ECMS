using System.Threading.Channels;
using ECMS.Contracts;
using ECMS.Contracts.Hosting;
using Microsoft.Extensions.Logging;

namespace ECMS.Core;

internal sealed class CoreWorker : ManagedWorker
{
    private readonly ChannelReader<CollectionResult> _reader;
    private readonly MonitoringState _monitoringState;

    public CoreWorker(
        ChannelReader<CollectionResult> reader,
        MonitoringState monitoringState,
        ILogger<CoreWorker> logger) : base(logger)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(monitoringState);

        _reader = reader;
        _monitoringState = monitoringState;
    }

    public override WorkerStage Stage => WorkerStage.Core;

    protected override Task InitializeAsync(CancellationToken stoppingToken)
    {
        return Task.CompletedTask;
    }

    protected override async Task ExecuteWorkerAsync(CancellationToken stoppingToken)
    {
        await foreach (var result in _reader.ReadAllAsync(stoppingToken))
        {
            _monitoringState.Apply(result);

            if (result.IsSuccess)
                Logger.LogDebug(
                    "Collected data from device {DeviceId} (kind {Kind}) at {Timestamp}",
                    result.DeviceId,
                    result.Kind,
                    result.Timestamp);
            else
                Logger.LogWarning(
                    "Collection failed for device {DeviceId} (kind {Kind}): {Error}",
                    result.DeviceId,
                    result.Kind,
                    result.Error);
        }
    }
}
