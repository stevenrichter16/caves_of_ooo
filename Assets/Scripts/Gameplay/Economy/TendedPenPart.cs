using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>One gate faces a row of livestock. A keeper works from the
    /// open threshold, with one measure available per living animal in reach.</summary>
    public sealed class TendedPenPart : Part
    {
        public string Species;
        public int InwardX, InwardY;
        public bool FillGourd;

        internal IEnumerable<Entity> Stock()
        {
            var zone = ParentEntity?.SpatialZone;
            var gate = zone?.GetEntityCell(ParentEntity);
            if (gate == null) yield break;
            for (int across = -1; across <= 1; across++)
            {
                var cell = zone.GetCell(gate.X + InwardX - across * InwardY, gate.Y + InwardY + across * InwardX);
                if (cell == null) continue;
                foreach (var animal in cell.Objects)
                    if (animal.BlueprintName == Species && animal.HasTag("Creature") && !animal.HasTag("Player")
                        && animal.GetTag("Stockyard") == ParentEntity.ID
                        && LocalGatheringClaims.Alive(animal) && LocalLabor.Sound(animal)
                        && animal.SpatialZone == zone && zone.GetEntityCell(animal) == cell
                        && animal.GetPart<BrainPart>() is { PartyLeader: null })
                        yield return animal;
            }
        }

        internal bool CanReach(Entity worker)
        {
            var zone = ParentEntity?.SpatialZone;
            return zone != null && worker.SpatialZone == zone
                && zone.GetEntityCell(worker) == zone.GetEntityCell(ParentEntity)
                && ParentEntity.GetPart<DoorPart>() is { IsClosed: false };
        }

        internal TravelPoint Approach(Cell gate) =>
            new TravelPoint(gate.ParentZone.ZoneID, gate.X - InwardX, gate.Y - InwardY);
    }

    /// <summary>Fit a small stockyard on unused level ground. A clear ring
    /// leaves a walk around all four sides without consuming a road or doorway.</summary>
    internal static class Stockyard
    {
        internal static Entity Place(Entity world, Entity anchor, string species, string name, bool staffed = true)
        {
            var zone = anchor?.SpatialZone;
            var origin = zone?.GetEntityCell(anchor);
            var map = WorldLocationContext.For(zone);
            if (origin == null || map?.Factory == null) return null;
            var protectedCells = new HashSet<Cell>();
            if (world.GetPart<EstablishedRoadPart>() is { } roads)
                foreach (var road in roads.Published)
                    foreach (var p in road.Outward.Concat(road.Home))
                        if (p.ZoneID == zone.ZoneID) protectedCells.Add(zone.GetCell(p.X, p.Y));

            bool Clear(int x, int y)
            {
                var c = zone.GetCell(x, y);
                return c != null && x > 0 && x < Zone.Width - 1 && y > 0 && y < Zone.Height - 1
                    && !c.IsFoundation && !c.IsInterior && c.Objects.Count == 1 && c.Objects[0].BlueprintName == "Grass"
                    && !protectedCells.Contains(c) && !zone.GenReservedCells.Contains((x, y))
                    && (zone.UpperLayout == null || zone.GetCell(x, y, WalkLevel.Upper) == null);
            }

            // A porter can be standing in the shop doorway at founding.
            // Preview a vacated stance for scheduled carriers only. At departure
            // and at every step the actual occupant still blocks the worker.
            var carriers = world.Parts.OfType<TradeServicePart>().Select(line => line.Worker).ToHashSet();
            var ground = new TravelGround(map, zone.ZoneID, anchor, null);
            var reachable = new HashSet<Cell>();
            var seen = new HashSet<Cell> { origin };
            var queue = new Queue<Cell>();
            queue.Enqueue(origin);
            while (staffed && queue.Count > 0)
            {
                var here = queue.Dequeue();
                foreach (var d in TravelGround.Directions)
                {
                    var c = zone.GetCell(here.X + d.x, here.Y + d.y);
                    if (c == null || !seen.Add(c)) continue;
                    var surface = ground.Read(new TravelPoint(zone.ZoneID, c.X, c.Y), false, c.Objects.FirstOrDefault(carriers.Contains));
                    if (!surface.Passable || surface.Risk != WalkRisk.Clear) continue;
                    reachable.Add(c);
                    queue.Enqueue(c);
                }
            }
            var sites = from y in Enumerable.Range(2, Zone.Height - 4)
                        from x in Enumerable.Range(2, Zone.Width - 4)
                        where Clear(x, y)
                        orderby Math.Abs(x - origin.X) + Math.Abs(y - origin.Y), y, x
                        select (x, y);
            foreach (var (x, y) in sites)
            foreach (var d in TravelGround.Directions)
            {
                (int x,int y) At(int side, int depth) => (x + depth*d.x - side*d.y, y + depth*d.y + side*d.x);
                bool Fits()
                {
                    for (int row = -1; row <= 4; row++)
                    for (int side = -3; side <= 3; side++)
                    {
                        var p = At(side, row);
                        if (!Clear(p.x, p.y) || staffed && !reachable.Contains(zone.GetCell(p.x, p.y))) return false;
                    }
                    return true;
                }
                if (!Fits()) continue;
                var pen = new TendedPenPart { Species = species, InwardX = d.x, InwardY = d.y };
                var gate = map.Factory.CreateEntity("SpreadFieldGate");
                if (gate?.GetPart<DoorPart>() is not { IsClosed: true } door) return null;
                door.QuarterTurns = d.x == 0 ? 0 : 1;
                gate.GetPart<RenderPart>().DisplayName = name + " gate";
                gate.GetPart<ExaminablePart>().Description = staffed
                    ? "Tended by the " + anchor.GetDisplayName() + "." : "This pen has no keeper.";
                gate.AddPart(pen);
                bool placed = BusinessAction.Try(tx =>
                {
                    for (int row = 0; row < 4; row++)
                    for (int side = -2; side <= 2; side++)
                    {
                        var p = At(side, row);
                        bool animal = row == 1 && Math.Abs(side) == 1;
                        if (!animal && row != 0 && row != 3 && Math.Abs(side) < 2) continue;
                        var piece = row == 0 && side == 0 ? gate : map.Factory.CreateEntity(animal ? species : "Hedge");
                        if (piece == null) return false;
                        if (piece.BlueprintName == "Hedge") piece.SetTag("PenHedge");
                        if (animal)
                        {
                            if (piece.GetPart<BrainPart>() is not { } brain) return false;
                            piece.SetTag("Stockyard", gate.ID);
                            piece.SetTag("Faction", anchor.GetTag("Faction"));
                            brain.Wanders = brain.WandersRandomly = false;
                            brain.Passive = true;
                            brain.Stay(p.x, p.y);
                        }
                        bool added = false;
                        tx.Do(() => added = zone.AddEntity(piece, p.x, p.y), () => { if (added) zone.RemoveEntity(piece); });
                        if (!added) return false;
                    }
                    return true;
                });
                return placed ? gate : null;
            }
            return null;
        }
    }
}
