using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The four bands of the world's day. Surface names; underground
    /// cultures keep the same clock under their own vocabulary — see
    /// <see cref="WorldClock.BandName"/>.
    /// </summary>
    public enum DayBand
    {
        Dawn = 0,
        Height = 1,
        Dusk = 2,
        Dark = 3,
    }

    /// <summary>
    /// Hour bands derived from the one true clock.
    ///
    /// <para><b>There is no second clock.</b> The world's time is
    /// <see cref="TurnManager.TickCount"/> — already advanced ~10 ticks
    /// per player action, +60 by rest (<c>RestSystem.RestClockTurns</c>),
    /// +10 per world-map step (<c>WorldMapTravelCostPart</c>), and
    /// already save-persisted and restored. The calendar only changes
    /// how those ticks are displayed and where the day boundaries fall.
    /// The first observation after loading primes the band silently.
    /// </summary>
    public static class WorldClock
    {
        const int OriginalDayTicks = 1200;
        const string CalendarKey = "WorldClock.LongDayStartTick";
        public const int DayLengthTicks = 12000;
        public const int BandLengthTicks = DayLengthTicks / 4;

        // Content authors can specify partial days and spans longer than a
        // day. Round once at the boundary where calendar data becomes ticks.
        // Legacy content without a percentage can still supply a tick count.
        internal static int DurationTicks(double dayPercent, int legacyTicks = 0)
        {
            if (dayPercent == 0) return legacyTicks;
            double ticks = Math.Round(DayLengthTicks * dayPercent / 100d, MidpointRounding.AwayFromZero);
            return ticks >= 1 && ticks <= int.MaxValue && legacyTicks == 0 ? (int)ticks : -1;
        }

        // Keep the conversion point on this session's world. Older saves
        // have no marker. Preserve their displayed day and fraction of a
        // day without advancing any actor or rewriting absolute deadlines.
        internal static void SaveCalendar(TurnManager turns, Entity owner)
        {
            if (turns != null && owner != null)
                owner.IntProperties[CalendarKey] = turns.LongDayStartTick;
        }

        internal static void LoadCalendar(TurnManager turns, Entity owner)
        {
            if (turns == null) return;
            int now = Math.Max(0, turns.TickCount);
            int start = owner?.GetIntProperty(CalendarKey, now) ?? now;
            turns.LongDayStartTick = start >= 0 && start <= now ? start : now;
        }

        // For old receipts, only ticks actually played on the old calendar
        // have the old scale. Use a long even for a very late campaign.
        static long CalendarTicks(int tick)
        {
            if (tick <= 0) return 0;
            int prior = Math.Min(tick, TurnManager.Active?.LongDayStartTick ?? 0);
            return tick - prior + (long)prior * DayLengthTicks / OriginalDayTicks;
        }

        public static int DayIndex(int tick) => (int)(CalendarTicks(tick) / DayLengthTicks);
        public static int TickOfDay(int tick) => (int)(CalendarTicks(tick) % DayLengthTicks);

        /// <summary>Describe a positive interval using the same day length as the world clock.</summary>
        internal static string DescribeDuration(int ticks)
        {
            if (ticks == DayLengthTicks) return "one day";
            if (ticks % DayLengthTicks == 0) return (ticks / DayLengthTicks) + " days";
            if (ticks == DayLengthTicks / 2) return "half a day";
            if (ticks < DayLengthTicks / 24) return "less than an hour";
            double hours = 24.0 * ticks / DayLengthTicks;
            long rounded = (long)Math.Round(hours, MidpointRounding.AwayFromZero);
            return (hours == rounded ? "" : "about ") + rounded + (rounded == 1 ? " hour" : " hours");
        }

        private static readonly string[] SurfaceNames =
            { "Dawn", "Height", "Dusk", "Dark" };

        /// <summary>
        /// The catacomb vocabulary for the same clock — the villagers'
        /// day is the Patch-Tender's cycle, not the sun's
        /// (catacomb_village_design.md; Felling design §4.2).
        /// </summary>
        private static readonly string[] CatacombNames =
            { "Bright", "Half-Bright", "Dim-Down", "Dark-Watch" };

        /// <summary>Last band observed by <see cref="NotifyPlayerTurnEnd"/>;
        /// null = unprimed (fresh session or post-reset).</summary>
        private static DayBand? _lastBand;

        /// <summary>
        /// The current tick, read from the active TurnManager — the
        /// majority idiom in this codebase (StoryletPart,
        /// ConversationPredicates), and valid earliest during load
        /// because <c>LoadTurnManager</c> re-registers
        /// <see cref="TurnManager.Active"/> before providers rewire.
        /// Zero when no TurnManager exists (EditMode fixtures are
        /// permanently Dawn).
        /// </summary>
        public static int CurrentTick =>
            TurnManager.Active != null ? TurnManager.Active.TickCount : 0;

        /// <summary>Calendar band in the active campaign. Negative ticks read as Dawn.</summary>
        public static DayBand GetBand(int tick) => (DayBand)(TickOfDay(tick) / BandLengthTicks);

        /// <summary>
        /// The band's display vocabulary by depth. Depth ≤ 0 is the
        /// surface set — deliberately including −1, which is what
        /// <c>WorldMap.GetDepth</c> returns for every non-Overworld
        /// zone ID (the world-map zone, test zones): those must read
        /// as surface, never index an array.
        /// </summary>
        public static string BandName(DayBand band, int depth)
        {
            var names = depth > 0 ? CatacombNames : SurfaceNames;
            return names[(int)band];
        }

        /// <summary>
        /// The per-player-turn seam: called from
        /// <c>InputHandler.EndTurnAndProcess</c> AFTER
        /// <c>ZoneTileStateSystem.OnPlayerTurnEnd</c> — never from
        /// inside <c>TurnManager.EndTurn</c> (per-actor TickEnd trap +
        /// turn-divider coupling; sweep hazards 2 and 6).
        ///
        /// <para>First observation primes silently — loading a save or
        /// starting a session must not announce the time of day. After
        /// that, each band change emits ONE <c>turn/BandChanged</c>
        /// record with the endpoints, however many bands the jump
        /// skipped: a jump is one transition, not several.</para>
        /// </summary>
        public static void NotifyPlayerTurnEnd(int tick)
        {
            DayBand band = GetBand(tick);

            if (_lastBand == null)
            {
                _lastBand = band;
                return;
            }

            if (band == _lastBand.Value) return;

            DayBand from = _lastBand.Value;
            _lastBand = band;

            Diag.Record(
                category: "turn",
                kind: "BandChanged",
                payload: new
                {
                    fromBand = from.ToString(),
                    toBand = band.ToString(),
                    tick,
                });
        }

        /// <summary>Clears the last-band priming. New-game bootstrap
        /// needs this because statics survive domain reloads in this
        /// project; the next observation primes silently.</summary>
        public static void Reset()
        {
            _lastBand = null;
        }

        /// <summary>Test alias for <see cref="Reset"/>, matching the
        /// codebase's ResetForTests convention.</summary>
        public static void ResetForTests() => Reset();
    }
}
