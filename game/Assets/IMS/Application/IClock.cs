using System;

namespace IMS.App
{
    public interface IClock
    {
        long UtcNowSeconds { get; }
    }

    public sealed class SystemClock : IClock
    {
        public long UtcNowSeconds
        {
            get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }
        }
    }

    public sealed class ManualClock : IClock
    {
        public long UtcNowSeconds { get; set; }

        public ManualClock(long initialUtcSeconds = 0L)
        {
            UtcNowSeconds = initialUtcSeconds;
        }

        public void AdvanceSeconds(long deltaSeconds)
        {
            UtcNowSeconds += deltaSeconds;
        }
    }
}
