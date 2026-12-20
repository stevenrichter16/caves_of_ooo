using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    // Build a shell on the ground. It has public cargo access and can be
    // hauled away immediately. It never enters the pack as a loose fixture.
    internal static class FreightBoxWork
    {
        const string Prefix = "BuildFreightBox|";
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static IEnumerable<RouteWorkMenu.Entry> Choices(PackableFixturePart kit, Entity actor, Zone zone)
        {
            var bench = kit.ParentEntity;
            if (actor?.HasTag("Player") != true || zone == null || kit.Kind != CampKinds.Bench
                || bench?.BlueprintName != "CampBench" || !HeldFixtureActions.IsPlayerHeld(bench)
                || actor.GetPart<InventoryPart>() is not { } pack || !ForgeWorkReceipt.Near(actor, bench, zone)
                || WorldLocationContext.For(zone) is not { } map || map.ActiveZone != zone
                || map.Factory?.Blueprints.ContainsKey("FreightBox") != true) yield break;

            var costs = new List<Entity>();
            bool Supply(string kind, int count)
            {
                foreach (var item in pack.Objects)
                {
                    if (!CargoWorkService.Material(actor, item, kind) || item.GetPart<PhysicsPart>()?.Weight != 1) continue;
                    int take = Math.Min(BarterDeal.Units(item), count);
                    for (int i = 0; i < take; i++) costs.Add(item);
                    count -= take;
                    if (count == 0) return true;
                }
                return false;
            }
            if (!Supply("SalvagedTimber", 8) || !Supply("KnotflaxCord", 4)) yield break;
            var items = costs.Distinct().ToArray();
            if (items.Length != items.Select(e => e.ID).Distinct().Count()) yield break;
            var counts = items.Select(BarterDeal.Units).ToArray();
            var sources = items.Select(RouteWorkMenu.Identity).ToArray();
            var station = zone.GetEntityCell(bench);
            var from = zone.GetEntityCell(actor);
            var serial = kit.PlacementSerial;
            var factory = map.Factory;
            bool Ready() => RouteWorkMenu.ActorReady(actor, zone) && actor.GetPart<InventoryPart>() == pack
                && zone.GetEntityCell(actor) == from && zone.GetEntityCell(bench) == station
                && kit.ParentEntity == bench && kit.PlacementSerial == serial && HeldFixtureActions.IsPlayerHeld(bench)
                && WorldLocationContext.For(zone) == map && map.ActiveZone == zone && map.Factory == factory
                && ForgeWorkReceipt.Near(actor, bench, zone) && ForgeWorkReceipt.Ready(bench, zone)
                && WorldResourceActions.DisclosedGroundOccupant(bench, zone, station);
            if (from == null || station == null || !Ready()) yield break;

            var spec = new PlacementSpec { GroundClass = PlacementCheck.OpenGround, Solid = true };
            for (int x = from.X - 1; x <= from.X + 1; x++)
            for (int y = from.Y - 1; y <= from.Y + 1; y++)
            {
                var at = zone.GetCell(x, y);
                if (at == station || at == from || !RouteWorkMenu.Visible(at)
                    || Math.Abs(x - station.X) > 1 || Math.Abs(y - station.Y) > 1) continue;
                bool Clear() => Ready() && RouteWorkMenu.Visible(at)
                    && PlacementCheck.Evaluate(map, zone, at.X, at.Y, spec).Ok;
                bool Before() => Clear() && items.Select((item, i) => sources[i]()
                    && BarterDeal.Units(item) == counts[i] && CargoWorkService.Material(actor, item, item.BlueprintName)
                    && item.GetPart<PhysicsPart>()?.Weight == 1).All(ok => ok);
                string key = $"{Prefix}{bench.ID}|{x}|{y}";
                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = station, Key = key, Claims = items,
                    Group = "Build light freight box", Label = $"build light freight box at {x},{y}",
                    Hint = "Use 8 salvaged timber and 4 knotflax cord. Public box, 12 lb empty. Holds 16 lb in two stacks.",
                    Before = Before, After = Clear,
                    Apply = tx =>
                    {
                        if (!Before() || !ForgeWorkReceipt.Begin(actor, zone, tx, key, bench) || !Before()
                            || !CargoWorkService.Spend(pack, costs, tx)) return false;
                        var box = factory.CreateEntity("FreightBox");
                        if (box?.GetPart<CargoProfilePart>() is not { Valid: true, BasePayload: 16, Entries: 2 }
                            || box.GetPart<PublicCargoStoragePart>() == null || box.GetPart<CargoFittingsPart>() is not { Known: true }
                            || box.GetPart<ContainerPart>().Contents.Count != 0 || HandlingService.GetWeight(box) != 12
                            || box.SpatialZone != null || !tx.TryClaim(box, actor, key)) return false;
                        // Publish a usable solid box only after all vetoes and
                        // wallet checks, keeping placement in the same receipt.
                        tx.ApplyAtCommit(() =>
                        {
                            if (!Clear() || !zone.AddEntity(box, at.X, at.Y))
                                throw new InvalidOperationException("The freight box site is no longer clear.");
                        }, () => { if (zone.GetEntityCell(box) == at) zone.RemoveEntity(box); });
                        tx.AfterCommit(() => MessageLog.Add("You build a light freight box."));
                        return true;
                    }
                };
            }
        }
    }
}
