namespace ECMS.Contracts.Configuration;

public sealed class CommunicationConfiguration(
    string[] enabledProtocols,
    HttpCommunicationConfiguration? http,
    SnmpCommunicationConfiguration? snmp
)
{
    public static readonly string[] AllowedProtocolNames =
    [
        "Http", "Snmp"
    ];

    public string[] EnabledProtocols { get; } = enabledProtocols;
    public HttpCommunicationConfiguration? Http { get; } = http;
    public SnmpCommunicationConfiguration? Snmp { get; } = snmp;
}

public sealed record HttpCommunicationConfiguration(
    string ListenUrl
);

public sealed record SnmpCommunicationConfiguration(
    string ListenUrl
);
