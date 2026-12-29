from pathlib import Path
r=Path(__file__).parent
s,c,h,b,g,t,x=map(Path,(r/'owned').read_text().splitlines())
def replace(f,*pairs):
 txt=f.read_text()
 for src,dst in pairs:
  assert txt.count(src)==1,(f,src)
  txt=txt.replace(src,dst)
 f.write_text(txt)
key='        private static bool TryRestFor('
replace(s,(key,'''        // A change of light can come sooner than a normal rest. Quote the
        // same interval the command will use, in the local clock's vocabulary.
        internal static string WakeName(Zone zone, int tick, int advance) =>
            tick < 0 || advance <= 0 || tick > int.MaxValue - advance ? null
            : WorldClock.BandName(WorldClock.GetBand(tick + advance), WorldMap.GetDepth(zone?.ZoneID));

        internal static string RestLabel(string verb, Zone zone, bool nextBand = false, bool free = false)
        {
            int tick = TurnManager.Active?.TickCount ?? -1;
            int advance = nextBand ? NextBandAdvance(tick) : RestClockTurns;
            string wake = WakeName(zone, tick, advance);
            string action = nextBand ? verb + " until " + (wake ?? "the next time of day") : verb;
            if (wake == null) return free ? action + " (free)" : action;
            return action + " (" + (free ? "free, " : "") + WorldClock.DescribeDuration(advance) + ")";
        }

'''+key))
replace(c,('"Rest", "rest", "RestAtCampfire"', '"Rest", RestSystem.RestLabel("rest", queryingZone), "RestAtCampfire"'),('"RestNextBand", "rest until the next time of day", "RestUntilNextBand"','"RestNextBand", RestSystem.RestLabel("rest", queryingZone, nextBand: true),\n                    "RestUntilNextBand"'))
replace(b,('"Sleep", "sleep in bed", RestCommand','"Sleep", RestSystem.RestLabel("sleep", zone), RestCommand'),('"SleepNextBand", "sleep until the next time of day", NextBandCommand,', '"SleepNextBand", RestSystem.RestLabel("sleep", zone, nextBand: true),\n                NextBandCommand,'))
replace(g,('''                actions.AddAction("RestGuest", "rest in the guest bed (free)", MorrowfastQuests.RestCommand, 's', 20);
                actions.AddAction("RestGuestNextBand", "rest until the next time of day (free)", MorrowfastQuests.RestNextBandCommand, 'n', 19);''','''                var zone = e.GetParameter<Zone>("Zone") ?? ParentEntity?.SpatialZone;
                actions.AddAction("RestGuest", RestSystem.RestLabel("rest in the guest bed", zone, free: true),
                    MorrowfastQuests.RestCommand, 's', 20);
                actions.AddAction("RestGuestNextBand", RestSystem.RestLabel("rest", zone, nextBand: true, free: true),
                    MorrowfastQuests.RestNextBandCommand, 'n', 19);'''))
replace(h,('WorldClock.BandName(WorldClock.GetBand(clock.TickCount + advance), WorldMap.GetDepth(zone?.ZoneID))','RestSystem.WakeName(zone, clock.TickCount, advance) ?? "the next time of day"'),('''            string hint = command == BandCommand
                ? "Sleeps to the next time of day. You heal; the fire burns what it can and may go out."
                : "Sleep beside the fire for a night. You heal and bleeding stops; the fire burns fuel while you sleep.";''','''            string duration = WorldClock.DescribeDuration(ticks);
            string hint = command == BandCommand
                ? $"Rest until the next time of day ({duration}). You heal. The fire uses fuel and may go out."
                : $"Rest for {duration}. You heal and bleeding stops. The fire uses fuel.";'''))
