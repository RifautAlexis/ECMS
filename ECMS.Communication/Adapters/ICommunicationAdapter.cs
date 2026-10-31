using ECMS.Contracts.Configuration;

namespace ECMS.Communication.Adapters;

public interface ICommunicationAdapter
{
    string Name { get; }

    Task InitializeAsync(CancellationToken cancellationToken);

    Task StartAsync(CancellationToken cancellationToken);

    Task ExecuteAsync(CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}
