using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CavesOfOoo.Core
{
    // A trace is a proposal, held only while looking at the sheet. Pin the
    // physical pieces here. Only the grid of marks can reach a saved item.
    internal sealed class ShelterTrace
    {
        internal readonly string Grid;
        internal readonly int Facing;
        internal readonly bool OmitsBedroll;
        readonly List<(Entity piece, string id, int serial)> pieces;
        readonly string prior;

        ShelterTrace(string grid, int facing, List<(Entity, string, int)> pieces, string prior)
        {
            Grid = grid;
            Facing = facing;
            this.pieces = pieces;
            OmitsBedroll = pieces.Any(p => p.Item1.GetPart<PackableFixturePart>().Kind == CampKinds.Bedroll);
            this.prior = prior;
        }

        internal bool SameAs(ShelterTrace other)
            => other != null && prior == other.prior && Grid == other.Grid && pieces.SequenceEqual(other.pieces);

        internal static ShelterTrace Read(ShelterPlanPart plan, Entity reader, Zone zone, Cell origin, int left, int top, out string hint)
        {
            int n = plan.Size;
            var grid = new StringBuilder("1:");
            var pieces = new List<(Entity, string, int)>();
            bool bench = false;
            int doorAxis = -1;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                hint = "Move the outline onto a fully visible room.";
                if (!zone.InBounds(left + x, top + y)) return null;
                var cell = zone.GetCell(left + x, top + y);
                if (!RouteWorkMenu.Visible(cell)) return null;
                char mark = 'o';
                bool fitted = false;
                bool edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                foreach (var item in cell.Occupants)
                {
                    if (!WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)
                        || item.HasTag(WorldInteractionSystem.WorldMetadataTag) || item.HasTag("Creature")) continue;
                    var fitting = item.GetPart<PackableFixturePart>();
                    if (fitting == null || item.GetPart<InstallablePart>()?.State != InstallablePart.Installed)
                    {
                        // Loose items on the floor never become part of a drawing.
                        if (item.HasTag("Wall") || item.HasTag("Solid") || item.GetPart<PhysicsPart>()?.Solid == true
                            || item.HasPart<DoorPart>()) { hint = "Use a room with timber walls and clear floors."; return null; }
                        continue;
                    }
                    hint = "Sketch only your own installed pieces.";
                    if (!HeldFixtureActions.IsPlayerHeld(item) || item.GetPart<PhysicsPart>()?.Takeable != false
                        || string.IsNullOrEmpty(item.ID) || item.GetPart<DestructiblePart>() is { Gone: true } or { HP: <= 0 }
                        || PackableFixtureRegistry.Get(fitting.Kind)?.Blueprint != item.BlueprintName) return null;
                    if (fitted) { hint = "Use one fitting per square."; return null; }
                    fitted = true;
                    switch (fitting.Kind)
                    {
                        case CampKinds.Wall when item.HasTag("Wall") && item.GetPart<PhysicsPart>().Solid:
                            mark = '#'; break;
                        case CampKinds.Door when item.GetPart<DoorPart>() is {} hinge:
                            mark = 'D'; doorAxis = hinge.QuarterTurns & 1; break;
                        case CampKinds.Box when item.HasPart<ContainerPart>():
                            mark = 'B'; break;
                        case CampKinds.Bench when item.HasPart<ForgePart>():
                            mark = 'W';
                            if (Math.Max(Math.Abs(origin.X - cell.X), Math.Abs(origin.Y - cell.Y)) == 1
                                && !item.HasEffect<BrokenEffect>() && !LocalPorterReservationPart.Blocks(item)
                                && StationReadiness.Evaluate(item, zone, "forge", out _)) bench = true;
                            break;
                        case CampKinds.Awning when item.HasPart<ShadePart>():
                            mark = 'A'; break;
                        // A personal bedroll rests on walkable floor. Pin it during
                        // review, but never add it to the drawing or a parts order.
                        case CampKinds.Bedroll when !edge && !item.GetPart<PhysicsPart>().Solid
                            && item.GetPart<BedPart>() is { } bed && bed.Owner == reader.ID:
                            break;
                        default: hint = "Use only walls, a door, boxes, benches or awnings."; return null;
                    }
                    pieces.Add((item, item.ID, fitting.PlacementSerial));
                }
                if (edge != (mark is '#' or 'D')) { hint = "Fit the outline over an existing room."; return null; }
                grid.Append(mark);
            }
            string result = grid.ToString();
            int facing = plan.SketchFacing(result);
            if (facing < 0 || doorAxis != (facing & 1))
            { hint = "Use one door with a clear way inside."; return null; }
            if (!bench) { hint = "Stand beside your working bench in the room."; return null; }
            hint = null;
            return new ShelterTrace(result, facing, pieces, plan.Sketch);
        }
    }
}
