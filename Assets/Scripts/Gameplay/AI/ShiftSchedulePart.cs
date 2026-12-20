using System;

namespace CavesOfOoo.Core
{
    public readonly struct ShiftWindow
    {
        public readonly int Start, End;
        public ShiftWindow(int start, int end) { Start = start; End = end; }
        public bool Valid => Start >= 0 && End > Start;
        public bool Includes(int tick) => Start <= tick && tick < End;
        public bool Overlaps(ShiftWindow other) => Start < other.End && other.Start < End;
    }

    /// <summary>Principal-owned daily openings for any job. Resolve named
    /// bands when authoring. Accepted windows keep their absolute ticks.
    /// No update loop, observers, implicit renewal or reservation.</summary>
    public sealed class ShiftSchedulePart : Part
    {
        public override string Name => "ShiftSchedule";
        public int FirstStart, Duration, StopBefore;

        public bool TrySetDaily(DayBand band, int duration, int from, int stopBefore)
        {
            if (from < (TurnManager.Active?.LongDayStartTick ?? 0) || band < DayBand.Dawn || band > DayBand.Dark
                || duration <= 0 || duration > WorldClock.DayLengthTicks || from >= stopBefore) return false;
            int delta = (int)band * WorldClock.BandLengthTicks - WorldClock.TickOfDay(from);
            long first = (long)from + (delta < 0 ? delta + WorldClock.DayLengthTicks : delta);
            if (first + duration > stopBefore) return false;
            FirstStart = (int)first;
            StopBefore = stopBefore;
            Duration = duration;
            return true;
        }

        public bool TryOpeningAtOrAfter(int tick, out ShiftWindow opening)
        {
            opening = default;
            if (tick < 0 || FirstStart < 0 || Duration <= 0 || Duration > WorldClock.DayLengthTicks) return false;
            long offset = Math.Max(0L, (long)tick - FirstStart);
            long days = (offset + WorldClock.DayLengthTicks - 1) / WorldClock.DayLengthTicks;
            long start = FirstStart + days * WorldClock.DayLengthTicks;
            if (start + Duration > StopBefore) return false;
            opening = new ShiftWindow((int)start, (int)start + Duration);
            return true;
        }
    }
}
