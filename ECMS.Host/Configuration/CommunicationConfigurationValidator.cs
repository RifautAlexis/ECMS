using System.Text.Json;
using ECMS.Contracts.Configuration;

namespace ECMS.Host.Configuration;

public static class CommunicationConfigurationValidator
{
    public static void ValidateCommunication(JsonElement communication,
        List<string> errors)
    {
        var enabledProtocols = new HashSet<string>(StringComparer.Ordinal);

        var httpEnabled = false;
        var smnpEnabled = false;

        // Validate enabledProtocols
        if (!communication.TryGetProperty(
            "enabledProtocols",
            out var protocols))
        {
            errors.Add("Missing required property 'communication.enabledProtocols'.");
        }
        else if (protocols.ValueKind != JsonValueKind.Array)
        {
            errors.Add("'communication.enabledProtocols' must be an array.");
        }
        else if (protocols.GetArrayLength() == 0)
        {
            errors.Add("'communication.enabledProtocols' must not be empty.");
        }
        else
        {
            var index = 0;

            foreach (var protocol in protocols.EnumerateArray())
            {
                var name = protocol.ValueKind == JsonValueKind.String
                    ? protocol.GetString()
                    : null;

                if (string.IsNullOrWhiteSpace(name))
                {
                    errors.Add($"'communication.enabledProtocols[{index}]' must be a non-empty string.");
                }
                else if (!CommunicationConfiguration.AllowedProtocolNames.Contains(name))
                {
                    errors.Add(
                        $"'communication.enabledProtocols[{index}]' names an unsupported protocol '{name}'.");
                }
                else
                {
                    if (!enabledProtocols.Add(name))
                        errors.Add($"'communication.enabledProtocols' contains duplicate protocol '{name}'.");

                    switch (name)
                    {
                        case "Http":
                            httpEnabled = true;
                            break;
                        case "Snmp":
                            smnpEnabled = true;
                            break;
                    }
                }

                index++;
            }
        }

        // Validate http configuration if enabled
        if (httpEnabled)
            ValidateHttp(
                communication,
                errors);
        if (smnpEnabled)
            ValidateSnmp(
                communication,
                errors);
    }

    private static void ValidateHttp(JsonElement communication,
        List<string> errors)
    {
        if (!communication.TryGetProperty(
            "http",
            out _))
        {
            errors.Add("Missing required property 'communication.http'.");
            return;
        }

        if (!ValidatorHelpers.TryGetObject(
            communication,
            "http",
            errors,
            out var http))
            return;

        if (!ValidatorHelpers.TryGetString(
            http,
            "listenUrl",
            "communication.http",
            errors,
            out var listenUrl))
            return;

        if (!Uri.TryCreate(
                listenUrl,
                UriKind.Absolute,
                out var uri)
         || uri.Scheme != Uri.UriSchemeHttp
         || string.IsNullOrWhiteSpace(uri.Host)
         || uri.UserInfo.Length > 0
         || uri.AbsolutePath != "/"
         || uri.Query.Length > 0
         || uri.Fragment.Length > 0)
            errors.Add(
                "'communication.http.listenUrl' must be an absolute HTTP URL without credentials, a path, query, or fragment (for example, 'http://0.0.0.0:5080').");
    }

    private static void ValidateSnmp(JsonElement communication,
        List<string> errors)
    {
        if (!communication.TryGetProperty(
            "snmp",
            out _))
        {
            errors.Add("Missing required property 'communication.snmp'.");
            return;
        }

        if (!ValidatorHelpers.TryGetObject(
            communication,
            "snmp",
            errors,
            out var snmp))
            return;

        ValidatorHelpers.TryGetString(
            snmp,
            "listenUrl",
            "communication.snmp",
            errors,
            out var listenUrl);
    }
}
