using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    // Controlled ignition of an existing fuel supply. Explicit world choices
    // quote their source and use the same target and payment rules as kindling.
    internal static class PortableKindling
    {
        const string Prefix = "KindleFuel|";
        const string ChosenMoss = "KindleWithMoss|", ChosenFlame = "KindleFrom|";
        const string PackCoals = "PackCoals|";
        internal static bool IsPackCommand(string command) => command?.StartsWith(PackCoals, StringComparison.Ordinal) == true;
        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(Prefix, StringComparison.Ordinal) || command.StartsWith(ChosenMoss, StringComparison.Ordinal)
                || command.StartsWith(ChosenFlame, StringComparison.Ordinal) || IsPackCommand(command));
        internal static bool OwnsReceipt(Entity target, string command) => IsCommand(command)
            && target != null && (target.GetPart<TorchLightPart>()?.ParentEntity == target || target.GetPart<CampfirePart>()?.ParentEntity == target);
        static string E(string s) => Uri.EscapeDataString(s ?? "");
        static string N(float n) => n.ToString("R", CultureInfo.InvariantCulture);
        static int Count(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        static string FlameCount(Entity source) => Count(source) > 1 ? Count(source).ToString(CultureInfo.InvariantCulture) : "-";
        static bool TorchReach(Entity actor, Entity target, Zone zone)
        {
            var physics = target.GetPart<PhysicsPart>(); var pack = actor.GetPart<InventoryPart>();
            if (WorldResourceActions.Ground(target, zone)) return SpatialQuery.Distance(zone, actor, target) <= 1
                && zone.GetReadOnlyEntities().Count(e => e.ID == target.ID) == 1
                && pack?.Objects.Any(e => e?.ID == target.ID) != true && pack?.EquippedItems.Values.Any(e => e?.ID == target.ID) != true;
            return target.SpatialZone == null && physics?.Equipped == actor && physics.InInventory == null
                && pack?.EquippedItems.Values.Any(e => e == target) == true && !pack.Objects.Any(e => e?.ID == target.ID)
                && (!actor.HasPart<Body>() || pack.FindEquippedBodyPart(target) != null)
                && !zone.GetReadOnlyEntities().Any(e => e.ID == target.ID);
        }
        static bool Coherent(Entity item) => item != null && item.Parts.All(p => p.ParentEntity == item)
            && item.Parts.GroupBy(p => p.GetType()).All(g => g.Count() == 1);
        // Relighting a finite fire starts the fuel already in the hearth, as stoking does.
        // Its surface can stay wet. Torches and fire-moss still need to be dry.
        static bool IgnitionReady(Entity item, bool cookingCoals = false)
        {
            var wet = item.GetEffect<WetEffect>(); var frozen = item.GetEffect<FrozenEffect>();
            return (wet == null || WorldResourceActions.Finite(wet.Moisture) && wet.Moisture >= 0 && wet.Moisture <= 1
                    && (cookingCoals || !wet.SuppressesIgnition))
                && (frozen == null || WorldResourceActions.Finite(frozen.Cold) && frozen.Cold <= 0);
        }
        const float CoalsTemperature = 450f;
        static bool IntactTarget(Entity target) => Coherent(target) && !target.HasTag("Creature")
            && !target.HasEffect<BrokenEffect>() && !target.HasEffect<BurningEffect>() && Count(target) == 1;

        static bool SoundSupply(ThermalPart heat, FuelPart fuel) => heat != null && fuel != null
            && WorldResourceActions.Finite(heat.Temperature) && WorldResourceActions.Finite(heat.FlameTemperature)
            && WorldResourceActions.Finite(fuel.FuelMass) && fuel.FuelMass >= 0
            && WorldResourceActions.Finite(fuel.MaxFuel) && fuel.MaxFuel > 0 && fuel.FuelMass <= fuel.MaxFuel
            && WorldResourceActions.Finite(fuel.BurnRate) && fuel.BurnRate > 0;

        // A bolt has already made contact. There is no tool to reach for or
        // consume. Use the same fuel, surface and heat rules as a manual light.
        internal static string StrikeCoals(Entity target, Zone zone)
        {
            var fire = target.GetPart<CampfirePart>();
            var heat = target.GetPart<ThermalPart>();
            if (!WorldResourceActions.Ground(target, zone) || target.GetPart<PhysicsPart>().Takeable
                || !IntactTarget(target) || target.HasPart<TorchLightPart>()
                || PackableFixturePart.IsInertKit(target) || RepairablePart.BlocksFunction(target)
                || fire == null || !CampfireWorkActions.Fuel(fire, out var fuel) || !SoundSupply(heat, fuel))
                return "The spark dies.";
            if (fuel.FuelMass <= 0) return "There is no fuel to catch.";
            if (CampfireWorkActions.Hot(fire)) return "The coals are already hot.";
            if (!IgnitionReady(target, cookingCoals: true)) return "The coals do not catch.";

            heat.Temperature = CoalsTemperature;
            target.GetPart<HearthGlowPart>()?.SyncLight();
            ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(target), "KindlingLit");
            return "The coals catch.";
        }

        static bool Usable(Entity actor, Entity moss, Zone zone) => moss?.BlueprintName == "FireMoss"
            && Coherent(moss) && moss.GetPart<StackerPart>() != null && moss.GetPart<ReagentPart>()?.ParentEntity == moss
            && actor.GetPart<InventoryPart>()?.Objects.Contains(moss) == true
            && WorldResourceActions.Carried(actor, moss, false) && IgnitionReady(moss)
            && !zone.GetReadOnlyEntities().Any(e => e.ID == moss.ID);
        static Entity Select(Entity actor, Entity target, Zone zone) => IgnitionSources.Find(actor, zone, target) != null ? null
            : actor.GetPart<InventoryPart>()?.Objects.Where(m => m != target && Usable(actor, m, zone))
                .OrderBy(m => m.ID, StringComparer.Ordinal).FirstOrDefault();

        internal static bool CanLightFromWick(Entity actor, Entity target, Zone zone)
            => TorchDisclosed(target, zone) && TargetState.TryCapture(actor, target, zone, out var state) && state.Torch != null;

        static bool TorchDisclosed(Entity target, Zone zone)
            => target != null && (target.SpatialZone == null
                || target.GetPart<RenderPart>() is { Visible: true } && RouteWorkMenu.Visible(zone?.GetEntityCell(target)));

        internal static bool LightFromWick(Entity actor, Entity target, Zone zone, Entity wick, string command,
            InventoryTransaction tx, Func<bool> sourceCurrent)
        {
            if (!TorchDisclosed(target, zone) || !TargetState.TryCapture(actor, target, zone, out var state) || state.Torch == null
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(target, actor, command)
                || !tx.TryClaim(wick, actor, command)) return false;
            string targetId = target.ID;
            StageFlame(state, tx);
            tx.BeforeCommit(() => target.ID == targetId && sourceCurrent() && TorchDisclosed(target, zone)
                && state.Current(state.LightingTemperature, true));
            tx.AfterCommit(() =>
            {
                state.Torch.NotifyKindling(actor);
                MessageLog.Add($"You light the {TorchLightPart.LightName(target)} from the lamp.");
                Diag.Record("event", "TorchLit", actor, target, new { source = wick.ID, fuel = state.Fuel.FuelMass });
            });
            state.Torch.QueueWickContact(actor, zone, wick, zone.GetEntityCell(wick), tx);
            return true;
        }

        internal static void AddActions(Entity actor, Entity target, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !TargetState.TryCapture(actor, target, zone, out var state)) return;
            var moss = Select(actor, target, zone); if (moss == null) return;
            var at = zone.GetEntityCell(actor);
            string command = Prefix + E(zone.ZoneID) + "|" + at.X + "|" + at.Y + "|" + E(target.ID) + "|" + E(moss.ID) + "|" + Count(moss) + "|" + E(state.Key);
            string name = state.Torch != null ? TorchLightPart.LightName(target) : "coals";
            var row = actions.AddActionWithHint("KindleFuel", "light " + name + " (1 fire-moss)", command,
                state.Hearth != null ? "Lights the coals for cooking. Uses one dry fire-moss."
                    : "Spends one dry fire-moss to start the existing fuel. Adds no fuel; a nearby flame or usable flint is preferred.", '\0', 18, false, ActionTime.OneAction);
            if (WorldResourceActions.Ground(target, zone)) row.AtEntity(zone, target);
        }

        internal static void AddWorldChoices(List<InventoryAction> rows, Entity actor, Entity target, Cell cell, bool showSingle)
        {
            var zone = cell?.ParentZone;
            if (target == null || (!target.HasPart<TorchLightPart>() && !target.HasPart<CampfirePart>())
                || !WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)
                || !TargetState.TryCapture(actor, target, zone, out var state)) return;
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null) return;
            var sources = IgnitionSources.Choices(actor, zone, target)
                .Concat(pack.Objects.Where(moss => moss != target && Usable(actor, moss, zone))).ToArray();
            if (sources.Length < (showSingle ? 1 : 2)) return;

            bool Replaces(InventoryAction row) => row.Name == "RelightCookingFire" || TorchLightPart.IsLightCommand(row.Command)
                || row.Command?.StartsWith(Prefix, StringComparison.Ordinal) == true;
            int insertAt = rows.FindIndex(Replaces);
            rows.RemoveAll(Replaces);
            if (insertAt < 0) insertAt = rows.Count;
            string targetName = state.Torch != null ? TorchLightPart.LightName(target) : target.GetDisplayName();
            foreach (var source in sources)
            {
                bool moss = source.BlueprintName == "FireMoss";
                string label = "use " + (moss ? source.GetDisplayName() + " (spends 1)" : IgnitionSources.Label(source))
                    + " on the " + targetName;
                string command = (moss ? ChosenMoss : ChosenFlame) + E(zone.ZoneID) + "|" + state.Origin.X + "|"
                    + state.Origin.Y + "|" + E(target.ID) + "|" + E(source.ID) + "|" + (moss ? Count(source).ToString(CultureInfo.InvariantCulture) : FlameCount(source))
                    + "|" + E(state.Key);
                var row = new InventoryAction("KindleWith", label, command, '\0', 18)
                    { Time = ActionTime.OneAction, Group = ToolGroups.Ignite, IgnitionSource = source };
                if (state.Hearth != null)
                {
                    row.WorldMenuAside = "light coals";
                    string cost = moss ? "Uses one dry fire-moss."
                        : source.SpatialZone != null ? "Uses a nearby flame."
                        : source.GetPart<FlintStrikerPart>() is { } flint ? $"Uses one strike. {flint.Strikes} left."
                        : "Uses your " + IgnitionSources.Label(source) + ". No extra fuel.";
                    row.Hint = (target.GetEffect<WetEffect>()?.SuppressesIgnition == true
                        ? "Relights the damp coals for cooking. " : "Lights the coals for cooking. ") + cost;
                }
                rows.Insert(insertAt++, row);
            }
        }

        // The pack starts with a specific supply. Keep only that supply's
        // explicit world choice, even when there's a cheaper flame nearby.
        static IEnumerable<(Entity Hearth, Cell Cell, InventoryAction Choice, string Command)> PackChoices(
            Entity actor, Entity source, Zone zone)
        {
            if (source == null || !(source.BlueprintName == "FireMoss" || source.HasPart<FlintStrikerPart>()
                    || source.HasPart<TorchLightPart>()) || !RouteWorkMenu.ActorReady(actor, zone)
                || !(Usable(actor, source, zone) || FlintStrikerPart.Usable(actor, source)
                    || FireStarting.CanLendFlame(actor, source))) yield break;
            var origin = zone.GetEntityCell(actor);
            var rows = new List<InventoryAction>();
            for (int y = origin.Y - 1; y <= origin.Y + 1; y++)
            for (int x = origin.X - 1; x <= origin.X + 1; x++)
            {
                var cell = zone.GetCell(x, y);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var hearth in cell.Objects)
                {
                    if (hearth?.GetPart<CampfirePart>()?.FiniteCooking != true) continue;
                    rows.Clear();
                    AddWorldChoices(rows, actor, hearth, cell, showSingle: true);
                    foreach (var choice in rows)
                    {
                        if (choice.IgnitionSource != source) continue;
                        var strikes = source.GetPart<FlintStrikerPart>()?.Strikes;
                        string quote = PackCoals + x + "|" + y + "|" + strikes + "|" + choice.Command;
                        yield return (hearth, cell, choice, quote);
                    }
                }
            }
        }

        internal static void AddPackChoices(Entity actor, Entity source, Zone zone, InventoryActionList actions)
        {
            foreach (var (hearth, cell, choice, command) in PackChoices(actor, source, zone))
            {
                var origin = zone.GetEntityCell(actor);
                string place = origin == cell ? "here" : SoundingRodPart.Bearing(cell.X - origin.X, cell.Y - origin.Y);
                actions.AddActionWithHint("LightCoals", $"light coals {place} ({hearth.GetDisplayName()})",
                    command, choice.Hint, priority: 20, time: ActionTime.OneAction);
            }
        }

        static bool LightFromPack(Entity actor, Entity source, Zone zone, string command, InventoryTransaction tx)
        {
            foreach (var (hearth, cell, choice, quote) in PackChoices(actor, source, zone))
            {
                if (command != quote) continue;
                if (WorldResourceActions.ExactGround(zone, E(hearth.ID)) != hearth) return false;
                tx.BeforeCommit(() => WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell));
                // The ordinary hearth action owns both the source payment and heat rollback.
                return TryAct(actor, hearth, zone, choice.Command, tx);
            }
            return false;
        }

        internal static bool TryAct(Entity actor, Entity target, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null) return false;
            if (IsPackCommand(command)) return LightFromPack(actor, target, zone, command, tx);
            if (!TargetState.TryCapture(actor, target, zone, out var state)) return false;
            string[] f = command.Split('|'); var at = zone.GetEntityCell(actor);
            if (f.Length != 8 || WorldResourceActions.Decode(f[1]) != zone.ZoneID
                || f[2] != at.X.ToString(CultureInfo.InvariantCulture) || f[3] != at.Y.ToString(CultureInfo.InvariantCulture)
                || WorldResourceActions.Decode(f[4]) != target.ID || WorldResourceActions.Decode(f[7]) != state.Key) return false;
            if (command.StartsWith(ChosenFlame, StringComparison.Ordinal))
                return TryChosenFlame(state, command, WorldResourceActions.Decode(f[5]), f[6], tx);
            var moss = WorldResourceActions.ExactCarried(actor, f[5]);
            if (!Usable(actor, moss, zone) || f[6] != Count(moss).ToString(CultureInfo.InvariantCulture)
                || (command.StartsWith(Prefix, StringComparison.Ordinal) ? Select(actor, target, zone) != moss
                    : state.TargetCell == null || !TorchDisclosed(target, zone)))
                return false;
            var pack = actor.GetPart<InventoryPart>(); var physics = moss.GetPart<PhysicsPart>();
            var parts = moss.Parts.ToArray(); int count = Count(moss);
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(target, actor, command) || !tx.TryClaim(moss, actor, command)) return false;
            var payment = InventoryTransferSnapshot.Capture(pack, moss); bool staged = false;
            int sourceIndex = pack.Objects.IndexOf(moss); var stack = moss.GetPart<StackerPart>();
            tx.Do(null, () =>
            {
                if (!staged) { payment.Restore(); return; }
                // Once payment is staged, refund one unit at the source's current
                // valid destination. Late independent additions/transfers stay.
                bool identity = moss.BlueprintName == "FireMoss" && moss.Parts.SequenceEqual(parts) && Coherent(moss)
                    && moss.GetPart<PhysicsPart>() == physics && moss.GetPart<StackerPart>() == stack;
                bool restored = false;
                if (identity && stack.StackCount > 0 && stack.StackCount < int.MaxValue)
                {
                    var ground = moss.SpatialZone; var carrier = physics.InInventory;
                    bool onGround = ground != null && WorldResourceActions.Ground(moss, ground)
                        && ground.GetReadOnlyEntities().Count(e => e.ID == moss.ID) == 1;
                    var inventory = carrier?.GetPart<InventoryPart>(); var container = carrier?.GetPart<ContainerPart>();
                    bool inInventory = ground == null && physics.Equipped == null && carrier != null
                        && (inventory?.Objects.Contains(moss) == true || container?.Contents.Contains(moss) == true)
                        && ((inventory?.Objects.Count(e => e?.ID == moss.ID) ?? 0) + (container?.Contents.Count(e => e?.ID == moss.ID) ?? 0)) == 1;
                    if (onGround || inInventory)
                    {
                        stack.StackCount++; inventory?.RefreshHandlingCarryPenalty(); restored = true;
                    }
                    else if (count == 1 && stack.StackCount == 1 && ground == null && carrier == null && physics.Equipped == null
                        && actor.GetPart<InventoryPart>() == pack && !pack.Objects.Any(e => e?.ID == moss.ID)
                        && !zone.GetReadOnlyEntities().Any(e => e.ID == moss.ID))
                    {
                        stack.StackCount = 1; pack.Objects.Insert(Math.Min(sourceIndex, pack.Objects.Count), moss);
                        physics.InInventory = actor; pack.RefreshHandlingCarryPenalty(); restored = true;
                    }
                }
                if (!restored) Diag.Record("event", "KindlingRefundIdentityChanged", actor, moss);
            });
            bool PaidCurrent() => WorldResourceActions.ActorCurrent(actor, zone) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && actor.GetPart<InventoryPart>() == pack && zone.GetEntityCell(actor) == at
                && moss.BlueprintName == "FireMoss" && moss.Parts.SequenceEqual(parts) && Coherent(moss) && IgnitionReady(moss)
                && (count > 1 ? Usable(actor, moss, zone) && Count(moss) == count - 1
                    : !pack.Objects.Contains(moss) && moss.SpatialZone == null && physics.InInventory == null && physics.Equipped == null);
            if (!payment.Apply(() => pack.TryConsumeOne(moss)) || !payment.ClaimChanges(tx, actor, command)
                || !PaidCurrent() || !state.Current(state.BeforeTemperature, false)) return false;
            staged = true;
            StageFlame(state, tx);
            tx.BeforeCommit(() => PaidCurrent() && state.Current(state.LightingTemperature, state.Torch != null));
            tx.AfterCommit(() =>
            {
                if (state.Torch != null) state.Torch.NotifyKindling(actor);
                else { target.GetPart<HearthGlowPart>()?.SyncLight(); ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(target), "KindlingLit"); }
                string name = state.Torch != null ? TorchLightPart.LightName(target) : "coals";
                MessageLog.Add($"You spend one fire-moss to light the {name}. Its own fuel keeps it burning.");
                Diag.Record("event", "KindlingLit", actor, target, new { source = moss.ID, remaining = count - 1 });
            });
            state.Torch?.QueueWickContact(actor, zone, moss, null, tx);
            return true;
        }

        static bool TryChosenFlame(TargetState state, string command, string sourceId, string quotedCount, InventoryTransaction tx)
        {
            var actor = state.Actor;
            var zone = state.Zone;
            var target = state.Target;
            if (state.TargetCell == null || !TorchDisclosed(target, zone)) return false;
            var candidates = IgnitionSources.Choices(actor, zone, target).Where(source => source.ID == sourceId).Take(2).ToArray();
            if (candidates.Length != 1 || FlameCount(candidates[0]) != quotedCount) return false;
            var source = candidates[0];
            var anchor = zone.GetEntityCell(source);
            var striker = source.GetPart<FlintStrikerPart>();
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(target, actor, command) || !tx.TryClaim(source, actor, command)
                || !IgnitionSources.Consume(actor, source, tx, "kindling")) return false;

            StageFlame(state, tx);
            tx.BeforeCommit(() => TorchDisclosed(target, zone) && EquipmentUtilityActions.ActorReady(actor, zone)
                && state.Current(state.LightingTemperature, state.Torch != null)
                && (striker != null
                    ? source.GetPart<FlintStrikerPart>() == striker // Spend validates custody and collects at settlement.
                    : anchor != null ? zone.GetEntityCell(source) == anchor
                        && WorldResourceActions.DisclosedGroundOccupant(source, zone, anchor) && IgnitionSources.Hot(source)
                        : FireStarting.CanLendFlame(actor, source)));
            tx.AfterCommit(() =>
            {
                if (state.Torch != null) state.Torch.NotifyKindling(actor);
                else
                {
                    target.GetPart<HearthGlowPart>()?.SyncLight();
                    ZoneRenderHooks.MarkCellDirty(state.TargetCell, "KindlingLit");
                }
                string sourceName = InventoryPart.GetUnitDisplayName(source);
                MessageLog.Add(state.Torch != null ? $"You light the {TorchLightPart.LightName(target)} with {source.GetDisplayName()}."
                    : anchor != null ? $"You light the coals from the nearby {sourceName}."
                    : striker != null ? $"You light the coals with the {sourceName}. {striker.Strikes} " + (striker.Strikes == 1 ? "strike" : "strikes") + " left."
                    : $"You light the coals from your {sourceName}.");
                Diag.Record("event", "KindlingLit", actor, target, new { source = source.ID });
            });
            return true;
        }

        static void StageFlame(TargetState state, InventoryTransaction tx)
        {
            var target = state.Target;
            float addedHeat = state.LightingTemperature - state.BeforeTemperature;
            tx.Do(null, () =>
            {
                // Undo only our fields on their original live owners. Never restore
                // actor stats, reattach removed Parts or pull a forced drop back.
                if (target.GetPart<ThermalPart>() == state.Heat && state.Heat.ParentEntity == target
                    && WorldResourceActions.Finite(state.Heat.Temperature)) state.Heat.Temperature -= addedHeat;
                if (state.Torch != null && target.GetPart<LightSourcePart>() == state.Light && state.Light.ParentEntity == target)
                    state.Light.Enabled = false;
            });
            state.Heat.Temperature = state.LightingTemperature;
            if (state.Torch != null) state.Light.Enabled = true;
        }
        sealed class TargetState
        {
            internal Entity Actor, Target; internal Zone Zone, TargetZone; internal Cell Origin, TargetCell;
            internal Part[] Parts; internal PhysicsPart Physics; internal Entity InventoryOwner, EquippedOwner;
            internal TorchLightPart Torch; internal CampfirePart Hearth; internal FuelPart Fuel;
            internal ThermalPart Heat; internal LightSourcePart Light;
            internal float BeforeTemperature, LightingTemperature, FuelMass, MaxFuel, BurnRate, FlameTemperature;
            internal string Key => (Torch != null ? "torch" : "hearth") + ":" + N(BeforeTemperature) + ":" + N(FuelMass) + ":" + N(MaxFuel) + ":" + N(BurnRate) + ":" + N(FlameTemperature) + ":" + N(LightingTemperature);
            internal static bool TryCapture(Entity actor, Entity target, Zone zone, out TargetState state)
            {
                state = null;
                if (!WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                    || !IntactTarget(target)) return false;
                var torch = target.GetPart<TorchLightPart>(); var hearth = target.GetPart<CampfirePart>();
                var heat = target.GetPart<ThermalPart>(); var fuel = target.GetPart<FuelPart>(); var light = target.GetPart<LightSourcePart>();
                if (!IgnitionReady(target, cookingCoals: hearth?.FiniteCooking == true)
                    || !SoundSupply(heat, fuel) || fuel.FuelMass <= 0) return false;
                if (torch != null ? hearth != null || !torch.CanReach(actor, zone) || !TorchReach(actor, target, zone) || light == null || light.Enabled
                    || !WorldResourceActions.Finite(torch.LightTemperature) || torch.LightTemperature < heat.FlameTemperature
                    : hearth == null || !CampfireWorkActions.Source(actor, hearth, zone) || !CampfireWorkActions.Fuel(hearth, out _) || CampfireWorkActions.Hot(hearth)) return false;
                state = new TargetState { Actor = actor, Target = target, Zone = zone, TargetZone = target.SpatialZone,
                    Origin = zone.GetEntityCell(actor), TargetCell = zone.GetEntityCell(target), Parts = target.Parts.ToArray(),
                    Physics = target.GetPart<PhysicsPart>(), InventoryOwner = target.GetPart<PhysicsPart>()?.InInventory,
                    EquippedOwner = target.GetPart<PhysicsPart>()?.Equipped, Torch = torch, Hearth = hearth, Heat = heat, Fuel = fuel, Light = light,
                    BeforeTemperature = heat.Temperature, LightingTemperature = torch?.LightTemperature ?? CoalsTemperature,
                    FuelMass = fuel.FuelMass, MaxFuel = fuel.MaxFuel, BurnRate = fuel.BurnRate, FlameTemperature = heat.FlameTemperature };
                return state.Physics != null;
            }
            internal bool Current(float temperature, bool enabled) => WorldResourceActions.ActorCurrent(Actor, Zone)
                && Zone.GetEntityCell(Actor) == Origin && Target.SpatialZone == TargetZone && Zone.GetEntityCell(Target) == TargetCell
                && Target.Parts.SequenceEqual(Parts) && Coherent(Target) && !Target.HasEffect<BrokenEffect>()
                && IgnitionReady(Target, cookingCoals: Hearth != null)
                && !Target.HasEffect<BurningEffect>() && (Target.GetPart<StackerPart>()?.StackCount ?? 1) == 1
                && Target.GetPart<PhysicsPart>() == Physics && Physics.InInventory == InventoryOwner && Physics.Equipped == EquippedOwner
                && Target.GetPart<ThermalPart>() == Heat && Heat.Temperature == temperature && Heat.FlameTemperature == FlameTemperature
                && Target.GetPart<FuelPart>() == Fuel && Fuel.FuelMass == FuelMass && Fuel.MaxFuel == MaxFuel && Fuel.BurnRate == BurnRate
                && (Torch != null ? Target.GetPart<TorchLightPart>() == Torch && Torch.LightTemperature == LightingTemperature
                    && Torch.CanReach(Actor, Zone) && TorchReach(Actor, Target, Zone) && Target.GetPart<LightSourcePart>() == Light && Light.Enabled == enabled
                    : Target.GetPart<CampfirePart>() == Hearth && Hearth.FiniteCooking && CampfireWorkActions.Source(Actor, Hearth, Zone));
        }
    }
}
