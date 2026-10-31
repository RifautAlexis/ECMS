using ECMS.Contracts.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECMS.Communication.Adapters;

internal sealed class CommunicationAdapterResolver
{
    private readonly IServiceProvider _services;

    private readonly IReadOnlyDictionary<
        CommunicationProtocol,
        ICommunicationAdapter> _adapters;

    public CommunicationAdapterResolver(IServiceProvider services,
        IEnumerable<ICommunicationAdapter> adapters)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(adapters);
        _services = services;
        _adapters = adapters.ToDictionary<ICommunicationAdapter, CommunicationProtocol>(a => a.Protocol);
    }

    public ICommunicationAdapter Resolve(
        CommunicationProtocol protocol)
    {
        if (_adapters.TryGetValue(
            protocol,
            out var adapter)) return adapter;

        throw new NotSupportedException(
            $"Protocol '{protocol}' is not supported.");
    }

    public void Configure(
        CommunicationConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var protocolName in configuration.EnabledProtocols)
        {
            var adapter = _services.GetRequiredKeyedService<ICommunicationAdapter>(protocolName);
            if (!string.Equals(
                adapter.Name,
                protocolName,
                StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Communication adapter registered as '{protocolName}' reports the name '{adapter.Name}'.");

            adapter.Configure(configuration);
        }
    }
}
