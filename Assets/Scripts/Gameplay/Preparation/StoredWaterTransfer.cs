using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>The carried receiver offers the same exact draw on its own
    /// menu and on the visible box. Neither vessel ever changes hands.</summary>
    internal static class StoredWaterTransfer
    {
        const string Prefix = "DrawStoredWater|";
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static bool Handle(Part receiver, GameEvent e)
        {
            if (!RouteWorkMenu.Act(receiver.ParentEntity, e, receiver))
            {
                MessageLog.Add("Check your vessel and the water in the box again.");
                return true;
            }
            e.Handled = true;
            return false;
        }

        static bool FreeBox(Entity box) => !box.HasPart<RentalPart>() && !box.HasTag("Rentable")
            && !LocalPorterReservationPart.Blocks(box) && !MaterialProcessService.IsProtected(box);

        internal static bool SingleVessel(Entity vessel) => vessel.Parts.Count(p => p is WaterskinPart or LiquidVesselPart) == 1
            && vessel.Parts.Count(p => p is PhysicsPart) == 1 && vessel.Parts.Count(p => p is StackerPart) <= 1
            && (vessel.GetPart<StackerPart>()?.StackCount ?? 1) == 1 && !vessel.HasEffect<BrokenEffect>();

        static IEnumerable<(Entity Vessel, int Initial, int Capacity)> Eligible(
            Entity actor, MaterialProcessStock stock, bool carried)
        {
            var items = carried ? actor.GetPart<InventoryPart>().Objects : stock.Container.Contents;
            foreach (var item in items)
            {
                if (item == null || !WaterTransferActions.WaterLevel(item, out int amount, out int cap)
                    || !SingleVessel(item) || !stock.Available(item, carried: carried)) continue;
                if (carried ? amount < cap && PreparationActions.Carried(actor, item)
                    : amount > 0 && stock.Contains(item))
                    yield return (item, amount, cap);
            }
        }

        internal static bool Offer(Part part, Entity actor, Zone zone, InventoryActionList rows)
        {
            var receiver = part.ParentEntity;
            if (rows == null || actor?.HasTag("Player") != true || !RouteWorkMenu.ActorReady(actor, zone)
                || !WaterTransferActions.Vessel(actor, receiver, out int before, out int cap) || before == cap) return false;
            int start = rows.Actions.Count;
            // Keep choices for every box in one menu, even while inspecting
            // a single cell. Re-opening the same selection retains its key.
            RouteWorkMenu.Rows(receiver, actor, zone, rows, Choices(actor, zone, receiver), true, packSource: part);
            return rows.Actions.Count > start;
        }

        static IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone, Entity receiver)
        {
            var here = zone.GetEntityCell(actor);
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<ContainerPart>())
            {
                if (box.BlueprintName != "CampBox" || !WorldResourceActions.Nearby(actor, box, zone)
                    || !WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box))
                    || !FreeBox(box) || MaterialProcessStock.Resolve(actor, box, zone) is not { } stock) continue;
                var sources = WaterTransferActions.NameVessels(Eligible(actor, stock, false)).ToList();
                if (sources.Count == 0) continue;
                var target = WaterTransferActions.NameVessels(Eligible(actor, stock, true)).FirstOrDefault(v => v.Vessel == receiver);
                if (target.Vessel == null) continue;
                var at = zone.GetEntityCell(box);
                string bearing = at == here ? "here" : SoundingRodPart.Bearing(at.X - here.X, at.Y - here.Y);
                string place = WaterVesselService.CarrierName(box);
                string into = InventoryPart.GetUnitDisplayName(receiver) + (target.Number == 0 ? "" : " " + target.Number);
                foreach (var source in sources)
                {
                    var donor = source.Vessel;
                    int move = Math.Min(source.Initial, target.Capacity - target.Initial);
                    string from = $"{source.Name} ({source.Initial}/{source.Capacity})";
                    string targetName = WaterVesselService.CarrierName(receiver), donorName = WaterVesselService.CarrierName(donor);
                    var sameDonor = RouteWorkMenu.Identity(donor);
                    var sameReceiver = RouteWorkMenu.Identity(receiver);

                    bool Current(int moved) => RouteWorkMenu.ActorReady(actor, zone) && stock.Contains(donor) && FreeBox(box)
                        && WorldResourceActions.DisclosedGroundOccupant(box, zone, at) && WaterVesselService.CarrierName(box) == place
                        && sameDonor() && sameReceiver() && SingleVessel(donor) && SingleVessel(receiver)
                        && WaterVesselService.CarrierName(receiver) == targetName && WaterVesselService.CarrierName(donor) == donorName
                        && PreparationActions.Carried(actor, receiver) && stock.Available(donor) && stock.Available(receiver, carried: true)
                        && WaterTransferActions.WaterLevel(donor, out int left, out int supply) && left == source.Initial - moved && supply == source.Capacity
                        && WaterTransferActions.Vessel(actor, receiver, out int filled, out int capacity) && filled == target.Initial + moved && capacity == target.Capacity;
                    bool Ready() => Current(0);

                    // A later failing settlement may have independently drunk
                    // from the receiver or topped up the supply. Reverse only
                    // the water still present that can go back where it came from.
                    void ReturnWater()
                    {
                        if (!sameDonor() || !sameReceiver()
                            || !WaterTransferActions.WaterLevel(donor, out int available, out int limit)
                            || !WaterTransferActions.WaterLevel(receiver, out int held, out _)) return;
                        int refund = Math.Min(move, Math.Min(held, limit - available));
                        if (refund <= 0) return;
                        WaterTransferActions.SetUnits(receiver, held - refund);
                        WaterTransferActions.SetUnits(donor, available + refund);
                    }

                    yield return new RouteWorkMenu.Entry
                    {
                        Actor = actor, Zone = zone, Cell = here, WorldTarget = box, Group = ToolGroups.Fill,
                        Key = Prefix + Uri.EscapeDataString(box.ID) + "|" + Uri.EscapeDataString(donor.ID),
                        Claims = new[] { box, donor },
                        Label = $"fill with {move} water from {from} · {place} ({bearing})",
                        WorldChoice = $"fill {into} ({target.Initial}/{target.Capacity}) · {move} water from {from}",
                        Hint = $"One turn. The {target.Name} in your pack will hold {target.Initial + move}/{target.Capacity}. "
                            + $"The {source.Name} in the {place} will have {source.Initial - move}/{source.Capacity} left.",
                        Before = Ready, After = Ready,
                        Apply = tx =>
                        {
                            // Leave both quantities untouched during vetoable events.
                            // An independent drink or forced drop must survive cancellation.
                            bool written = false;
                            var audio = WorldAudioUtility.Take(actor, receiver, zone, WorldAudioCue.WaterPour, box, false, () => Current(move));
                            tx.ApplyAtCommit(() =>
                            {
                                if (!Ready()) throw new InvalidOperationException("The water or its destination changed.");
                                WaterTransferActions.SetUnits(donor, source.Initial - move);
                                WaterTransferActions.SetUnits(receiver, target.Initial + move);
                                written = true;
                            }, () =>
                            {
                                if (written) ReturnWater();
                            });
                            tx.AfterCommit(() =>
                            {
                                audio?.Publish();
                                Diag.Record("event", "StoredWaterTransferred", actor, donor,
                                    new { box = box.ID, destination = receiver.ID, amount = move });
                                MessageLog.Add($"You transfer {move} water to your {target.Name}. "
                                    + $"The {source.Name} in the {place} ({bearing}) now holds {source.Initial - move}/{source.Capacity}.");
                            });
                            return true;
                        }
                    };
                }
            }
        }
    }
}
