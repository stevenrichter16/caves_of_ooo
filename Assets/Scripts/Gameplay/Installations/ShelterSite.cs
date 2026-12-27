using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    // A temporary view of the drawing over the ground the reader can see.
    // Never a placement permit. In particular, the full PlacementCheck may
    // inspect undisclosed occupants and adjacent cells. Do not run it here.
    internal sealed class ShelterSite
    {
        internal enum State { Unseen, Open, Add, Here, Stone, Blocked, Hazard, Edge, Move }
        internal sealed class Tile
        {
            internal char Mark;
            internal State State;
            internal bool Reader, Rock, InPlace, ThinShade, WallAtDoor, Threshold;
        }

        internal sealed class Survey
        {
            internal Tile[,] Tiles;
            internal State Approach;
            internal bool Restricted, ThinShade, LoadedBox, WallAtDoor;
            internal int Here, Stone, Unknown, Problems;
            internal readonly List<(ShelterPlanPart.Requirement part, int here, int missing, bool uncertain)> Parts = new();
        }

        readonly Entity reader, paper;
        readonly string id;
        readonly Zone zone;
        readonly Cell origin;
        readonly ShelterPlanPart plan;
        int left, top, originalTurns;
        string stored;
        ShelterTrace draft;
        bool reverse;
        internal bool Pending => draft != null;
        internal bool OmitsBedroll => draft?.OmitsBedroll == true;
        internal bool CanFlip => plan.HasSketch && !Pending;
        internal string Side => Pending ? "Review" : reverse ? "My sketch" : "Printed";
        internal string SaveLabel => plan.HasSketch ? "Replace sketch" : "Save sketch";
        internal string Message { get; private set; }
        internal bool Warning { get; private set; }
        string Face => draft?.Grid ?? (reverse ? stored : null);

        internal void Trace()
        {
            draft = ShelterTrace.Read(plan, reader, zone, origin, left, top, out var hint);
            Warning = draft == null;
            Message = hint;
            if (draft == null) return;
            originalTurns = Turns;
            Turns = draft.Facing;
        }

        internal void CancelTrace()
        {
            draft = null;
            Turns = originalTurns;
            Message = null;
        }

        internal void SaveTrace()
        {
            var current = ShelterTrace.Read(plan, reader, zone, origin, left, top, out _);
            if (!draft.SameAs(current))
            {
                CancelTrace();
                Warning = true;
                Message = "The room changed. Sketch it again.";
                return;
            }
            plan.Sketch = stored = draft.Grid;
            draft = null;
            reverse = true;
            Warning = false;
            Message = "Sketch saved. The printed plan is intact.";
        }

        internal void Flip()
        {
            if (CanFlip) reverse = !reverse;
            Message = null;
        }

        internal int Turns { get; private set; }
        internal int Size => plan.Size;
        static readonly (int x, int y)[] Steps = { (0,-1), (1,0), (0,1), (-1,0) };

        internal static bool CanTry(Entity actor, Zone zone, Entity sheet)
            => sheet?.GetPart<ShelterPlanPart>() is { Known: true } part && part.ParentEntity == sheet
                && WorldResourceActions.ActorCurrent(actor, zone) && actor.HasTag("Player")
                && WorldResourceActions.Carried(actor, sheet) && LooseStock.IsFree(sheet);

        internal ShelterSite(Entity actor, Zone location, Entity sheet)
        {
            reader = actor;
            zone = location;
            origin = zone.GetEntityCell(reader);
            paper = sheet;
            id = sheet.ID;
            plan = paper.GetPart<ShelterPlanPart>();
            stored = plan.Sketch;
            reverse = plan.HasSketch;
            if (reverse) Turns = plan.SketchFacing(stored);
            left = origin.X - (Size - 1) / 2;
            top = origin.Y - (Size - 1) / 2;
        }

        internal bool Current(Entity actor, Zone location, Entity sheet)
            => reader == actor && zone == location && paper == sheet && paper.ID == id
                && paper.GetPart<ShelterPlanPart>() == plan && zone.GetEntityCell(reader) == origin
                && plan.Sketch == stored && CanTry(reader, zone, paper);

        internal void Rotate() { Message = null; Turns = (Turns + 1) % 4; }

        // The traveler must stay in the outline. Shifting is useful for
        // aligning an existing corner without spending a turn to walk.
        internal void Shift(int direction)
        {
            Message = null;
            var (dx, dy) = Steps[direction];
            left = Math.Clamp(left + dx, origin.X - Size + 1, origin.X);
            top = Math.Clamp(top + dy, origin.Y - Size + 1, origin.Y);
        }

        bool Fits(Entity item, char mark)
        {
            if (!HeldFixtureActions.IsPlayerHeld(item) || item.GetPart<PhysicsPart>()?.Takeable != false
                || item.GetPart<DestructiblePart>()?.Gone == true || (mark != 'A' && item.HasEffect<BrokenEffect>())
                || item.GetPart<PackableFixturePart>() is not { } fitting
                || PackableFixtureRegistry.Get(fitting.Kind)?.Blueprint != item.BlueprintName) return false;
            return mark switch
            {
                '#' => fitting.Kind == CampKinds.Wall && item.HasTag("Wall") && item.GetPart<PhysicsPart>().Solid,
                'D' => fitting.Kind == CampKinds.Door && item.GetPart<DoorPart>() is {} door
                    && door.QuarterTurns % 2 == Turns % 2,
                'B' => fitting.Kind == CampKinds.Box && item.HasPart<ContainerPart>(),
                'W' => fitting.Kind == CampKinds.Bench && item.HasPart<ForgePart>(),
                'A' => fitting.Kind == CampKinds.Awning && item.HasPart<ShadePart>(),
                _ => false
            };
        }

        Tile Read(int x, int y, char mark)
        {
            var tile = new Tile { Mark = mark };
            if (!zone.InBounds(x, y)) { tile.State = State.Edge; return tile; }
            var cell = zone.GetCell(x, y);
            if (!RouteWorkMenu.Visible(cell)) return tile;
            tile.Reader = cell == origin;
            bool path = mark == 'o', obstruction = false, solid = false;
            Entity rock = null;
            bool bare = !cell.IsInterior;
            foreach (var item in cell.Occupants)
            {
                if (item == reader || !WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)
                    || item.HasTag(WorldInteractionSystem.WorldMetadataTag)) continue;
                if (!path && Fits(item, mark))
                {
                    tile.InPlace = true;
                    if (mark == 'A') tile.ThinShade = !item.GetPart<ShadePart>().IntactCanopy();
                    continue;
                }
                if (mark == 'D' && Fits(item, '#')) tile.WallAtDoor = true;
                if (path && item.HasPart<DoorPart>()) tile.Threshold = true;
                bool reserved = PlacementCheck.RouteSurface(item) || PlacementCheck.ReservesGround(item) || item.HasPart<CropPart>();
                bool blocks = item.HasTag("Solid") || item.GetPart<PhysicsPart>()?.Solid == true
                    || item.GetPart<DoorPart>()?.IsClosed == true || item.HasTag("Creature")
                    || item.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true;
                solid |= blocks;
                obstruction |= blocks || reserved || !item.HasTag("Terrain")
                    || (mark == 'D' && !DoorPart.IsBareGround(item));
                if (mark != '#') continue;
                if (reserved) bare = false;
                if (DoorPart.IsBareGround(item)) continue;
                if (rock != null || !PlacementCheck.IsStoneWall(item) || item.HasPart<InstallationMarkerPart>()
                    || item.HasPart<SpatialFootprintPart>() || item.HasPart<DoorPart>() || item.HasPart<ContainerPart>()
                    || item.HasTag("Owned") || item.HasTag("Quest") || item.HasPart<LockPart>()
                    || item.HasPart<SealedLibraryBarrierPart>()
                    || item.GetPart<ThermalPart>() is {} heat && !(heat.Temperature < CookingService.MinimumFiniteCookingTemperature))
                    bare = false;
                else rock = item;
            }
            if (PlacementCheck.ObservedGroundHazard(zone, cell)) tile.State = State.Hazard;
            else if (path) tile.State = solid ? State.Blocked : State.Open;
            else if (tile.InPlace) tile.State = State.Here;
            else if (x < PlacementCheck.EdgeCells || y < PlacementCheck.EdgeCells
                || x >= Zone.Width - PlacementCheck.EdgeCells || y >= Zone.Height - PlacementCheck.EdgeCells)
                tile.State = State.Edge;
            else if (obstruction) { tile.State = State.Blocked; tile.Rock = bare && rock != null; }
            else tile.State = tile.Reader ? State.Move : State.Add;
            return tile;
        }

        internal Survey Inspect()
        {
            var view = new Survey { Tiles = new Tile[Size, Size] };
            var manager = WorldLocationContext.For(zone);
            view.Restricted = manager != null && HeldPlaceZones.RefusalCode(HeldPlaceZones.Classify(manager, zone.ZoneID)) != null;
            string face = Face;
            int rotation = face == null ? Turns : (Turns + 4 - plan.SketchFacing(face)) % 4;
            int landingX = 0, landingY = 0;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var mark = plan.At(x, y, rotation, face);
                view.Tiles[x,y] = Read(left + x, top + y, mark);
                if (mark != 'D') continue;
                var (dx, dy) = Steps[Turns];
                var step = Read(left + x + dx, top + y + dy, 'o');
                view.Approach = step.Threshold ? State.Blocked : step.State;
                landingX = x - dx;
                landingY = y - dy;
            }
            // A landing must remain usable if the neighbouring door closes.
            var inside = view.Tiles[landingX, landingY];
            if (inside.Threshold) inside.State = State.Blocked;

            // Only credit a visibly continuous backing on the planned wall.
            // Natural rock is useful, but never becomes a recoverable panel.
            bool Rock(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size && view.Tiles[x,y].Rock;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                if (view.Restricted || !Rock(x,y)) continue;
                if (Rock(x+1,y) && Rock(x+2,y))
                    for (int i = 0; i < 3; i++) view.Tiles[x+i,y].State = State.Stone;
                if (Rock(x,y+1) && Rock(x,y+2))
                    for (int i = 0; i < 3; i++) view.Tiles[x,y+i].State = State.Stone;
            }
            foreach (var tile in view.Tiles)
            {
                if (tile.InPlace) view.Here++;
                view.ThinShade |= tile.ThinShade;
                view.WallAtDoor |= tile.WallAtDoor;
                if (tile.State == State.Stone) view.Stone++;
                if (tile.State == State.Unseen) view.Unknown++;
                if (tile.State is State.Edge or State.Blocked or State.Hazard) view.Problems++;
            }
            foreach (var part in plan.Requirements(reader, face))
            {
                var slots = view.Tiles.Cast<Tile>().Where(tile => tile.Mark == part.Mark);
                int here = slots.Count(tile => tile.InPlace || tile.State == State.Stone);
                if (part.UsesLimited(here))
                {
                    if (part.Mark == 'A') view.ThinShade = true;
                    if (part.Mark == 'B') view.LoadedBox = true;
                }
                int missing = Math.Max(0, part.Missing - here);
                view.Parts.Add((part, here, missing, missing > 0 && slots.Any(tile => tile.State == State.Unseen)));
            }
            return view;
        }
    }
}
