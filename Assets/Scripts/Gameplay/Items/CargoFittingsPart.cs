using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Physical fittings remain on this host when its support,
    /// contents, worker or owner changes. The base shell never changes.</summary>
    public sealed class CargoFittingsPart : Part, IDescribeState, IInventoryActionReceiptOwner
    {
        public override string Name => "CargoFittings";
        public int Version = 1;
        public int Frame, Guard, Revision;
        public bool RunnerFault;
        public int RunnerRevision;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 41;

        internal bool Known => Version == 1 && Frame >= 0 && Frame <= 2 && Guard >= 0 && Guard <= 2
            && Revision >= 0 && ParentEntity != null && ParentEntity.GetPart<CargoFittingsPart>() == this
            && ParentEntity.Parts.Count(p => p is CargoFittingsPart) == 1;

        internal static bool Installed(Entity host) => host?.GetPart<CargoFittingsPart>() is { } part
            && (!part.Known || part.Frame > 0 || part.Guard > 0 || part.RunnerFault);

        internal static int Mass(Entity host) => host?.GetPart<CargoFittingsPart>() is { } part
            ? part.Known ? 2 * (part.Frame + part.Guard) : int.MaxValue : 0;

        internal static int FrameOf(Entity host) => host?.GetPart<CargoFittingsPart>() is { Known: true } part
            && CargoSledSupport.Sound(host) ? part.Frame : 0;

        internal static Func<bool> Snapshot(Entity host)
        {
            var other = host.GetPart<SledLoadPart>()?.Sled ?? host.GetPart<CargoSledPart>()?.Load;
            var a = State(host);
            var permit = CargoPermitPart.Snapshot(host);
            var otherPermit = other == null ? null : CargoPermitPart.Snapshot(other);
            var b = State(other);
            return () => permit() && otherPermit?.Invoke() != false && a == State(host) && b == State(other);
        }

        static (CargoFittingsPart, int, int, int, SledLoadPart, Entity, int, bool, int) State(Entity host)
        {
            if (host == null) return default;
            var part = host.GetPart<CargoFittingsPart>();
            var load = host.GetPart<SledLoadPart>();
            var sled = host.GetPart<CargoSledPart>();
            return (part, part?.Revision ?? 0, part?.Frame ?? 0, part?.Guard ?? 0, load,
                load?.Sled ?? sled?.Load, sled?.Connection ?? load?.Connection ?? 0, CargoSledSupport.Sound(host),
                host.GetPart<CargoPermitPart>()?.Revision ?? 0);
        }

        public string DescribeState(DescribeContext context)
        {
            if (!Known || Frame == 0 && Guard == 0 && !RunnerFault) return null;
            string condition = RunnerFault ? " Broken runners." : CargoSledSupport.Sound(ParentEntity) ? "" : " Disabled.";
            return $"Frame {Frame}, guard {Guard}. Installed weight {Mass(ParentEntity)} lb.{condition}";
        }

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<CargoFittingsPart>() == this
            && command?.StartsWith("ImproveCargo|", StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                var rows = e.GetParameter<InventoryActionList>("Actions");
                if (CargoProtectionRules.CanStrikeRunners(ParentEntity, actor, zone))
                    rows?.AddActionWithHint("Break", "strike sled runners", DestructiblePart.BreakCommand,
                        "A blow of six or more after guards breaks the runners. One action.", 'k', 5);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows,
                    CargoWorkService.Choices(this, actor, zone), true, producer: this);
            }
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))
                || !RouteWorkMenu.Act(ParentEntity, e, producer: this)) return true;
            e.Handled = true;
            return false;
        }
    }

    public static class CargoWorkService
    {
        internal const string Instructions = "Each load frame tier takes one salvaged timber and one knotflax cord. "
            + "Fit timber sides with two salvaged timber, then add one choir-iron ore at a forge for iron guards. "
            + "Each step adds 2 lb. Only the strongest frame and guard apply.";

        static string FrameHint(Entity host, int tier)
        {
            var box = host.HasPart<PublicCargoStoragePart>() ? host : host.GetPart<CargoSledPart>()?.Load;
            if (box?.HasPart<PublicCargoStoragePart>() != true)
                return tier == 1
                    ? $"Up to {CargoCapacityRules.FrameStep} lb more on cargo crates. Build a light freight box at a camp bench."
                    : $"Up to {tier * CargoCapacityRules.FrameStep} lb more on larger crates. Light freight boxes gain nothing beyond frame I.";
            int current = CargoCapacityRules.Limit(box);
            int after = Math.Max(current, CargoCapacityRules.LimitForFrame(box, tier));
            return after > current ? $"Payload {current} to {after} lb." : $"No gain here. Payload stays {current} lb.";
        }

        static string GuardHint(Entity host, int tier)
        {
            var sled = host.GetPart<SledLoadPart>()?.Sled;
            if (CargoSledSupport.Paired(host, sled) && CargoProtectionRules.Guard(sled) >= tier)
                return "No gain while this sled protects the box.";
            return $"Reduces blunt blows by {tier}.";
        }

        static bool Ready(CargoFittingsPart gear, Entity actor, Zone zone)
        {
            var host = gear.ParentEntity;
            return gear.Known && gear.Revision < int.MaxValue && RouteWorkMenu.ActorReady(actor, zone)
                && !SecondExplorationActions.Special(host) && !LocalPorterReservationPart.Blocks(host)
                && !host.HasPart<InstallationMarkerPart>() && !host.HasPart<RentalPart>() && !host.HasPart<GuestLockerPart>()
                && !DragSystem.IsDragging(actor) && !DragSystem.IsBeingDragged(host)
                && CargoPermitPart.Allows(host, actor, CargoUse.Refit)
                && CargoSledSupport.Sound(host) && Accessible(host, actor, zone);
        }

        static bool Accessible(Entity host, Entity actor, Zone zone)
        {
            if (CargoSledSupport.PlainSled(host))
            {
                var sled = host.GetPart<CargoSledPart>();
                if (sled.Load == null) return !sled.Separated && PreparationActions.Carried(actor, host);
                return CargoSledSupport.Paired(sled.Load, host) && !DragSystem.IsBeingDragged(sled.Load)
                    && CargoPermitPart.Allows(sled.Load, actor, CargoUse.Refit)
                    && WorldResourceActions.Nearby(actor, host, zone)
                    && !LocalPorterReservationPart.Blocks(sled.Load);
            }
            return host.GetPart<PublicCargoStoragePart>()?.CanReach(actor, zone) == true
                && CargoCapacityRules.Measure(host, actor).Valid;
        }

        internal static bool Material(Entity actor, Entity item, string kind)
        {
            var stack = item?.GetPart<StackerPart>();
            return item != null && item.BlueprintName == kind && PreparationActions.Carried(actor, item)
                && !SecondExplorationActions.Special(item) && !MaterialProcessService.IsProtected(item)
                && !item.HasPart<CargoPermitPart>() && !LocalPorterReservationPart.Blocks(item)
                && !CommercialLotPart.Held(item) && !item.HasEffect<FrozenEffect>() && PreparationRecipeService.SoundTimberReady(item)
                && (stack == null || stack.StackCount > 0 && stack.StackCount <= stack.MaxStack);
        }

        internal static IEnumerable<RouteWorkMenu.Entry> Choices(CargoFittingsPart gear, Entity actor, Zone zone)
        {
            if (gear.RunnerFault)
            {
                if (RepairQuote(gear, actor, zone) is { } repair) yield return repair;
                yield break;
            }
            if (!Ready(gear, actor, zone)) yield break;
            if (gear.Frame < 2 && Quote(gear, actor, zone, false) is { } frame) yield return frame;
            if (gear.Guard < 2 && Quote(gear, actor, zone, true) is { } guard) yield return guard;
        }

        // Called by a worker during its own action. NPCs use the same claims,
        // receipts and actual stock as the local menu without borrowing sight.
        public static bool TryRepairRunners(Entity actor, Entity host, Zone zone)
        {
            if (actor == null || host == null || actor.SpatialZone != zone
                || host.GetPart<CargoFittingsPart>()?.RunnerFault != true) return false;
            var row = InventorySystem.GetActions(actor, host).FirstOrDefault(action =>
                action.Command?.StartsWith("ImproveCargo|Repair|", StringComparison.Ordinal) == true);
            return row != null && InventorySystem.PerformAction(actor, host, row.Command, zone);
        }

        internal static RouteWorkMenu.Entry RepairQuote(CargoFittingsPart gear, Entity actor, Zone zone,
            RoadsideOfferPart workshop = null)
        {
            var host = gear.ParentEntity;
            if (!gear.Known || !CargoSledSupport.PlainSled(host) || !RouteWorkMenu.ActorReady(actor, zone)
                || gear.RunnerRevision == int.MaxValue || actor.GetPart<InventoryPart>() is not { } pack) return null;
            var materials = new[] { "SalvagedTimber", "KnotflaxCord" };
            var costs = materials.Select(kind => workshop == null
                ? pack.Objects.FirstOrDefault(e => Material(actor, e, kind))
                : RoadsideWorkshop.Supply(workshop.ParentEntity, kind)).ToList();
            var tool = pack.Objects.FirstOrDefault(e => Material(actor, e, "Hatchet") && CargoSledSupport.Sound(e));
            if (tool == null || costs.Contains(null)) return null;
            var counts = costs.Select(SecondExplorationActions.Units).ToArray();
            var exact = costs.Select(RouteWorkMenu.Identity).ToArray();
            var sameTool = RouteWorkMenu.Identity(tool);
            var sameHost = RouteWorkMenu.Identity(host);
            var from = zone.GetEntityCell(actor);
            var installed = host.GetPart<CargoSledPart>();
            var load = installed.Load;
            bool carried = PreparationActions.Carried(actor, host);
            var at = carried ? from : zone.GetEntityCell(host);
            int revision = gear.RunnerRevision;
            var unchanged = CargoFittingsPart.Snapshot(host);
            Func<bool> repaired = null;
            bool Current() => sameHost() && gear.Known && CargoSledSupport.PlainSled(host)
                && (workshop == null || RoadsideWorkshop.Open(workshop, actor))
                && RouteWorkMenu.ActorReady(actor, zone) && zone.GetEntityCell(actor) == from
                && actor.GetPart<InventoryPart>() == pack && !DragSystem.IsDragging(actor)
                && CargoPermitPart.Allows(host, actor, CargoUse.Repair) && !SecondExplorationActions.Special(host)
                && !LocalPorterReservationPart.Blocks(host) && !DragSystem.IsBeingDragged(host)
                && !host.HasEffect<FrozenEffect>() && !host.HasPart<InstallationMarkerPart>() && !host.HasPart<RentalPart>()
                && installed.Load == load && (load == null || CargoSledSupport.Paired(load, host)
                    && !DragSystem.IsBeingDragged(load) && !LocalPorterReservationPart.Blocks(load))
                && sameTool() && Material(actor, tool, "Hatchet") && CargoSledSupport.Sound(tool)
                && (carried ? PreparationActions.Carried(actor, host) : WorldResourceActions.Nearby(actor, host, zone)
                    && zone.GetEntityCell(host) == at
                    && (!actor.HasTag("Player") || WorldResourceActions.DisclosedGroundOccupant(host, zone, at)));
            bool Before() => gear.RunnerFault && gear.RunnerRevision == revision && unchanged() && Current()
                && (workshop == null || RoadsideWorkshop.Materials(workshop, costs[0], costs[1]))
                && costs.Select((e, i) => exact[i]() && (workshop != null || Material(actor, e, materials[i]))
                    && SecondExplorationActions.Units(e) == counts[i]).All(ok => ok);
            bool After() => !gear.RunnerFault && gear.RunnerRevision == revision + 1 && repaired?.Invoke() == true && Current();
            return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = at, Key = "ImproveCargo|Repair|" + host.ID,
                Label = "repair sled runners",
                Hint = "Shape one salvaged timber with a hatchet and bind with one knotflax cord. One action.",
                Claims = costs.Concat(new[] { tool, load }).Where(e => e != null).ToArray(),
                Before = Before, After = After,
                Apply = tx =>
                {
                    if (!Before() || !(workshop == null ? Spend(pack, costs, tx) : RoadsideWorkshop.Spend(workshop, actor, costs, tx))
                        || !Current() || !unchanged()) return false;
                    tx.Do(() =>
                    {
                        gear.RunnerRevision++;
                        gear.RunnerFault = false;
                        repaired = CargoFittingsPart.Snapshot(host);
                    }, () =>
                    {
                        if (gear.RunnerRevision != revision + 1) return;
                        gear.RunnerRevision = revision;
                        gear.RunnerFault = true;
                    });
                    return After();
                },
                Publish = () => { if (actor.HasTag("Player")) MessageLog.Add("You repair the sled runners."); }
            };
        }

        static RouteWorkMenu.Entry Quote(CargoFittingsPart gear, Entity actor, Zone zone, bool guard)
        {
            int previous = guard ? gear.Guard : gear.Frame;
            int tier = previous + 1;
            string slot = guard ? "Guard" : "Frame";
            string label = guard ? "side guards" : "load frame";
            string[] materials = !guard ? new[] { "SalvagedTimber", "KnotflaxCord" }
                : tier == 1 ? new[] { "SalvagedTimber", "SalvagedTimber" } : new[] { "ChoirIron" };
            var host = gear.ParentEntity;
            bool carried = PreparationActions.Carried(actor, host);
            var at = carried ? zone.GetEntityCell(actor) : zone.GetEntityCell(host);
            var from = zone.GetEntityCell(actor);
            var pack = actor.GetPart<InventoryPart>();
            if (pack?.Objects == null) return null;
            var costs = new List<Entity>();
            foreach (var kind in materials)
            {
                var item = pack.Objects.FirstOrDefault(e => Material(actor, e, kind)
                    && SecondExplorationActions.Units(e) > costs.Count(used => used == e));
                if (item == null) return null;
                costs.Add(item);
            }
            var unique = costs.Distinct().ToArray();
            if (unique.Select(e => e.ID).Distinct().Count() != unique.Length) return null;
            bool iron = guard && tier == 2;
            var forge = iron ? ForgeWorkReceipt.Resolve(actor, zone) : null;
            if (iron && forge == null) return null;
            var site = forge == null ? null : zone.GetEntityCell(forge);
            var exactHost = RouteWorkMenu.Identity(host);
            var unchanged = CargoFittingsPart.Snapshot(host);
            int revision = gear.Revision;
            var counts = costs.Select(SecondExplorationActions.Units).ToArray();
            var identities = costs.Select(RouteWorkMenu.Identity).ToArray();
            Func<bool> fitted = null;
            bool Current() => gear.ParentEntity == host && exactHost() && Ready(gear, actor, zone)
                && (carried ? PreparationActions.Carried(actor, host) : zone.GetEntityCell(host) == at)
                && (!iron || ForgeWorkReceipt.Near(actor, forge, zone) && ForgeWorkReceipt.Ready(forge, zone)
                    && zone.GetEntityCell(forge) == site)
                && zone.GetEntityCell(actor) == from && actor.GetPart<InventoryPart>() == pack;
            bool Before() => Current() && unchanged() && costs.Select((item, i) => identities[i]()
                && Material(actor, item, materials[i]) && SecondExplorationActions.Units(item) == counts[i]).All(ok => ok);
            bool After() => Current() && fitted?.Invoke() == true && gear.Revision == revision + 1
                && (!carried || CarriedStorage.FitsCombinedLoad(pack, 0));
            string key = $"ImproveCargo|{slot}|{tier}|{host.ID}";
            return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = at, Key = key,
                Label = $"fit {label} {(tier == 1 ? "I" : "II")} (+2 lb)",
                Hint = guard ? (iron ? "Work one choir-iron ore at this forge. " : "Use two salvaged timber. ")
                    + GuardHint(host, tier) + " One action."
                    : "Use one salvaged timber and one knotflax cord. " + FrameHint(host, tier) + " One action.",
                Claims = unique, Before = Before, After = After,
                Apply = tx =>
                {
                    if (!Before() || iron && !ForgeWorkReceipt.Begin(actor, zone, tx, key, forge) || !Before()) return false;
                    if (!Spend(pack, costs, tx) || !Current() || !unchanged()) return false;
                    tx.Do(() =>
                    {
                        if (guard) gear.Guard = tier;
                        else gear.Frame = tier;
                        gear.Revision++;
                        fitted = CargoFittingsPart.Snapshot(host);
                    }, () =>
                    {
                        if (gear.Revision != revision + 1 || (guard ? gear.Guard : gear.Frame) != tier) return;
                        if (guard) gear.Guard = previous;
                        else gear.Frame = previous;
                        gear.Revision = revision;
                        pack.RefreshHandlingCarryPenalty();
                    });
                    pack.RefreshHandlingCarryPenalty();
                    return After();
                },
                Publish = () => { if (actor.HasTag("Player")) MessageLog.Add($"You fit the {label}."); }
            };
        }

        internal static bool Spend(InventoryPart pack, List<Entity> costs, InventoryTransaction tx)
        {
            var receipt = InventoryTransferSnapshot.Capture(pack);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => costs.All(item => pack.TryStageConsumeOne(item, tx)))) return false;
            receipt.WatchChangedOwners(tx);
            return true;
        }
    }
}
