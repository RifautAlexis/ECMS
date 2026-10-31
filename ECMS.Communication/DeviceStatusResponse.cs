namespace ECMS.Communication;

public sealed record DeviceStatusResponse(
    int DeviceId,
    int Kind,
    DateTimeOffset LastAttemptAt,
    DateTimeOffset? LastSuccessAt,
    object? Data,
    bool IsSuccess);
