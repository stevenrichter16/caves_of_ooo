using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class DesignLabFieldPlayer
    {
        const string CaveFixture = "Ordinary N/Classic seed64 start and original equipped dagger. At most three nearest ordinary Spread depth12 tier5 caves inspected in fixed distance/y/x order: natural apex/pack habitat, after retained failed depth6 acquisition. One disclosed approach transfer beside an actual generated sound-hunter; terrain, all creature goals, wandering, speed115, hearing window1, inventories and RNG are not edited. Other creatures remain within hearing distance; only approaches with a hostile within three cells are excluded. One no-throw wait is a nonmatched baseline. Exact-owner reader/inventory host entry is scripted; native keys read, aim, throw, wait, walk, pick up, F5 and F6. Recovery may be abandoned when the current route becomes unsafe; no supplied light, hush strips or replacements.";
        const string CaveCanVerify = "A real generated creature's response to an ordinary starter weapon, paid reaction latency and attempted retrieval under actual scheduler/terrain, visible guides, exact weapon custody across F5/F6. A failed/unsafe retrieval is retained as a cost, not converted to a pass for recovery.";
        const string CaveCannotVerify = "No full surface-to-cave journey, exhaustive seed coverage, matched RNG counterfactual, human comprehension/enjoyment or general cave balance. The no-throw and throw observations differ in time and RNG state. Source selection sees the generated world and is not a player's discovery process.";
        Cell caveApproach, caveLanding;
        int caveRecoveryDX, caveRecoveryDY;

        IEnumerator RunGeneratedCave(Entity dagger)
        {
            var source = FindGeneratedCave();
            string hunterId = hunter.ID, initialConfiguration = CaveConfiguration();
            var originalHunter = hunter;
            observations.Add(new { phase = "generated-cave-selection", zone = source.ZoneID, hunterId,
                hunterAt = source.GetEntityPosition(hunter), approach = new[] { caveApproach.X, caveApproach.Y },
                landing = new[] { caveLanding.X, caveLanding.Y }, configuration = initialConfiguration, residents = CaveRoster(source),
                boundary = "Selection is assisted. All generated terrain and creatures are retained unchanged; only the player is transferred." });
            Transfer(source, caveApproach); yield return Settled();
            Require(Zone.GetEntityCell(hunter)?.IsVisible == true && caveLanding.IsVisible, "natural current sight supports reader and visible ground throw");
            Check("cave_generated_untouched_hunter", hunter == originalHunter && CaveConfiguration() == initialConfiguration
                && hunter.GetPart<BrainPart>().Wanders && hunter.GetPart<BrainPart>().WandersRandomly
                && hunter.GetStatValue("Speed") == 115 && hunter.GetPart<HuntsBySoundPart>().Window == 1);
            yield return Capture("cave-01-generated-approach");
            yield return ReadDaggerGuidance(dagger); yield return ReadHunterGuidance();

            int baselineTick = input.TurnManager.TickCount; var baselinePosition = Zone.GetEntityPosition(hunter);
            yield return Tap(Key.Period); yield return Settled();
            observations.Add(new { phase = "generated-cave-no-throw-observation", beforeTick = baselineTick, afterTick = input.TurnManager.TickCount,
                before = baselinePosition, after = Zone.GetEntityPosition(hunter), target = hunter.GetPart<BrainPart>().Target?.ID,
                goal = hunter.GetPart<BrainPart>().PeekGoal()?.GetType().Name, energy = input.TurnManager.GetEnergy(hunter), configuration = CaveConfiguration(), residents = CaveRoster(Zone),
                caveat = "One ordinary wait, not an RNG-matched counterfactual. Natural wandering is retained." });
            Check("cave_no_throw_baseline_observed", input.TurnManager.TickCount > baselineTick && CaveConfiguration() == initialConfiguration
                && FindOwned(daggerId) == dagger && Player.GetStatValue("Hitpoints") > 0);
            yield return Capture("cave-02-natural-idle-after-wait");

            Require(caveLanding.IsVisible && SafeCell(Zone, caveLanding), "original empty landing remains lawful after baseline world response");
            soundX = caveLanding.X; soundY = caveLanding.Y;
            var trace = ThrowTrajectory.Trace(Zone, Player, dagger, ThrowIntent.Ground(soundX, soundY), HandlingService.GetThrowRange(Player, dagger), true);
            Require(trace.RestCell == caveLanding && trace.HitEntity == null, "actual visible throw has no intervening victim or collision");
            yield return InventoryChoice(dagger, "throw", "cave-03-original-weapon-menu", "ThrowTargeting");
            yield return SelectGroundAim();
            var cursor = (WorldCursorState)Field(input, "_worldCursorState");
            for (int n = 0; cursor.X != soundX || cursor.Y != soundY; n++)
            { Require(n < 30, "bounded native cave throw aim"); yield return Tap(cursor.X < soundX ? Key.RightArrow : cursor.X > soundX ? Key.LeftArrow : cursor.Y < soundY ? Key.DownArrow : Key.UpArrow); }
            RequireGroundPreview(soundX, soundY);
            yield return Capture("cave-04-visible-empty-ground-aim");
            int throwTick = input.TurnManager.TickCount; var beforeThrow = Zone.GetEntityPosition(hunter);
            yield return Tap(Key.Enter); yield return Settled();
            var ground = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == daggerId);
            bool heard = SoundValue("SoundZoneID")?.ToString() == Zone.ZoneID && SoundValue("SoundX").ToString() == soundX.ToString()
                && SoundValue("SoundY").ToString() == soundY.ToString();
            int waits = 0;
            while (Zone.GetEntityPosition(hunter) == beforeThrow && waits < 2 && Player.GetStatValue("Hitpoints") > 20)
            { waits++; yield return Tap(Key.Period); yield return Settled(); }
            observations.Add(new { phase = "generated-cave-clatter-outcome", heard, waits, beforeTick = throwTick, afterTick = input.TurnManager.TickCount,
                before = beforeThrow, after = Zone.GetEntityPosition(hunter), sound = SoundSnapshot(), target = hunter.GetPart<BrainPart>().Target?.ID,
                hp = Player.GetStatValue("Hitpoints"), item = ground?.ID, itemAt = ground == null ? (-1,-1) : Zone.GetEntityPosition(ground),
                configuration = CaveConfiguration(), residents = CaveRoster(Zone), interpretation = "Displacement is observed alongside the accepted landing memory; comparison with earlier wandering is nonmatched. Natural pack or living-prey responses may make it unhelpful." });
            Check("cave_throw_committed_same_dagger", heard && ground == dagger && FindOwned(daggerId) == null
                && Zone.GetEntityCell(ground) == caveLanding && input.TurnManager.TickCount > throwTick && CaveConfiguration() == initialConfiguration);
            yield return Capture("cave-05-generated-response-and-weapon-cost");

            int recoveryStart = input.TurnManager.TickCount, hpBeforeRecovery = Player.GetStatValue("Hitpoints");
            string recoveryOutcome = "not-attempted";
            int steps = 0;
            for (; steps < 2; steps++)
            {
                var next = Zone.GetCell(At.X + caveRecoveryDX, At.Y + caveRecoveryDY);
                if (!SafeCell(Zone, next) || !next.IsVisible || Player.GetStatValue("Hitpoints") <= 20
                    || Zone.GetReadOnlyEntities().Any(e => e.HasTag("Creature") && e != Player && FactionManager.IsHostile(e, Player)
                        && SpatialQuery.DistanceToCell(Zone, e, next.X, next.Y) <= 1))
                { recoveryOutcome = "abandoned-current-route-unsafe"; break; }
                yield return Tap(Direction(caveRecoveryDX, caveRecoveryDY)); yield return Settled();
                if (At != next) { recoveryOutcome = "native-step-refused"; break; }
            }
            ground = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == daggerId);
            if (ground != null && Zone.GetEntityCell(ground) == At && Player.GetStatValue("Hitpoints") > 20)
            {
                yield return Tap(Key.G);
                if (State == "PickupOpen") yield return Tap(Key.Tab);
                yield return CloseNormal(); yield return Settled();
                recoveryOutcome = FindOwned(daggerId) != null ? "recovered-original-dagger" : "native-pickup-refused";
            }
            if (recoveryOutcome == "not-attempted") recoveryOutcome = "landing-not-reached-within-two-steps";
            bool recovered = FindOwned(daggerId) != null;
            observations.Add(new { phase = "generated-cave-recovery-attempt", recoveryOutcome, recovered, steps,
                beforeTick = recoveryStart, afterTick = input.TurnManager.TickCount, hpBeforeRecovery, hpAfterRecovery = Player.GetStatValue("Hitpoints"),
                hunterAt = Zone.GetEntityPosition(hunter), target = hunter.GetPart<BrainPart>().Target?.ID, residents = CaveRoster(Zone),
                cost = "At most two ordinary movement actions then one native pickup; abandoned unsafe routes leave the exact weapon behind." });
            Check("cave_recovery_result_accounted", Player.GetStatValue("Hitpoints") > 0
                && Zone.GetReadOnlyEntities().Count(e => e.ID == daggerId) + (FindOwned(daggerId) == null ? 0 : 1) == 1
                && (recovered ? recoveryOutcome == "recovered-original-dagger" : recoveryOutcome != "recovered-original-dagger"));
            yield return Capture("cave-06-recovery-outcome");
            if (recovered) { yield return Tap(Key.I); yield return Capture("cave-07-actual-recovered-inventory"); yield return Tap(Key.Escape); yield return Settled(); }
            var oldHunter = hunter; string memory = SoundSnapshot(); int hpSaved = Player.GetStatValue("Hitpoints");
            yield return SaveReload("cave-08-restored-exact-custody");
            Check("cave_saved_graph_retains_exact_weapon", hunter != oldHunter && hunter.ID == hunterId && CaveConfiguration() == initialConfiguration
                && SoundSnapshot() == memory && Player.GetStatValue("Hitpoints") == hpSaved
                && (FindOwned(daggerId) != null) == recovered
                && Zone.GetReadOnlyEntities().Count(e => e.ID == daggerId) + (FindOwned(daggerId) == null ? 0 : 1) == 1);
        }

        Zone FindGeneratedCave()
        {
            var origin = WorldMap.FromZoneID(Zone.ZoneID);
            var addresses = (from y in Enumerable.Range(0, WorldMap.Height) from x in Enumerable.Range(0, WorldMap.Width)
                let id = WorldMap.ToZoneID(x, y, 12)
                let plan = UndergroundLayoutPlan.Select(Manager.WorldSeed, id, Manager.WorldMap.GetBiome(x,y), Manager.WorldMap.GetPOI(x,y), Manager.Factory)
                where plan.IsOrdinaryColumn && plan.SurfaceBiome == BiomeType.Spread && ZoneTierPolicy.TierFor(id) == 5
                orderby Math.Abs(x-origin.x)+Math.Abs(y-origin.y), y, x select id).Take(3).ToArray();
            foreach (var id in addresses)
            {
                var zone = Manager.GetZone(id);
                var candidates = zone.GetReadOnlyEntities().Where(e => e.HasPart<HuntsBySoundPart>() && !CombatSystem.IsDeathHandled(e)
                    && e.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true)
                    .OrderBy(e => zone.GetEntityCell(e).Y).ThenBy(e => zone.GetEntityCell(e).X)
                    .ThenBy(e => e.BlueprintName, StringComparer.Ordinal).ToArray();
                observations.Add(new { phase = "generated-cave-screen", zone = id, tier = ZoneTierPolicy.TierFor(id), residents = CaveRoster(zone), candidates = candidates.Select(e => e.ID).ToArray(),
                    upStairs = zone.GetReadOnlyEntities().Count(e => e.HasPart<StairsUpPart>()) });
                foreach (var actor in candidates)
                {
                    if (!FactionManager.IsHostile(actor,Player) || actor.GetPart<BrainPart>() is not { Wanders:true, WandersRandomly:true }) continue;
                    var at = zone.GetEntityCell(actor);
                    foreach (var direction in new[] { (x:1,y:0), (x:-1,y:0), (x:0,y:1), (x:0,y:-1) })
                    {
                        var approach = zone.GetCell(at.X + direction.x*4, at.Y + direction.y*4);
                        var mid = zone.GetCell(at.X + direction.x*5, at.Y + direction.y*5);
                        var landing = zone.GetCell(at.X + direction.x*6, at.Y + direction.y*6);
                        if (!SafeCell(zone,approach) || !SafeCell(zone,mid) || !SafeCell(zone,landing)
                            || !AIHelpers.HasLineOfSight(zone,at.X,at.Y,landing.X,landing.Y)) continue;
                        if (zone.GetReadOnlyEntities().Any(e => e != actor && e.HasTag("Creature") && FactionManager.IsHostile(e, Player)
                            && SpatialQuery.DistanceToCell(zone,e,approach.X,approach.Y) <= 3)) continue;
                        hunter = actor; caveApproach = approach; caveLanding = landing;
                        caveRecoveryDX = direction.x; caveRecoveryDY = direction.y; return zone;
                    }
                }
            }
            throw new InvalidOperationException("No eligible actual sound-hunter geometry in the predeclared three nearest ordinary Spread depth12 tier5 caves. No reroll, hunter creation or terrain clearing.");
        }
        object CaveRoster(Zone zone) => zone.GetReadOnlyEntities().Where(e => e.HasTag("Creature") && e != Player)
            .OrderBy(e => e.ID, StringComparer.Ordinal).Select(e => new { id = e.ID, blueprint = e.BlueprintName,
                at = zone.GetEntityPosition(e), hp = e.GetStatValue("Hitpoints"), speed = e.GetStatValue("Speed"),
                target = e.GetPart<BrainPart>()?.Target?.ID, goal = e.GetPart<BrainPart>()?.PeekGoal()?.GetType().Name,
                soundHunter = e.HasPart<HuntsBySoundPart>() }).ToArray();
        string CaveConfiguration() => JsonConvert.SerializeObject(new {
            hunter.BlueprintName, speed = hunter.GetStatValue("Speed"), hunter.GetPart<BrainPart>().Wanders,
            hunter.GetPart<BrainPart>().WandersRandomly, hunter.GetPart<BrainPart>().SightRadius,
            hunter.GetPart<BrainPart>().FleeThreshold, hunter.GetPart<HuntsBySoundPart>().Window });

        IEnumerator ReadDaggerGuidance(Entity dagger)
        {
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            yield return InventoryChoice(dagger, "examine_item", "reader-dagger-menu", "AnnouncementOpen");
            yield return ReadGuidancePages("reader-dagger-clatter", "clatter", "native_dagger_guidance_readable", tick, energy);
        }
        IEnumerator ReadHunterGuidance()
        {
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            yield return WorldChoice(hunter, "Examine", "reader-hunter-menu", "AnnouncementOpen");
            yield return ReadGuidancePages("reader-hunter-hearing", "clatter", "native_hunter_guidance_readable", tick, energy);
        }
        IEnumerator ReadGuidancePages(string label, string phrase, string check, int tick, int energy)
        {
            Require(State == "AnnouncementOpen" && input.AnnouncementUI.IsOpen, "actual presented Examine reader");
            var lines = new List<string>();
            for (int mode = 0; mode < 2; mode++)
            {
                int pages = input.AnnouncementUI.PageCount; Require(pages > 0 && pages <= 12, "bounded actual reader pagination");
                for (int page = 0; page < pages; page++)
                {
                    var visible = input.AnnouncementUI.VisibleLines.ToArray(); lines.AddRange(visible);
                    if (page == 0 || visible.Any(line => line.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0))
                        yield return Capture(label + "-" + mode + "-" + page);
                    if (page + 1 < pages) yield return Tap(Key.RightArrow);
                }
                if (mode == 0 && input.AnnouncementUI.Document?.HasDetails == true) yield return Tap(Key.Tab); else break;
            }
            string text = string.Join(" ", lines);
            observations.Add(new { phase = label, text, evidence = "Actually visited overview/details pages via native keys. This establishes a displayed clue, not human comprehension." });
            yield return CloseNormal();
            Check(check, text.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0 && input.TurnManager.TickCount == tick
                && input.TurnManager.GetEnergy(Player) == energy);
        }
        IEnumerator CloseNormal()
        {
            for (int n = 0; State != "Normal" && n < 6; n++) yield return Tap(Key.Escape);
            Require(State == "Normal", "native Escape returns to ordinary play");
        }
    }
}
