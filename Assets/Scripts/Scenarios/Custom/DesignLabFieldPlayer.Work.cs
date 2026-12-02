using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    [Serializable]
    public sealed class DesignLabWorkFixture
    {
        public int seed, depth, tier, checkpointTick, playerX, playerY, boneQuantity;
        public string phase, checkpointFile, checkpointSha256, checkpointZone, playerId;
        public string strategy = "throw-wait-clear-work";
        public Site site;
        public Point sourceAt;
        public object acquisition;
        [Serializable] public sealed class Point { public int x, y; }
        [Serializable] public sealed class Site
        {
            public string zone, source, holder, reagent, hunter, bone, dagger, stair;
            public int x, y, bx, by, sx, sy, lx, ly, stock, boneUnits;
        }
        public void Validate()
        {
            bool quiet=phase=="quiet-work";
            if ((seed != 66 && seed != 67) || ((depth != 9 || tier != 4) && (depth != 12 || tier != 5))
                || (phase != "acquisition"&&!quiet) || site == null || sourceAt == null
                || (quiet ? depth!=9||tier!=4||!string.IsNullOrEmpty(site.hunter)||acquisition==null
                    ||(strategy!="direct-work"&&strategy!="unnecessary-throw-work")
                    :strategy != "direct-work" && strategy != "wait-six-work" && strategy != "throw-wait-clear-work"))
                throw new InvalidOperationException("Work witness needs a reserved acquisition or quiet-work recipe and its declared production strategy.");
            if (string.IsNullOrWhiteSpace(checkpointFile) || checkpointFile != Path.GetFileName(checkpointFile)
                || checkpointFile.IndexOfAny(new[] { '/', '\\' }) >= 0 || !checkpointFile.EndsWith(".bin", StringComparison.Ordinal)
                || checkpointSha256 == null || checkpointSha256.Length != 64 || checkpointSha256.Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("Work checkpoint needs a clone-local basename and SHA256.");
            if (new[] { playerId, checkpointZone, site.zone, site.source, site.holder, site.reagent, site.bone, site.dagger, site.stair }.Any(string.IsNullOrWhiteSpace)
                ||(!quiet&&string.IsNullOrWhiteSpace(site.hunter))
                || checkpointZone != site.zone || WorldMap.FromZoneID(site.zone).z != depth || checkpointTick < 0
                || site.stock <= 0 || site.stock > SourceStockPart.MaxCapacity || site.boneUnits <= 0 || (!quiet&&boneQuantity != site.boneUnits)
                || playerX != site.bx || playerY != site.by
                || new[] { (playerX, playerY), (site.x, site.y), (site.sx, site.sy), (site.lx, site.ly), (sourceAt.x, sourceAt.y) }
                    .Any(p => p.Item1 < 0 || p.Item2 < 0 || p.Item1 >= Zone.Width || p.Item2 >= Zone.Height))
                throw new InvalidOperationException("Work recipe must name exact generated owners and its declared depth/tier acquisition/stock objective.");
        }
    }

    public sealed partial class DesignLabFieldPlayer
    {
        string WorkFixtureDescription => IsQuietWork ? QuietWorkFixtureDescription : "Reserved seed66/67 generated cold-work acquisition checkpoint. Verified isolated import and native boot C, followed by actual ground pickup; one graph is retained. The initial approach and exact-source C/inventory menu host entries are assisted. Menu row/option selection, throw, waits, walking, ascent and F5/F6 use native keys. Full generated-map/body knowledge assists route replanning. Authored production PaleStalker/Matriarch hearing Window10 is retained; no actor, stock, gear, goal or RNG edits. After throwing, walking starts immediately: a shared eight-wait budget gates only the next approach cell against the currently visible hunter's hearing radius, then gates the work cell before each shave. Pickup preparation is separate; work/retreat is bounded at32 paid actions, followed by one actual ascent action, with scheduler overshoots retained as failures.";
        string WorkCanVerify => IsQuietWork ? QuietWorkCanVerify : "Actual loose-Bone acquisition, one-unit throw with remaining-unit custody, finite shared-source work through the original dagger, generated retreat/ascent, and exact harvested-stock/Bone/dagger custody through in-session F5/F6. A native replay transfers a declared policy; it does not alone establish comparative usefulness.";
        const string WorkCannotVerify = "No uncoached discovery, full surface journey, matched-RNG counterfactual, general encounter frequency/balance, fresh-process Continue, human comprehension or enjoyment. Production load normalizes the saved graph and resets AI RNG. Hidden hunters are never treated as observed clearance. No retry or replacement site after refusal.";
        DesignLabWorkFixture workFixture;
        int workBasePaid, workLimit = 8, workWaits;
        string workThrownId;
        Entity workActor;
        bool workClatterAccepted;
        sealed class WorkClatterReceipt { public int x, y, tick; }
        DesignLabWorkFixture.Site WorkSite => workFixture.site;

        IEnumerator RunGeneratedWork()
        {
            yield return ResumeVerifiedCheckpoint(workFixture.checkpointFile, workFixture.checkpointSha256, workFixture, "work");
            workActor=Player;
            Require(Manager.WorldSeed == workFixture.seed && Player.ID == workFixture.playerId && Zone.ZoneID == workFixture.checkpointZone
                && input.TurnManager.TickCount == workFixture.checkpointTick && At.X == workFixture.playerX && At.Y == workFixture.playerY,
                "native resume retains exact scheduled acquisition identity, place and clock");
            Require(ZoneTierPolicy.TierFor(Zone.ZoneID) == workFixture.tier && input.TurnManager.WaitingForInput && input.TurnManager.CurrentActor == Player,
                "declared cave tier and ordinary scheduler are ready before pickup");
            var sourceAddress = WorldMap.FromZoneID(Zone.ZoneID);
            var plan = UndergroundLayoutPlan.Select(Manager.WorldSeed, Zone.ZoneID,
                Manager.WorldMap.GetBiome(sourceAddress.x, sourceAddress.y), Manager.WorldMap.GetPOI(sourceAddress.x, sourceAddress.y), Manager.Factory);
            Require(plan.IsOrdinaryColumn && plan.SurfaceBiome == BiomeType.Spread,
                "loaded work site is an ordinary Spread cave at its reserved depth and tier");
            daggerId = WorkSite.dagger; var dagger = FindOwned(daggerId); var source = Zone;
            hunter = WorkEntity(source, WorkSite.hunter);
            Require(dagger?.BlueprintName == "Dagger" && (IsQuietWork ? !source.GetReadOnlyEntities().Any(e=>e.HasPart<HuntsBySoundPart>()) : hunter?.GetPart<HuntsBySoundPart>() != null)
                && source.GetReadOnlyEntities().Where(e => e.HasPart<HuntsBySoundPart>()).All(e => e.GetPart<HuntsBySoundPart>().Window == 10),
                "original dagger and declared quiet or production-hearing encounter are present");
            var resource = WorkEntity(source, WorkSite.source); var resourceCell = source.GetEntityCell(resource);
            Require(resourceCell != null && resourceCell.X == workFixture.sourceAt.x && resourceCell.Y == workFixture.sourceAt.y,
                "exact generated work source remains at its recorded cell");
            Check("work_scheduled_classic_checkpoint_resumed", Player.GetProperty(StartingBuildService.PropertyName) == "classic" && !DebugInvincibility.IsEnabled(Player));
            var bone = IsQuietWork ? FindOwned(WorkSite.bone) : WorkEntity(source, WorkSite.bone);
            if(IsQuietWork)yield return VerifyQuietWorkPreparation(bone,source);
            else
            {
                Require(bone?.BlueprintName == "Bone" && source.GetEntityCell(bone) == At && FindOwned(WorkSite.bone) == null
                    && Units(bone) == WorkSite.boneUnits, "actual recorded loose Bone waits at the acquisition cell");
                yield return Capture("work-01-before-actual-pickup");
            }
            Require(Diag.IsRecordEnabled("turn", "End"), "player turn diagnostics are available");
            accessPaid = 0; accessTrace = Diag.Snapshot(1).LastOrDefault().TraceId;
            Require(!string.IsNullOrEmpty(accessTrace), "work paid-action diagnostic boundary exists");
            int prepTick = input.TurnManager.TickCount;
            if(!IsQuietWork)
            {
            RequireWorkReady(); yield return Tap(Key.G);
            if (State == "PickupOpen")
            {
                var items = (List<Entity>)Field(input.PickupUI, "_items");
                int row = items.FindIndex(e => e.ID == WorkSite.bone); Require(row >= 0, "actual pickup list contains the recorded Bone");
                yield return SelectRow(() => (int)Field(input.PickupUI, "_cursorIndex"), row);
                yield return Capture("work-02-native-pickup-row"); yield return Tap(Key.Enter);
                if (State == "PickupOpen") yield return Tap(Key.Escape);
            }
            yield return Settled(); WorkActionObserved("pickup");
            Check("work_actual_ground_pickup", FindOwned(WorkSite.bone) == bone && source.GetEntityCell(bone) == null
                && Units(bone) == WorkSite.boneUnits && input.TurnManager.TickCount > prepTick);
            Require(FindOwned(WorkSite.bone) == bone && At.X == WorkSite.bx && At.Y == WorkSite.by, "actual pickup leaves the recorded stack at staging");
            }
            observations.Add(new { phase = "work-preparation", actions = accessPaid, ticks = input.TurnManager.TickCount - prepTick, snapshot = Snapshot() });
            workBasePaid = accessPaid; workLimit = 32;
            int startTick = input.TurnManager.TickCount, startHp = Player.GetStatValue("Hitpoints"), initialUnits = WorkUnits();
            int initialStock = NativeWorkStock(source);
            Check("work_generated_stock_objective_current", initialStock == WorkSite.stock && WorkEntity(source, WorkSite.stair)?.HasPart<StairsUpPart>() == true
                && source.GetEntityPosition(WorkEntity(source, WorkSite.stair)) == (WorkSite.sx, WorkSite.sy));
            Require(initialStock == WorkSite.stock, "prepared source still has the predeclared finite stock");
            if (workFixture.strategy == "wait-six-work")
                for (int n = 0; n < 6; n++) { RequireWorkReady(); yield return Tap(Key.Period); yield return Settled(); WorkActionObserved("wait-before-work"); }
            bool diversion=workFixture.strategy=="throw-wait-clear-work";
            if (diversion || workFixture.strategy == "unnecessary-throw-work")
            {
                if(diversion)Require(CombatIntentReadout.IsVisibleActor(hunter, source), "selected hunter is currently visible before choosing diversion");
                var landing = source.GetCell(WorkSite.lx, WorkSite.ly);
                var trace = ThrowTrajectory.Trace(source, Player, bone, ThrowIntent.Ground(landing.X, landing.Y), HandlingService.GetThrowRange(Player, bone), true);
                Require(landing.IsVisible && trace.RestCell == landing && trace.HitEntity == null && !trace.BlockedBySolid && !trace.Uncertain && !trace.AmbiguousContact,
                    "current visible Bone flight reaches the exact clear landing");
                var prior = source.GetReadOnlyEntities().Select(e => e.ID).ToHashSet();
                yield return InventoryChoice(bone, "throw", "work-03-bone-menu", "ThrowTargeting");
                yield return SelectGroundAim(); var cursor = (WorldCursorState)Field(input, "_worldCursorState");
                for (int n = 0; cursor.X != landing.X || cursor.Y != landing.Y; n++)
                {
                    Require(n < 100, "bounded work throw aiming");
                    yield return Tap(cursor.X < landing.X ? Key.RightArrow : cursor.X > landing.X ? Key.LeftArrow : cursor.Y < landing.Y ? Key.DownArrow : Key.UpArrow);
                }
                RequireGroundPreview(landing.X, landing.Y); yield return Capture("work-04-native-bone-preview");
                RequireWorkReady(); int throwTick = input.TurnManager.TickCount;
                var channels = (Dictionary<string, bool>)typeof(Diag).GetField("_channels", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
                var detailed = (HashSet<string>)typeof(Diag).GetField("_explicitDetailedChannels", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
                bool hadAi = channels.TryGetValue("ai", out bool oldAiCapture), oldDetailed = detailed.Contains("ai");
                Diag.Entry[] clatterRecords;
                Diag.SetChannel("ai", true);
                try
                {
                    string boundary = Diag.Snapshot(1).LastOrDefault().TraceId;
                    yield return Tap(Key.Enter); yield return Settled(); WorkActionObserved("throw-bone");
                    var records = Diag.Snapshot(Diag.BufferCapacity).ToList(); int index = records.FindLastIndex(r => r.TraceId == boundary);
                    Require(index >= 0, "throw clatter diagnostic boundary was not overwritten");
                    clatterRecords = records.Skip(index + 1).Where(r => r.Category == "ai" && r.Kind == "ClatterHeard").ToArray();
                }
                finally
                {
                    if (hadAi) channels["ai"] = oldAiCapture; else channels.Remove("ai");
                    if (oldDetailed) detailed.Add("ai"); else detailed.Remove("ai");
                }
                var thrown = source.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "Bone" && !prior.Contains(e.ID));
                Require(thrown != null && source.GetEntityCell(thrown) == landing && Units(thrown) == 1, "actual thrown unit is at the recorded landing");
                workThrownId = thrown.ID;
                workClatterAccepted = hunter!=null && clatterRecords.Any(r => r.ActorId == hunter.ID && r.TargetId == workThrownId
                    && JsonConvert.DeserializeObject<WorkClatterReceipt>(r.PayloadJson) is { } sound
                    && sound.x == landing.X && sound.y == landing.Y && sound.tick == throwTick);
                observations.Add(new { phase = "work-selected-clatter-receipt", accepted = workClatterAccepted,
                    hunter = hunter?.ID, bone = workThrownId, landing = new[] { landing.X, landing.Y }, throwTick, records = clatterRecords });
                if(diversion)Require(workClatterAccepted, "selected hunter accepted this exact landed Bone before scheduler response; ignored throws are not diversion evidence");
                Require(WorkSite.boneUnits == 1 ? FindOwned(WorkSite.bone) == null : FindOwned(WorkSite.bone) == bone && Units(bone) == WorkSite.boneUnits - 1,
                    "throw spends one actual Bone and preserves all remaining units");
            }
            Check("work_declared_policy_and_bone_cost", NativeBoneState(source) != null
                && (workFixture.strategy != "throw-wait-clear-work" || workClatterAccepted));
            yield return Capture("work-05-policy-result");
            yield return WalkWorkRoute(WorkSite.x, WorkSite.y, diversion && workThrownId != null);
            while (WorkUnits() - initialUnits < WorkSite.stock)
            {
                Require(At.X == WorkSite.x && At.Y == WorkSite.y, "player remains at the chosen work cell");
                if (diversion && workThrownId != null) yield return WaitForWorkClearance(new[] { (WorkSite.x, WorkSite.y) }, "work-clearance");
                int stockBefore = NativeWorkStock(source), unitsBefore = WorkUnits();
                yield return NativeDaggerWork(resource, dagger);
                Require(NativeWorkStock(source) == stockBefore - 1 && WorkUnits() == unitsBefore + 1,
                    "one successful native work action consumes one shared-stock unit and produces one reagent");
            }
            Check("work_full_finite_deposit_harvested", WorkUnits() - initialUnits == WorkSite.stock && initialStock - NativeWorkStock(source) == WorkSite.stock);
            yield return Capture("work-06-earned-reagents-and-spent-source");
            yield return WalkWorkRoute(WorkSite.sx, WorkSite.sy, false);
            Check("work_native_retreat_reaches_real_stair", At == source.GetEntityCell(WorkEntity(source, WorkSite.stair)) && Player.GetStatValue("Hitpoints") > 0);
            Check("work_earned_units_and_original_tool_conserved", FindOwned(daggerId) == dagger && NativeBoneState(source) != null
                && WorkUnits() - initialUnits == WorkSite.stock && NativeWorkStock(source) == initialStock - WorkSite.stock);
            observations.Add(new { phase = "work-arm-outcome", strategy = workFixture.strategy, actions = accessPaid - workBasePaid, waits = workWaits,
                ticks = input.TurnManager.TickCount - startTick, startHp, hp = Player.GetStatValue("Hitpoints"), reagentGain = WorkUnits() - initialUnits,
                stockDebit = initialStock - NativeWorkStock(source), bone = NativeBoneState(source), boundary = "Arm count ends on the stair; native ascent is recorded separately." });
            yield return Capture("work-07-before-real-ascent");
            int ascentBefore = accessPaid, tickBefore = input.TurnManager.TickCount;
            workLimit = accessPaid - workBasePaid + 1;
            RequireWorkReady(); yield return TapAccessAscent(); yield return Settled(); WorkActionObserved("ascend");
            var address = WorldMap.FromZoneID(source.ZoneID); string destination = WorldMap.ToZoneID(address.x, address.y, address.z - 1);
            Check("work_native_ascent_changes_zone", Zone.ZoneID == destination && Zone != source && input.TurnManager.TickCount > tickBefore && Player.GetStatValue("Hitpoints") > 0);
            Require(Zone.ZoneID == destination && Zone != source, "actual ascent reaches the next depth");
            Require(WorkUnits() - initialUnits == WorkSite.stock && FindOwned(daggerId) == dagger && NativeBoneState(source) != null,
                "all earned reagent units, original dagger and Bone accounting survive actual ascent");
            observations.Add(new { phase = "work-native-ascent", actions = accessPaid - ascentBefore, destination, snapshot = Snapshot() });
            yield return Capture("work-08-actual-destination");
            hunter = null; string beforeSave = NativeWorkPersistence(source);
            yield return SaveReload("work-09-restored-yield-and-custody");
            Check("work_saved_yield_source_and_custody", Zone.ZoneID == destination && NativeWorkPersistence(Manager.GetZone(WorkSite.zone)) == beforeSave);
        }

        static int Units(Entity e) => e == null ? 0 : e.GetPart<StackerPart>()?.StackCount ?? 1;
        static Entity WorkEntity(Zone zone, string id) => zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == id);
        int WorkUnits() => Player.GetPart<InventoryPart>().Objects.Concat(Player.GetPart<InventoryPart>().EquippedItems.Values).Distinct()
            .Where(e => e.BlueprintName == WorkSite.reagent).Sum(Units);
        int NativeWorkStock(Zone zone) => WorkEntity(zone, WorkSite.holder)?.GetPart<SourceStockPart>()?.AvailableAt(input.TurnManager.TickCount) ?? WorkSite.stock;
        string NativeBoneState(Zone source)
        {
            var ids = new[] { WorkSite.bone, workThrownId }.Where(id => id != null).Distinct().ToArray();
            var rows = ids.Select(id => new { id, carried = FindOwned(id), ground = WorkEntity(source, id) }).ToArray();
            if (rows.Any(r => r.carried != null && r.ground != null) || rows.Sum(r => Units(r.carried) + Units(r.ground)) != WorkSite.boneUnits) return null;
            return JsonConvert.SerializeObject(rows.Select(r => new { r.id, carried = Units(r.carried), ground = Units(r.ground), at = r.ground == null ? (-1, -1) : source.GetEntityPosition(r.ground) }));
        }
        string NativeWorkPersistence(Zone source) => JsonConvert.SerializeObject(new { destination = Zone.ZoneID, player = Player.ID,
            at = Zone.GetEntityPosition(Player), hp = Player.GetStatValue("Hitpoints"), tick = input.TurnManager.TickCount,
            reagent = WorkUnits(), stock = NativeWorkStock(source), dagger = FindOwned(daggerId)?.ID, bone = NativeBoneState(source) });
        void RequireWorkReady()
        {
            RequireAccessSaveRoot(); ObserveAccessPaidActions();
            Require(accessPaid - workBasePaid < workLimit && Player.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(Player)
                && input.TurnManager.WaitingForInput && input.TurnManager.CurrentActor == Player
                && Player.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true, "live ready player within native work action budget");
        }
        void WorkActionObserved(string action)
        {
            // Death can remove the original actor before the shared Snapshot
            // reads At.X/Y. Preserve the observation without inventing a cell.
            var canonicalZone=workActor?.SpatialZone;
            var cell=canonicalZone==null||workActor==null?null:canonicalZone.GetEntityCell(workActor);
            int? hp=workActor?.GetStatValue("Hitpoints");
            bool deathHandled=workActor!=null&&CombatSystem.IsDeathHandled(workActor);
            if(workActor==null||Player!=workActor||cell==null||canonicalZone!=Zone||hp<=0||deathHandled)
            {
                var records=Diag.Snapshot(Diag.BufferCapacity).ToList();int boundary=records.FindLastIndex(r=>r.TraceId==accessTrace);
                int? paid=boundary<0||workActor==null?(int?)null:accessPaid+records.Skip(boundary+1)
                    .Count(r=>r.Category=="turn"&&r.Kind=="End"&&r.ActorId==workActor.ID);
                observations.Add(new{phase="work-native-terminal-actor",action,originalActor=workActor?.ID,inputActor=Player?.ID,
                    hp,deathHandled,canonicalZone=canonicalZone?.ZoneID,currentZone=Zone?.ZoneID,
                    placement=cell==null?null:new[]{cell.X,cell.Y},tick=input.TurnManager?.TickCount,
                    paidIncludingTerminalAction=paid,armPaid=paid-workBasePaid,
                    reason=deathHandled||hp<=0?"explicit-death-state":"actor-or-canonical-placement-unavailable"});
                Require(false,"original work actor is dead, replaced or no longer canonically placed; explicit terminal observation retained");
                return;
            }
            int before = accessPaid; ObserveAccessPaidActions();
            observations.Add(new { phase = "work-native-action", action, totalPaid = accessPaid, armPaid = accessPaid - workBasePaid,
                waits = workWaits, resource = WorkUnits(), snapshot = Snapshot() });
            Require(accessPaid > before && accessPaid - workBasePaid <= workLimit, "native action paid and stayed within declared budget, including skipped turns");
        }
        bool WorkClear(IEnumerable<(int x, int y)> cells) => hunter != null && CombatIntentReadout.IsVisibleActor(hunter, Zone)
            && cells.All(c => SpatialQuery.DistanceToCell(Zone, hunter, c.x, c.y) > hunter.GetPart<BrainPart>().SightRadius);
        IEnumerator WaitForWorkClearance(IEnumerable<(int x, int y)> cells, string phase)
        {
            while (!WorkClear(cells))
            {
                Require(workWaits < 8, "shared eight-wait budget did not establish visible clearance");
                RequireWorkReady(); workWaits++; yield return Tap(Key.Period); yield return Settled(); WorkActionObserved(phase);
            }
        }
        List<(int x, int y)> NativeWorkPath(int x, int y)
        {
            var path = FindPath.Search(Zone, At.X, At.Y, x, y, ignoreCreatures: false, actor: Player);
            Require(path.Usable, "current body-aware route remains available");
            int ax = At.X, ay = At.Y; var cells = new List<(int, int)>();
            foreach (var d in path.Steps) { ax += d.dx; ay += d.dy; cells.Add((ax, ay)); }
            return cells;
        }
        IEnumerator WalkWorkRoute(int x, int y, bool quiet)
        {
            while (At.X != x || At.Y != y)
            {
                RequireWorkReady(); var route = NativeWorkPath(x, y); Require(route.Count > 0, "ordinary next route step exists");
                if (quiet && !WorkClear(new[] { route[0] }))
                {
                    Require(workWaits < 8, "shared eight-wait budget cannot clear the next approach cell");
                    workWaits++; yield return Tap(Key.Period); yield return Settled(); WorkActionObserved("route-clearance"); continue;
                }
                var next = route[0]; var cell = Zone.GetCell(next.x, next.y);
                Require(!cell.Objects.Any(e => e != Player && e.HasTag("Creature")), "do not replace native walking with bump combat");
                var before = At; yield return Tap(AccessDirection(next.x - before.X, next.y - before.Y)); yield return Settled(); WorkActionObserved("walk");
                Require(At == cell || At == before && !cell.BlocksMovement(Player), "movement reaches its next cell or lawfully opens its door");
            }
        }
        bool NativeWorkRow(InventoryAction row, Entity dagger) => row != null && !row.IsDisabled && row.Name == "ShaveRime" && row.Via == dagger
            && row.Time == ActionTime.OneAction && row.Command == "ShaveRime|" + Uri.EscapeDataString(WorkSite.source) + "|"
                + Uri.EscapeDataString(Zone.ZoneID) + "|" + workFixture.sourceAt.x + "|" + workFixture.sourceAt.y;
        bool NativeWorkRowOrOption(InventoryAction row, Entity dagger) => NativeWorkRow(row, dagger)
            || row?.WorldMenuOptions?.Any(o => NativeWorkRow(o.Action, dagger)) == true;
        IEnumerator NativeDaggerWork(Entity source, Entity dagger)
        {
            RequireWorkReady(); var cell = Zone.GetEntityCell(source);
            typeof(InputHandler).GetField("_worldActionMenuReturnState", Fields).SetValue(input, Enum.Parse(Field(input, "_inputState").GetType(), "Normal"));
            typeof(InputHandler).GetMethod("OpenWorldActionMenuFor", Fields).Invoke(input, new object[] { source, cell, false });
            var menu = input.WorldActionMenuUI; Require(menu.IsOpen, "current source C menu opens");
            var rows = (List<InventoryAction>)Field(menu, "_actions");
            int row = rows.FindIndex(r => NativeWorkRowOrOption(r, dagger));
            if (row < 0)
            {
                int group = rows.FindIndex(r => WorldInteractionSystem.IsToolGroupCommand(r.Command)
                    && WorldInteractionSystem.BuildToolGroupActions(cell, Player, WorldInteractionSystem.ToolGroupHeading(r.Command), source).Any(a => NativeWorkRowOrOption(a, dagger)));
                Require(group >= 0, "current C menu exposes the exact enabled original-dagger work row");
                yield return SelectRow(() => (int)Field(menu, "_cursorIndex"), group); yield return Tap(Key.Enter);
                Require(State == "WorldActionMenuOpen", "native group selection opens its current tool rows");
                rows = (List<InventoryAction>)Field(menu, "_actions"); row = rows.FindIndex(r => NativeWorkRowOrOption(r, dagger));
            }
            Require(row >= 0, "exact live blade/source row remains available");
            yield return SelectRow(() => (int)Field(menu, "_cursorIndex"), row);
            if (rows[row].WorldMenuOptions is { } options)
            {
                int choice = Enumerable.Range(0, options.Count).Single(i => NativeWorkRow(options[i].Action, dagger));
                int guard = options.Count + 1;
                while ((int)Field(menu, "_optionIndex") != choice)
                { Require(guard-- > 0, "bounded native work option selection"); yield return Tap((int)Field(menu, "_optionIndex") < choice ? Key.RightArrow : Key.LeftArrow); }
            }
            Require(NativeWorkRow(menu.HighlightedAction, dagger), "selected C action still runs through the original dagger");
            yield return Capture("work-menu-" + WorkUnits());
            RequireWorkReady(); yield return Tap(Key.Enter); yield return Settled(); WorkActionObserved("shave-rime");
        }
    }
}
