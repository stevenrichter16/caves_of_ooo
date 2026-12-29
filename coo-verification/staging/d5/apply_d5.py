N='/Users/steven/coo-verification/clone'
def patch(rel, old, new, count=1):
    p=f'{N}/{rel}'; s=open(p).read(); assert s.count(old)==count, (rel, s.count(old), old[:70]); open(p,'w').write(s.replace(old,new)); print('patched', rel)
R='Assets/Scripts/Gameplay/Settlements/RestSystem.cs'
patch(R, '''        public static bool TryRest(Entity actor, Zone zone, string site, out string blockReason)
        {
            blockReason = null;''', '''        public static bool TryRest(Entity actor, Zone zone, string site, out string blockReason)
            => RestCore(actor, zone, site, RestClockTurns, null, out blockReason);

        /// <summary>D.5 (Docs/DAY-TO-DAY.md): rest until the next band of the day begins (at most
        /// one band), under the same hostile gate and with the same heal. Lets a traveller wait
        /// out the Beating's Height by a fire.</summary>
        public static bool TryRestUntilNextBand(Entity actor, Zone zone, string site, out string blockReason)
        {
            int tick = WorldClock.CurrentTick; if (tick < 0) tick = 0;
            int ticks = WorldClock.BandLengthTicks - tick % WorldClock.BandLengthTicks;
            string until = NextBandName(zone);
            return RestCore(actor, zone, site, ticks, until, out blockReason);
        }

        /// <summary>The name of the band that begins next, in the zone's vocabulary.</summary>
        public static string NextBandName(Zone zone)
        {
            int tick = WorldClock.CurrentTick; if (tick < 0) tick = 0;
            var next = (DayBand)(((int)WorldClock.GetBand(tick) + 1) % 4);
            return WorldClock.BandName(next, WorldMap.GetDepth(zone?.ZoneID));
        }

        private static bool RestCore(Entity actor, Zone zone, string site, int clockTicks, string until, out string blockReason)
        {
            blockReason = null;''')
patch(R, '''            TurnManager.Active?.AdvanceClock(RestClockTurns);
            MessageLog.Add(healed > 0
                ? $"You rest by the {site}. ({healed} HP restored; time passes.)"
                : $"You rest by the {site}. Time passes.");
            if (Diag.IsChannelEnabled("furniture"))
            {
                Diag.Record(category: "furniture", kind: "Rested",
                    actor: actor,
                    payload: new { site, healed, clockAdvanced = RestClockTurns });
            }''', '''            TurnManager.Active?.AdvanceClock(clockTicks);
            if (until == null)
                MessageLog.Add(healed > 0
                    ? $"You rest by the {site}. ({healed} HP restored; time passes.)"
                    : $"You rest by the {site}. Time passes.");
            else
                MessageLog.Add(healed > 0
                    ? $"You rest by the {site} until {until}. ({healed} HP restored.)"
                    : $"You rest by the {site} until {until}.");
            if (Diag.IsChannelEnabled("furniture"))
            {
                Diag.Record(category: "furniture", kind: until == null ? "Rested" : "RestedUntil",
                    actor: actor,
                    payload: new { site, healed, clockAdvanced = clockTicks, until });
            }''')
C='Assets/Scripts/Gameplay/Settlements/CampfirePart.cs'
patch(C, '''                actions?.AddAction("Rest", "rest", "RestAtCampfire", 'r', 20);
                return true;''', '''                actions?.AddAction("Rest", "rest", "RestAtCampfire", 'r', 20);
                // D.5 (Docs/DAY-TO-DAY.md): or wait out the rest of this band of the day.
                actions?.AddAction("RestUntil", "rest until " + RestSystem.NextBandName(SettlementRuntime.ActiveZone), "RestUntilAtCampfire", 'u', 19);
                return true;''')
patch(C, '''                if (e.GetStringParameter("Command") != "RestAtCampfire") return true;
                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null) return true;

                Zone zone = e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone;
                RestSystem.TryRest(actor, zone, "campfire", out _);''', '''                string command = e.GetStringParameter("Command");
                if (command != "RestAtCampfire" && command != "RestUntilAtCampfire") return true;
                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null) return true;

                Zone zone = e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone;
                if (command == "RestAtCampfire") RestSystem.TryRest(actor, zone, "campfire", out _);
                else RestSystem.TryRestUntilNextBand(actor, zone, "campfire", out _);''')
G='Assets/Scripts/Gameplay/World/BeatingGlareSystem.cs'
patch(G, '        private static int _exposure;\n', '''        private static int _exposure;
        /// <summary>D.5: the Height band (by index since tick 0) in which the warning was last given.</summary>
        private static int _warnedHeight = -1;
        public const string Warning = "The sun is at its height. Bare-headed in this glare you will be parched: cover your head, drink, or wait for dusk.";
''')
patch(G, '        public static void Reset() => _exposure = 0;', '        public static void Reset() { _exposure = 0; _warnedHeight = -1; }')
patch(G, '''            if (HasHeadCover(player)) { _exposure = 0; return; }

            _exposure++;''', '''            if (HasHeadCover(player)) { _exposure = 0; return; }

            // D.5 (Docs/DAY-TO-DAY.md): the rule is told before it bites — once per Height,
            // the first turn the glare finds the player bare-headed outdoors in the Beating.
            int heightIndex = tick / WorldClock.BandLengthTicks;
            if (_warnedHeight != heightIndex)
            {
                _warnedHeight = heightIndex;
                MessageLog.Add(Warning);
                if (Diag.IsChannelEnabled("effect")) Diag.Record("effect", "GlareWarned", target: player, payload: new { zoneID = zone.ZoneID, tick });
            }
            _exposure++;''')
print('D.5 applied')
