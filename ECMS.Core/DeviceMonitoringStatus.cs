namespace ECMS.Core;

public sealed record DeviceMonitoringStatus(
    int DeviceId,
    int Kind,
    DateTimeOffset LastAttemptAt,
    DateTimeOffset? LastSuccessAt,
    object? Data,
    bool IsSuccess,
    string? Error);
