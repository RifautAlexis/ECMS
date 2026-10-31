using ECMS.Contracts.Configuration;

namespace ECMS.Communication.Adapters;

public class SnmpAdapter : ICommunicationAdapter
{
    public string Name => CommunicationConfiguration.AllowedProtocolNames
        [1]; // "Snmp" => To Improve: use nameof(SnmpAdapter) or a constant

    public void Configure(
        CommunicationConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        Console.WriteLine("SNMP protocol is enabled but its implementation is missing.");
    }
}
