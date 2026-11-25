namespace FFXIVSocial.Core;

public sealed class SendCooldown
{
    private readonly TimeProvider time;
    private long? lastSent;

    public SendCooldown(TimeProvider? time = null) => this.time = time ?? TimeProvider.System;

    public double SecondsRemaining(int intervalSeconds) => lastSent is { } last
        ? Math.Max(0, intervalSeconds - time.GetElapsedTime(last).TotalSeconds)
        : 0;

    public void MarkSent() => lastSent = time.GetTimestamp();
}
