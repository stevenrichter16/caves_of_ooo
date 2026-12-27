using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Set down, take up and hand over (Docs/HOME-BASE-DESIGN.md sections 8.2 to 8.4, slice PB2a). One <b>same entity</b> moves between the pack and the ground: the same
    /// ID, contents, escrow and condition. Every step runs inside the native inventory transaction, so a refusal or a later outer failure restores the pack, the cell, the
    /// flags, the tag and the Parts exactly. Rows declare <see cref="ActionTime.OneAction"/> (spec S3): one action on commit, none on refusal.
    /// </summary>
    public static class HeldFixtureActions
    {
        const string NoTraySite = "no-tray-site";
        const string SetDownPrefix = "SetDown|", TakeUpPrefix = "TakeUp|", HandOverPrefix = "HandOver|", MakeCampPrefix = "MakeCamp|", PackUpPrefix = "PackUp|", MovePrefix = "MoveFixture|", NameCampPrefix = "NameCamp|";
        /// <summary>How far from the actor a kit can be moved to (Chebyshev). The kit itself must still be beside the actor to be lifted.</summary>
        public const int MoveReach = 2;
        /// <summary>The single "move" row's command. It is not a Part command: the interact menu intercepts it and opens a cell picker, and the move itself runs as <see cref="MoveCommand"/> once a cell is chosen.</summary>
        public const string PickMovePrefix = "MovePick|";
        /// <summary>How far from the actor "pack up camp" reaches for the things you keep (Chebyshev). Ordinary take-up still needs you beside the one thing.</summary>
        public const int PackUpReach = 4;
        /// <summary>The order "make camp" places kits in: the fire first, then what must be beside it, then the rest; unknown kinds last.</summary>
        static readonly string[] CampOrder = { CampKinds.Hearth, CampKinds.Still, CampKinds.Bench, CampKinds.Box };
        public const string OwnedTag = "Owned", PlayerOrigin = "Player";
        const string PickupReserved = "pickup-reserved";
        static readonly (int x, int y, string label)[] Directions =
        {
            (0,-1,"north"),(1,-1,"northeast"),(1,0,"east"),(1,1,"southeast"),
            (0,1,"south"),(-1,1,"southwest"),(-1,0,"west"),(-1,-1,"northwest")
        };

        public static bool IsCommand(string command) => command != null
            && (command.StartsWith(SetDownPrefix, StringComparison.Ordinal) || command.StartsWith(TakeUpPrefix, StringComparison.Ordinal)
                || command.StartsWith(HandOverPrefix, StringComparison.Ordinal) || command.StartsWith(MakeCampPrefix, StringComparison.Ordinal)
                || command.StartsWith(PackUpPrefix, StringComparison.Ordinal) || command.StartsWith(MovePrefix, StringComparison.Ordinal)
                || command.StartsWith(NameCampPrefix, StringComparison.Ordinal));

        /// <summary>Ground-class refusals for kits that work beside a particular source.</summary>
        public static string Reason(string code, PackableFixtureDefinition kit)
        {
            if (code == PlacementCheck.OpenNeighbours && PlacementCheck.CompactKind(kit?.Kind))
                return "Leave a clear working side. A timber panel or three visible stone walls in a row can form the back.";
            if (code == PlacementCheck.Foundation && kit?.GroundClass is PlacementCheck.ShoreGround or PlacementCheck.IntakeGround)
                return "A support fills this spot. Try a clear stretch of bank beside the water.";
            if (code == PlacementCheck.ClassSpecific && kit?.GroundClass == PlacementCheck.ShoreGround)
                return "It needs open ground right beside water it can fish: a wide pool of falling water, such as a cascade basin.";
            if (kit?.GroundClass == PlacementCheck.IntakeGround && code is PlacementCheck.ClassSpecific or PlacementCheck.OpenNeighbours)
                return "The intake needs a dry bank beside one mire pool, with the other sides open and clear.";
            if (code is PlacementCheck.PoiZone or PlacementCheck.ProtectedGround or PlacementCheck.Biome or PlacementCheck.ColumnPending
                && HeldPlaceZones.CampKit(kit?.Kind))
                return "No general camping in this area. Check Camp in Focus on the world map.";
            // A trap refused by the country it is in used to say only "Nothing can be set
            // down in this country", which reads as a dead end to someone who has just
            // woven one beside the flax. Say where it does go.
            if (kit?.GroundClass == PlacementCheck.ShoreGround && code is PlacementCheck.PoiZone or PlacementCheck.ProtectedGround
                or PlacementCheck.Biome or PlacementCheck.UnsupportedZone)
                return Reason(code) + " Carry it to open ground beside water it can fish: a wide pool of falling water, such as a cascade basin.";
            return Reason(code);
        }

        const string BedBusy = "bed-in-use";
        static bool BedInUse(Entity actor, Entity fixture, Zone zone)
            => fixture.GetPart<PackableFixturePart>()?.Kind == CampKinds.Bedroll
                && (fixture.GetPart<BedPart>() is not { Occupied: false } bed || bed.Owner != actor.ID
                    || PlayerFurnitureUse.HasOtherCreature(actor, fixture, zone));

        const string DoorBusy = "occupied-doorway";
        static bool ObstructedDoor(Entity fixture, Zone zone, Cell cell)
            => PackableFixturePart.IsDoorway(fixture) && (cell == null
                || fixture.GetPart<DoorPart>() is not DoorPart door || !string.IsNullOrEmpty(door.OwnerId)
                || fixture.HasPart<LockPart>() || DoorBraceActions.Blocked(fixture, zone)
                || cell.Occupants.Any(e => e != fixture && !DoorPart.IsBareGround(e)));

        public static string Reason(string code)
        {
            switch (code)
            {
                case PlacementCheck.DoorAccess: return "Leave a clear way through both sides of the door.";
                case BedBusy: return "That bedroll is in use or reserved for someone else.";
                case DoorBusy: return "Clear the doorway and remove any brace first.";
                case PlacementCheck.PoiZone: return "Nothing can be set down in a place like this.";
                case PlacementCheck.ProtectedGround: return "Nothing can be set down on this ground.";
                case PlacementCheck.Biome: return "Nothing can be set down in this country.";
                case PlacementCheck.FamilyOwned: return "Nothing can be set down in this place yet.";
                case PlacementCheck.ColumnPending: return "Nothing can be set down underground yet.";
                case PlacementCheck.UnsupportedZone: return "Nothing can be set down here.";
                case NoTraySite: return "No open spot near a visible source. Move closer to a vent or use Set down to place a tray by hand.";
                case PlacementCheck.Foundation: return "A support fills this spot. Choose open ground nearby.";
                case PlacementCheck.Ground: return "The ground here will not hold it.";
                case PlacementCheck.CellOccupied: return "That spot is occupied. Choose clear ground nearby.";
                case PlacementCheck.Passage: return "Leave a visible way around the wall and space to use nearby equipment.";
                case PlacementCheck.PanelLimit: return "Take up another wall panel before placing more here.";
                case PlacementCheck.OutOfSight: return "Choose a visible square beside you.";
                case PlacementCheck.OpenNeighbours: return "It needs open ground on every side.";
                case PlacementCheck.EdgeMargin: return "It is too near the edge of this ground.";
                case PlacementCheck.StairsDoors: return "It is too near a door, a stair or a well.";
                case PlacementCheck.CapZone: return "You already keep as many things standing here as you can.";
                case PlacementCheck.CapWorld: return "You already keep as many things standing as you can.";
                case PlacementCheck.State: return "That cannot be set down as it is.";
                case PlacementCheck.ClassSpecific: return "That cannot be set on this kind of ground.";
                case PlacementCheck.IntakeOutOfSight: return "You need a clear view of the bank and the ground on each side.";
                case "overweight-load": return "You cannot carry that load.";
                case PickupReserved: return "The camp box holds a reserved pickup. Cancel the pickup first.";
                case "out-of-reach": return "That is too far from you to move it there.";
                case "same-cell": return "It is already there.";
                case "unknown-kind": return "You cannot tell how this was meant to be moved.";
                case "stale-selection": return "That is no longer how things stand.";
                case "vetoed": return "Something prevents that.";
                default: return "That cannot be done right now.";
            }
        }

        // ── rows ──

        /// <summary>Called from the fixture's own Part. A carried kit offers "set down" in the pack menu; a standing, player-held fixture offers "take up" and "hand over" to an adjacent actor.</summary>
        public static void AddActions(Entity actor, Entity fixture, InventoryActionList actions, Cell worldToolCell = null)
        {
            if (actions == null || actor == null || fixture == null) return;
            var zone = actor.SpatialZone; var part = fixture.GetPart<PackableFixturePart>();
            if (zone == null || part == null || !WorldResourceActions.ActorCurrent(actor, zone)) return;
            var installable = fixture.GetPart<InstallablePart>();
            bool standing = fixture.SpatialZone == zone && zone.GetEntityCell(fixture) != null;
            if (!standing)
            {
                if (installable != null && !installable.IsLoose) return;
                AddSetDownRows(actor, fixture, zone, part, actions, worldToolCell);
                return;
            }
            if (!IsPlayerHeld(fixture)) return;
            var cell = zone.GetEntityCell(fixture); var origin = zone.GetEntityCell(actor);
            if (origin == null || Math.Abs(cell.X - origin.X) > 1 || Math.Abs(cell.Y - origin.Y) > 1) return;
            string tail = Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + fixture.ID;
            string busy = BedInUse(actor, fixture, zone) ? BedBusy : ObstructedDoor(fixture, zone, cell) ? DoorBusy : null;
            if (busy != null)
            {
                actions.AddDisabled("TakeUpFixture", "take up", busy, Reason(busy), '\0', 22);
                actions.AddDisabled("MoveFixture", "move", busy, Reason(busy), 'm', 2);
                return;
            }
            bool reserved = IsReservedCampBox(fixture);
            if (reserved)
                actions.AddDisabled("TakeUpFixture", "take up", PickupReserved, Reason(PickupReserved), '\0', 22);
            else if (!CanLift(actor, fixture))
                actions.AddDisabled("TakeUpFixture", "take up", "overweight-load",
                    CarriedStorage.UsesCarriedContents(fixture)
                        ? "The storage and its contents would put you over your carry limit."
                        : "This fitting would put you over your carry limit.", '\0', 22);
            else
                actions.AddAction("TakeUpFixture", "take up", TakeUpPrefix + tail, '\0', 22, false, ActionTime.OneAction);
            if (PackableFixturePart.IsStructure(fixture))
            {
                AddMoveRows(actor, fixture, zone, part, cell, actions);
                return;
            }
            if (part.Kind != CampKinds.Bedroll)
            {
                // The label states the consequence plainly, since there is no confirmation step: the hold ends, the object stays, and it can no longer be taken up.
                if (reserved)
                    actions.AddDisabled("HandOverFixture", "hand over", PickupReserved, Reason(PickupReserved), '\0', 3);
                else
                    actions.AddAction("HandOverFixture", "hand over (you can no longer take it up)", HandOverPrefix + tail, '\0', 3, false, ActionTime.OneAction);
            }
            var camp = HeldWithin(zone, origin, PackUpReach);
            if (camp.Count >= 2)
            {
                string label = "pack up camp (" + camp.Count + " things)";
                if (camp.Any(IsReservedCampBox))
                    actions.AddDisabled("PackUpCamp", label, PickupReserved, Reason(PickupReserved), '\0', 21);
                else if (camp.Any(piece => BedInUse(actor, piece, zone)))
                    actions.AddDisabled("PackUpCamp", label, BedBusy, Reason(BedBusy), '\0', 21);
                else if (!CanLiftCamp(actor.GetPart<InventoryPart>(), camp))
                    actions.AddDisabled("PackUpCamp", label, "overweight-load",
                        "The fittings and their contents would put you over your carry limit. Take up what you can separately.", '\0', 21);
                else
                {
                    string hint = $"Takes up every kit of yours within {PackUpReach} cells. Walls and doors stay up. One action. All or none.";
                    if (camp.Any(kit => kit.GetPart<HearthGlowPart>()?.Burning() == true)) hint += " Puts out fires.";
                    if (camp.Any(FieldSiteAssignments.HasAssignmentToDetach)) hint += " Clears guard assignments.";
                    actions.AddActionWithHint("PackUpCamp", label, PackUpPrefix + tail, hint, '\0', 21, false, ActionTime.OneAction);
                }
            }
            AddMoveRows(actor, fixture, zone, part, cell, actions);
            var linked = HeldFixtureReader.ClusterOf(zone, fixture);
            string current = HeldFixtureReader.CampNameOf(linked);
            string next = HeldFixtureReader.NextCampName(current);
            string labelName = next == "" ? "clear camp name " + current
                : current == "" ? "name camp " + next : $"rename {current} to {next}";
            string nameHelp = $"Names the whole camp in your notes. Pieces up to {HeldFixtureReader.ClusterRadius} tiles apart link together, even across walls. Choose again to cycle names.";
            actions.AddActionWithHint("NameCamp", $"{labelName} ({Pieces(linked.Count)})",
                NameCampPrefix + tail + "|" + N(linked.Count) + "|" + Uri.EscapeDataString(current),
                nameHelp, '\0', 1, false, ActionTime.Free);
        }

        /// <summary>Every fixture the player holds in the zone within <paramref name="reach"/> of the actor's cell, in a stable order.</summary>
        static List<Entity> HeldWithin(Zone zone, Cell origin, int reach)
        {
            var found = new List<Entity>(); if (zone == null || origin == null) return found;
            var owners = zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>();
            for (int i = 0; i < owners.Count; i++)
            {
                var e = owners[i]; var at = zone.GetEntityCell(e);
                if (at == null || !IsPlayerHeld(e) || Math.Max(Math.Abs(at.X - origin.X), Math.Abs(at.Y - origin.Y)) > reach) continue;
                var def = PackableFixtureRegistry.Get(e.GetPart<PackableFixturePart>().Kind); if (def == null || def.Structure || def.Class != PackableFixtureDefinition.Carried) continue;
                found.Add(e);
            }
            found.Sort((a, b) => string.CompareOrdinal(a.ID, b.ID)); return found;
        }

        static bool IsCampBox(Entity fixture) => fixture?.BlueprintName == "CampBox"
            && fixture.GetPart<PackableFixturePart>()?.Kind == CampKinds.Box;

        static bool IsReservedCampBox(Entity fixture) => IsCampBox(fixture) && LocalPorterReservationPart.Blocks(fixture);

        static void WatchCampBoxReservation(Entity fixture, InventoryTransaction tx)
        {
            if (IsCampBox(fixture)) tx.BeforeCommit(() => !LocalPorterReservationPart.Blocks(fixture));
        }

        /// <summary>A placement that fails only on the world and zone caps is fine for a move: taking the kit up frees the slot it is about to take again.</summary>
        static bool OkForMove(PlacementResult r) => r.Ok || r.Reasons.All(reason => reason == PlacementCheck.CapZone || reason == PlacementCheck.CapWorld);

        /// <summary>The command a chosen cell turns into: take the kit up and set it down at (x, y), as one action.</summary>
        public static string MoveCommand(Zone zone, Entity fixture, int x, int y)
            => MovePrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + fixture.ID + "|" + N(x) + "|" + N(y);

        /// <summary>
        /// Whether the standing kit could be moved to (x, y) right now, and if not the refusal code (see <see cref="Reason"/>). It asks the same questions the move itself asks, so the
        /// green and red borders of the cell picker always agree with what confirming would do: the actor beside the kit, the cell within <see cref="MoveReach"/> of the actor and not
        /// the kit's own, the load liftable, and the placement rules for open ground, hazards, stairs and doors, other kits and the zone caps (a move frees the slot it takes).
        /// </summary>
        public static bool CanMoveTo(Entity actor, Entity fixture, Zone zone, int x, int y, out string code)
        {
            code = null;
            var part = fixture?.GetPart<PackableFixturePart>(); var def = part == null ? null : PackableFixtureRegistry.Get(part.Kind);
            var origin = actor == null || zone == null ? null : zone.GetEntityCell(actor); var cell = fixture == null || zone == null ? null : zone.GetEntityCell(fixture);
            if (def == null || def.Class != PackableFixtureDefinition.Carried || zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || origin == null || cell == null
                || fixture.SpatialZone != zone || !IsPlayerHeld(fixture) || Math.Abs((long)cell.X - origin.X) > 1 || Math.Abs((long)cell.Y - origin.Y) > 1) { code = "stale-selection"; return false; }
            if (BedInUse(actor, fixture, zone)) { code = BedBusy; return false; }
            if (ObstructedDoor(fixture, zone, cell)) { code = DoorBusy; return false; }
            if (IsReservedCampBox(fixture)) { code = PickupReserved; return false; }
            if (!zone.InBounds(x, y) || Math.Abs((long)x - origin.X) > MoveReach || Math.Abs((long)y - origin.Y) > MoveReach) { code = "out-of-reach"; return false; }
            if (x == cell.X && y == cell.Y) { code = "same-cell"; return false; }
            if (!CanLift(actor, fixture)) { code = "overweight-load"; return false; }
            var result = new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone).Evaluate(x, y, def.Spec, fixture, requireVisibleIntake: true);
            if (!OkForMove(result)) { code = result.Reasons.FirstOrDefault(r => r != PlacementCheck.CapZone && r != PlacementCheck.CapWorld) ?? PlacementCheck.CellOccupied; return false; }
            return true;
        }

        /// <summary>Whether taking the standing fixture up would fit in the actor's pack (what the take-up half of a move needs): a dry run of the pack's own capacity rule.</summary>
        static bool CanLift(Entity actor, Entity fixture)
        {
            var pack = actor?.GetPart<InventoryPart>(); if (pack == null || fixture == null) return false;
            if (CarriedStorage.UsesCarriedContents(fixture)) return CarriedStorage.CanAcceptNewLoad(pack, fixture);
            return pack.MaxWeight < 0 || (long)pack.GetCarriedWeight() + InventoryPart.GetItemWeight(fixture) <= pack.MaxWeight;
        }

        static bool CanLiftCamp(InventoryPart pack, List<Entity> camp)
        {
            if (pack == null) return false;
            long weight = camp.Sum(fixture => (long)InventoryPart.GetItemWeight(fixture));
            if (camp.Any(CarriedStorage.UsesCarriedContents)) return CarriedStorage.FitsCombinedLoad(pack, weight);
            return pack.MaxWeight < 0 || pack.GetCarriedWeight() + weight <= pack.MaxWeight;
        }

        /// <summary>The single "move" row: opens the cell picker (green where it fits, red where it does not). A kit too heavy to lift says so instead.</summary>
        static void AddMoveRows(Entity actor, Entity fixture, Zone zone, PackableFixturePart part, Cell cell, InventoryActionList actions)
        {
            var def = PackableFixtureRegistry.Get(part.Kind); if (def == null || def.Class != PackableFixtureDefinition.Carried) return;
            if (IsReservedCampBox(fixture)) { actions.AddDisabled("MoveFixture", "move", PickupReserved, Reason(PickupReserved), 'm', 2); return; }
            if (!CanLift(actor, fixture)) { actions.AddDisabled("MoveFixture", "move", "overweight-load", "You cannot carry that load, so you cannot lift it to move it.", 'm', 2); return; }
            string hint = "Choose a new spot. Green squares fit. Red squares are blocked.";
            if (fixture.HasPart<HearthGlowPart>()) hint += " A burning fire goes out. The hearth keeps its fuel.";
            if (fixture.HasPart<FishTrapPart>()) hint += " The trap keeps its catch.";
            if (FieldSiteAssignments.HasAssignmentToDetach(fixture)) hint += " Moving it clears its guard assignment.";
            actions.AddActionWithHint("MoveFixture", "move", PickMovePrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + fixture.ID, hint, 'm', 2);
        }

        public const string AimPanels = "AimPanels";

        // A short-lived list of physical pieces, beginning with the one chosen
        // in the pack. A new arrival never joins a running placement.
        public sealed class PanelRun
        {
            readonly List<(Entity piece, string id, int serial)> pieces = new();
            readonly Entity actor;
            readonly Zone zone;
            readonly Cell origin;
            readonly string key;
            int hp;
            public string Name => StorageLabels.ChoiceName(Piece);
            int next;
            public int Left => pieces.Count - next;
            public Entity Piece => Left > 0 ? pieces[next].piece : null;
            public PanelRun(Entity actor, Entity selected)
            {
                this.actor = actor;
                zone = actor?.SpatialZone;
                origin = zone?.GetEntityCell(actor);
                hp = actor?.GetStatValue("Hitpoints", 0) ?? 0;
                if (origin == null || (key = InventoryItemGroups.PackedPanelKey(actor, selected)) == null) return;
                void Pin(Entity e) => pieces.Add((e, e.ID, e.GetPart<PackableFixturePart>().PlacementSerial));
                Pin(selected);
                foreach (var e in actor.GetPart<InventoryPart>().Objects)
                    if (e != selected && e?.BlueprintName == selected.BlueprintName
                        && InventoryItemGroups.PackedPanelKey(actor, e) == key) Pin(e);
            }

            public bool AtOrigin(Entity player, Zone area) => Left > 0 && actor == player && zone == area
                && zone.GetEntityCell(actor) == origin && actor.GetStatValue("Hitpoints", 0) >= hp;

            public bool Current(Entity player, Zone area)
            {
                if (!AtOrigin(player, area)
                    || !WorldResourceActions.ActorCurrent(actor, zone)
                    || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return false;
                for (int i = next; i < pieces.Count; ++i)
                {
                    var (piece, id, serial) = pieces[i];
                    if (piece.ID != id || piece.GetPart<PackableFixturePart>()?.PlacementSerial != serial
                        || InventoryItemGroups.PackedPanelKey(actor, piece) != key) return false;
                }
                return true;
            }

            // Only suggest a next attempt. Neither a lift nor an open door proves a detour.
            internal static string RefitHint(Entity actor, Zone zone, Cell origin, Cell target)
            {
                Entity At(int x, int y)
                {
                    var cell = zone.GetCell(origin.X + x, origin.Y + y);
                    if (!RouteWorkMenu.Visible(cell)) return null;
                    foreach (var e in cell.Occupants)
                        if (PackableFixturePart.IsStructure(e) && e.GetPart<InstallablePart>()?.State == InstallablePart.Installed
                            && WorldResourceActions.DisclosedGroundOccupant(e, zone, cell))
                            return e;
                    return null;
                }
                bool Panel(Entity e) => e != null && !PackableFixturePart.IsDoorway(e);
                bool Removable(Entity e) => IsPlayerHeld(e) && CanLift(actor, e);
                int dx = target.X - origin.X, dy = target.Y - origin.Y;
                if (dx != 0 && dy != 0)
                {
                    var vertical = At(0, dy);
                    var horizontal = At(dx, 0);
                    if (!Panel(vertical) || !Panel(horizontal)) return null;
                    string side = Removable(vertical) ? SoundingRodPart.Bearing(0, dy)
                        : Removable(horizontal) ? SoundingRodPart.Bearing(dx, 0) : null;
                    return side == null ? null : $"Try taking up the {side} panel. Fit the corner first.";
                }

                // A straight gap flanked by a panel and a closed door within reach.
                var a = At(dx - dy, dy + dx);
                var b = At(dx + dy, dy - dx);
                var door = Panel(a) ? b : Panel(b) ? a : null;
                if (!PackableFixturePart.IsDoorway(door) || !IsPlayerHeld(door)
                    || door.GetPart<DoorPart>() is not { IsClosed: true } hinge || !hinge.CanOperate(actor, zone)) return null;
                var at = zone.GetEntityCell(door);
                // A visible obstruction is a poor suggestion. Hidden cargo must not change a preview.
                if (at.Occupants.Any(e => e != door && !DoorPart.IsBareGround(e)
                    && WorldResourceActions.DisclosedGroundOccupant(e, zone, at))) return null;
                string bearing = SoundingRodPart.Bearing(at.X - origin.X, at.Y - origin.Y);
                return $"Try opening the {bearing} door to see a way around.";
            }

            public string Quote(Cell cell, out string reason)
            {
                reason = "Choose a visible square beside you.";
                if (cell == null || cell.ParentZone != zone || !RouteWorkMenu.Visible(cell) || cell == origin
                    || Math.Abs(cell.X - origin.X) > 1 || Math.Abs(cell.Y - origin.Y) > 1 || !Current(actor, zone)) return null;
                var def = PackableFixtureRegistry.Get(Piece.GetPart<PackableFixturePart>().Kind);
                var result = PlacementCheck.Evaluate(WorldLocationContext.For(zone), zone, cell.X, cell.Y, def.Spec, Piece, requireVisibleIntake: true);
                if (!result.Ok)
                {
                    reason = result.First == PlacementCheck.Passage ? RefitHint(actor, zone, origin, cell) : null;
                    reason ??= Reason(result.First, def);
                    return null;
                }
                reason = null;
                return SetDownCommand(zone, origin, cell.X, cell.Y, Piece);
            }

            public bool Advance(Cell target)
            {
                if (Piece == null || zone.GetEntityCell(Piece) != target || !IsPlayerHeld(Piece)
                    || Piece.GetPart<PackableFixturePart>().PlacementSerial != unchecked(pieces[next].serial + 1)) return false;
                next++;
                if (!Current(actor, zone)) return false;
                hp = actor.GetStatValue("Hitpoints", 0);
                // A warning should never disclose a creature behind the wall.
                foreach (var d in Directions)
                {
                    var cell = zone.GetCell(origin.X + d.x, origin.Y + d.y);
                    if (!RouteWorkMenu.Visible(cell)) continue;
                    foreach (var e in cell.Occupants)
                        if (e != actor && e.HasTag("Creature") && e.GetStatValue("Hitpoints", 0) > 0
                            && WorldResourceActions.DisclosedGroundOccupant(e, zone, cell)
                            && FactionManager.IsHostile(e, actor)) return false;
                }
                return true;
            }
        }

        static void AddSetDownRows(Entity actor, Entity kit, Zone zone, PackableFixturePart part, InventoryActionList actions, Cell worldToolCell)
        {
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null || !pack.Objects.Contains(kit)) return;
            var def = PackableFixtureRegistry.Get(part.Kind);
            if (def == null || def.Class != PackableFixtureDefinition.Carried) return;
            var origin = zone.GetEntityCell(actor); var batch = new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone);
            int legal = 0, campSpots = 0; string firstReason = null;
            bool tray = part.Kind == CampKinds.Tray;
            bool fullView = true;
            foreach (var d in Directions)
            {
                int x = origin.X + d.x, y = origin.Y + d.y;
                if (!RouteWorkMenu.Visible(zone.GetCell(x, y))) fullView = false;
                var result = batch.Evaluate(x, y, def.Spec, kit, requireVisibleIntake: true);
                if (!result.Ok)
                {
                    firstReason ??= result.First;
                    // Explain an otherwise usable spot only when the player points at it.
                    if (result.Others == 0 && worldToolCell == zone.GetCell(x, y) && RouteWorkMenu.Visible(worldToolCell))
                    {
                        if (result.First == PlacementCheck.Foundation)
                            actions.AddDisabled("SetDownFixture", "set down " + d.label, result.First, Reason(result.First, def), '\0', 17).AtCell(x, y);
                        else if (part.Kind == CampKinds.Wall && result.First == PlacementCheck.Passage)
                        {
                            // Give the same visible refit advice as the pack's panel mode.
                            string why = PanelRun.RefitHint(actor, zone, origin, worldToolCell) ?? Reason(result.First, def);
                            actions.AddDisabled("SetDownFixture", "set down " + d.label, result.First, why, '\0', 17)
                                .AtCell(x, y).InGroup(ToolGroups.SetDown);
                        }
                    }
                    continue;
                }
                legal++;
                string hint;
                if (tray)
                {
                    // A hidden source must not change the label, count or availability.
                    if (VisibleTraySource(zone, x, y, out var element))
                    { campSpots++; hint = " (near a source of " + element.Label + ")"; }
                    else hint = " (no visible source)";
                }
                else { campSpots++; hint = Hint(part.Kind, zone, x, y); }
                actions.AddAction("SetDownFixture", "set down " + d.label + hint, SetDownCommand(zone, origin, x, y, kit), '\0', 17, false, ActionTime.OneAction).AtCell(x, y).InGroup(ToolGroups.SetDown);
            }
            // Nothing legal here: say why in one disabled row instead of eight, or none.
            if (legal == 0) { actions.AddDisabled("SetDownFixture", "set down", firstReason ?? "unavailable", Reason(firstReason, def), '\0', 17); return; }
            if (def.Structure)
            {
                if (!def.Doorway && !actions.CompactWorldChoices)
                {
                    var run = new PanelRun(actor, kit);
                    if (run.Left > 0)
                        actions.AddActionWithHint("BuildPanels", "build with panels (" + run.Left + ")", AimPanels,
                            "Choose a square for each matching panel. One turn each. Stop at any time.", '\0', 18);
                }
                return;
            }
            var kits = CarriedKits(actor);
            if (kits.Count < 2) return;

            // These are possible sites now, not a guarantee about later kits once the first is down.
            bool sameKind = kits.All(k => k.GetPart<PackableFixturePart>().Kind == part.Kind);
            string label = "make camp here (" + kits.Count + " kits)";
            InventoryAction camp;
            if (sameKind && tray && campSpots == 0)
                camp = actions.AddDisabled("MakeCamp", label, NoTraySite, Reason(NoTraySite), '\0', 18);
            else
            {
                string guide = sameKind && fullView
                    ? N(campSpots) + (campSpots == 1 ? " spot" : " spots") + (tray ? " near a source." : " nearby.")
                    : "Set up the kits that fit." + (kits.Any(k => k.GetPart<PackableFixturePart>().Kind == CampKinds.Tray) ? " Trays need a visible source." : "");
                camp = actions.AddActionWithHint("MakeCamp", label, MakeCampPrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + N(origin.X) + "|" + N(origin.Y) + "|" + kit.ID,
                    guide + " Spare kits stay packed. One turn.", '\0', 18, false, ActionTime.OneAction);
            }
            camp.AtCell(origin.X, origin.Y).Shared = true;
        }

        // Manual placement is still allowed without a source. Automatic placement uses only
        // sources the traveler could choose on sight, including when the menu has gone stale.
        static bool VisibleTraySource(Zone zone, int x, int y, out ProofingElement element)
        {
            element = null;
            var site = zone.GetCell(x, y);
            return RouteWorkMenu.Visible(site) && ProofingSources.Find(zone, site, out element,
                source => WorldResourceActions.DisclosedGroundOccupant(source, zone, zone.GetEntityCell(source))) != null;
        }

        /// <summary>Where the kit would stand relative to what you already keep: a still wants a fire within reach (its settling is coupled to one), a hearth is by a still, so a cell says so.</summary>
        static string Hint(string kind, Zone zone, int x, int y)
        {
            if (kind != CampKinds.Still && kind != CampKinds.Hearth) return "";
            bool hearth = false, fire = false, still = false;
            var owners = zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>();
            for (int i = 0; i < owners.Count; i++)
            {
                var e = owners[i]; var at = zone.GetEntityCell(e);
                if (at == null || !IsPlayerHeld(e) || Math.Max(Math.Abs(at.X - x), Math.Abs(at.Y - y)) > LiquidSettlingPart.FireReach) continue;
                string other = e.GetPart<PackableFixturePart>().Kind;
                if (other == CampKinds.Hearth) { hearth = true; if (e.GetPart<HearthGlowPart>()?.Burning() == true) fire = true; }
                else if (other == CampKinds.Still) still = true;
            }
            if (kind == CampKinds.Still) return fire ? " (by your fire)" : hearth ? " (by your hearth)" : "";
            return still ? " (by your still)" : "";
        }

        /// <summary>The loose, set-down-able kits the actor carries, in the order "make camp" places them.</summary>
        static List<Entity> CarriedKits(Entity actor)
        {
            var kits = new List<Entity>(); var pack = actor?.GetPart<InventoryPart>(); if (pack == null) return kits;
            foreach (var e in pack.Objects)
            {
                var p = e?.GetPart<PackableFixturePart>(); if (p == null) continue;
                var def = PackableFixtureRegistry.Get(p.Kind); if (def == null || def.Structure || def.Class != PackableFixtureDefinition.Carried) continue;
                var installable = e.GetPart<InstallablePart>(); if (installable != null && !installable.IsLoose) continue;
                if ((e.GetPart<StackerPart>()?.StackCount ?? 1) != 1) continue;
                kits.Add(e);
            }
            int Rank(Entity e) { int i = Array.IndexOf(CampOrder, e.GetPart<PackableFixturePart>().Kind); return i < 0 ? CampOrder.Length : i; }
            kits.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b)) : string.CompareOrdinal(a.ID, b.ID));
            return kits;
        }

        static string SetDownCommand(Zone zone, Cell origin, int x, int y, Entity kit)
            => SetDownPrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + N(origin.X) + "|" + N(origin.Y) + "|" + N(x) + "|" + N(y) + "|" + kit.ID;

        /// <summary>True for a camp kit the player set down and still holds (installed, origin Player), as opposed to a fixture in the world.</summary>
        public static bool IsPlayerHeld(Entity e)
        {
            var marker = e.GetPart<InstallationMarkerPart>();
            return marker != null && marker.Origin == PlayerOrigin && e.GetPart<InstallablePart>()?.State == InstallablePart.Installed;
        }

        // ── execution ──

        internal static bool TryAct(Entity actor, Entity fixture, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null) return Reject(actor, fixture, command, "missing-transaction");
            if (command.StartsWith(SetDownPrefix, StringComparison.Ordinal)) return SetDown(actor, fixture, part, zone, command, tx);
            if (command.StartsWith(TakeUpPrefix, StringComparison.Ordinal)) return TakeUp(actor, fixture, part, zone, command, tx);
            if (command.StartsWith(MakeCampPrefix, StringComparison.Ordinal)) return MakeCamp(actor, fixture, zone, command, tx);
            if (command.StartsWith(PackUpPrefix, StringComparison.Ordinal)) return PackUp(actor, fixture, zone, command, tx);
            if (command.StartsWith(MovePrefix, StringComparison.Ordinal)) return Move(actor, fixture, part, zone, command, tx);
            if (command.StartsWith(NameCampPrefix, StringComparison.Ordinal)) return NameCamp(actor, fixture, zone, command, tx);
            return HandOver(actor, fixture, part, zone, command, tx);
        }

        static bool SetDown(Entity actor, Entity kit, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx, int reach = 1, bool closed = false)
        {
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, kit, command, "actor-unavailable");
            if (f.Length != 7 || !Int(f[2], out int ox) || !Int(f[3], out int oy) || !Int(f[4], out int x) || !Int(f[5], out int y)) return Reject(actor, kit, command, "malformed-selection");
            var origin = zone.GetEntityCell(actor); var pack = actor.GetPart<InventoryPart>();
            if (Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[6] != kit.ID || origin == null || origin.X != ox || origin.Y != oy
                || pack == null || !pack.Objects.Contains(kit)) return Reject(actor, kit, command, "stale-selection");
            if (Math.Abs((long)x - origin.X) > reach || Math.Abs((long)y - origin.Y) > reach || (x == origin.X && y == origin.Y)) return Reject(actor, kit, command, PlacementCheck.CellOccupied);
            var def = PackableFixtureRegistry.Get(part.Kind);
            if (def == null || def.Class != PackableFixtureDefinition.Carried) return Reject(actor, kit, command, "unknown-kind");
            var installable = kit.GetPart<InstallablePart>();
            if (installable != null && !installable.IsLoose) return Reject(actor, kit, command, PlacementCheck.State);
            var check = PlacementCheck.Evaluate(WorldLocationContext.For(zone), zone, x, y, def.Spec, kit, requireVisibleIntake: true);
            if (!check.Ok) return Reject(actor, kit, command, check.First);
            var intakeSource = check.PumpIntakeSource;
            var intakeCell = intakeSource == null ? null : zone.GetEntityCell(intakeSource);
            var target = zone.GetCell(x, y);
            bool PermittedLoadingVerge() => CinderholdLoadingVerge.PermitsBox(target, kit)
                || MorrowfastContent.PermitsWestBridgeBox(target, kit);
            bool loadingVerge = PermittedLoadingVerge();
            var loadingBox = loadingVerge ? kit.GetPart<ContainerPart>() : null;
            if (!InstallEvents.Allow(InstallEvents.BeforeInstall, actor, kit, zone, x, y, PlayerOrigin)) return Reject(actor, kit, command, "vetoed");
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(kit, actor, command)
                || intakeSource != null && !tx.TryClaim(intakeSource, actor, command)) return Reject(actor, kit, command, "in-progress");

            var physics = kit.GetPart<PhysicsPart>(); if (physics == null) return Reject(actor, kit, command, PlacementCheck.State);
            var receipt = InventoryTransferSnapshot.Capture(pack);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.RemoveObject(kit)) || !receipt.ClaimChanges(tx, actor, command)) return Reject(actor, kit, command, "changed-during-payment");
            if (!WorldResourceActions.ActorCurrent(actor, zone) || zone.GetEntityCell(actor) != origin
                || actor.GetPart<InventoryPart>() != pack || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || kit.GetPart<PackableFixturePart>() != part || kit.GetPart<InstallablePart>() != installable || installable?.IsLoose == false
                || kit.GetPart<PhysicsPart>() != physics || kit.SpatialZone != null || physics.InInventory != null || physics.Equipped != null
                || loadingVerge && (kit.GetPart<ContainerPart>() != loadingBox || !PermittedLoadingVerge()))
                return Reject(actor, kit, command, "stale-selection");
            var currentPlacement = PlacementCheck.Evaluate(WorldLocationContext.For(zone), zone, x, y, def.Spec, kit, requireVisibleIntake: true);
            if (!currentPlacement.Ok) return Reject(actor, kit, command, currentPlacement.First);
            if (currentPlacement.PumpIntakeSource != intakeSource) return Reject(actor, kit, command, "stale-selection");

            bool wasTakeable = physics.Takeable, wasSolid = physics.Solid, hadOwned = kit.HasTag(OwnedTag); string ownedValue = kit.GetTag(OwnedTag);
            tx.Do(null, () =>
            {
                physics.Takeable = wasTakeable; physics.Solid = wasSolid;
                if (hadOwned) kit.SetTag(OwnedTag, ownedValue); else kit.Tags.Remove(OwnedTag);
            });
            physics.Takeable = false; physics.Solid = def.Solid; kit.SetTag(OwnedTag, "true");
            // A loose roll must never advertise a bed to an idle resident.
            if (def.Kind == CampKinds.Bedroll)
            {
                if (!actor.HasTag("Player") || string.IsNullOrEmpty(actor.ID) || kit.HasPart<BedPart>()
                    || kit.BlueprintName != def.Blueprint || def.Solid)
                    return Reject(actor, kit, command, PlacementCheck.State);
                var bed = new BedPart { Owner = actor.ID };
                tx.Do(() => kit.AddPart(bed), () => kit.RemovePart(bed));
                tx.BeforeCommit(() => zone.GetEntityCell(kit) == target && IsPlayerHeld(kit)
                    && kit.GetPart<BedPart>() == bed && !BedInUse(actor, kit, zone)
                    && kit.GetPart<PhysicsPart>() == physics && !physics.Takeable && !physics.Solid);
            }
            DoorPart fitted = null;
            if (def.Structure)
            {
                if (kit.HasTag("Solid") || kit.HasTag("Wall")) return Reject(actor, kit, command, PlacementCheck.State);
                if (def.Doorway)
                {
                    if (def.Solid || kit.HasPart<DoorPart>() || kit.HasPart<LockPart>() || kit.GetPart<RenderPart>() is not RenderPart render)
                        return Reject(actor, kit, command, PlacementCheck.State);
                    string looseGlyph = render.RenderString;
                    fitted = new DoorPart { IsOpen = !closed, QuarterTurns = PlacementCheck.DoorAxis(zone, target, kit, origin) };
                    tx.Do(() => kit.AddPart(fitted), () => { kit.RemovePart(fitted); render.RenderString = looseGlyph; });
                }
                else
                    tx.Do(() => { kit.SetTag("Solid"); kit.SetTag("Wall"); },
                        () => { kit.Tags.Remove("Wall"); kit.Tags.Remove("Solid"); });
                tx.AfterCommit(() => RefreshBoundary(zone));
            }

            if (!zone.AddEntity(kit, x, y)) return Reject(actor, kit, command, "placement-refused");
            tx.Do(null, () => { if (kit.SpatialZone == zone) zone.RemoveEntity(kit); });

            int priorTick = part.SetTick, priorSerial = part.PlacementSerial;
            bool hadInstallable = installable != null; string priorState = installable?.State, priorMode = installable?.Mode;
            var marker = kit.GetPart<InstallationMarkerPart>(); bool hadMarker = marker != null;
            string priorMarkerId = marker?.InstallationId, priorOrigin = marker?.Origin; bool priorRetain = marker?.RetainZone ?? false; int priorRevision = marker?.Revision ?? 0;
            tx.Do(null, () =>
            {
                part.SetTick = priorTick;
                part.PlacementSerial = priorSerial;
                var current = kit.GetPart<InstallablePart>();
                if (!hadInstallable) { if (current != null) kit.RemovePart(current); }
                else if (current != null) { current.State = priorState; current.Mode = priorMode; }
                var m = kit.GetPart<InstallationMarkerPart>();
                if (!hadMarker) { if (m != null) kit.RemovePart(m); }
                else if (m != null) { m.InstallationId = priorMarkerId; m.Origin = priorOrigin; m.RetainZone = priorRetain; m.Revision = priorRevision; }
            });
            if (installable == null) { installable = new InstallablePart(); kit.AddPart(installable); }
            installable.Mode = InstallablePart.Portable; installable.State = InstallablePart.Installed;
            if (marker == null) { marker = new InstallationMarkerPart(); kit.AddPart(marker); }
            marker.InstallationId = "player:" + kit.ID; marker.Origin = PlayerOrigin; marker.RetainZone = true;
            part.SetTick = TurnManager.Active?.TickCount ?? 0;
            part.PlacementSerial = unchecked(priorSerial + 1);

            // Set Down and Make Camp share this final check. A later relocation
            // owns its new destination, just as it does for Move below.
            tx.BeforeCommit(() => zone.GetEntityCell(kit) != target || !PlacementCheck.GroundReserved(target, kit));
            if (check.RequiresApproach || currentPlacement.RequiresApproach)
                tx.BeforeCommit(() => zone.GetEntityCell(kit) == target && zone.GetEntityCell(actor) == origin
                    && IsPlayerHeld(kit) && new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone, kit)
                        .Evaluate(x, y, def.Spec, kit).Ok);
            if (def.Structure)
                tx.BeforeCommit(() => zone.GetEntityCell(kit) == target
                    && (def.Doorway ? kit.GetPart<DoorPart>() == fitted && fitted.IsClosed == closed && !physics.Solid
                            && !kit.HasTag("Wall") && !kit.HasTag("Solid") && !ObstructedDoor(kit, zone, target)
                        : kit.HasTag("Solid") && kit.HasTag("Wall"))
                    && IsPlayerHeld(kit) && zone.GetEntityCell(actor) == origin
                    && new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone, kit)
                        .Evaluate(x, y, def.Spec, kit).Ok);
            if (loadingVerge)
                tx.BeforeCommit(() => WorldResourceActions.ActorCurrent(actor, zone) && zone.GetEntityCell(actor) == origin
                    && actor.GetPart<InventoryPart>() == pack && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                    && WorldResourceActions.Ground(kit, zone) && zone.GetEntityCell(kit) == target
                    && kit.GetPart<PackableFixturePart>() == part && kit.GetPart<InstallablePart>() == installable
                    && kit.GetPart<ContainerPart>() == loadingBox
                    && kit.GetPart<PhysicsPart>() == physics && !physics.Takeable && physics.Solid == def.Solid
                    && kit.GetPart<InstallationMarkerPart>() == marker && IsPlayerHeld(kit)
                    && installable.Mode == InstallablePart.Portable && marker.RetainZone && marker.InstallationId == "player:" + kit.ID
                    && part.PlacementSerial == unchecked(priorSerial + 1)
                    && PermittedLoadingVerge()
                    && new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone, kit).Evaluate(x, y, def.Spec, kit).Ok);
            if (intakeSource != null)
            {
                var bank = zone.GetCell(x, y);
                tx.BeforeCommit(() =>
                {
                    if (!WorldResourceActions.Ground(kit, zone) || zone.GetEntityCell(kit) != bank
                        || zone.GetEntityCell(intakeSource) != intakeCell) return false;
                    var current = PlacementCheck.CheckPumpIntakeBank(zone, bank, kit, requireVisible: true);
                    return current.Ok && current.PumpIntakeSource == intakeSource;
                });
            }
            tx.AfterCommit(() =>
            {
                if (kit.SpatialZone != zone || zone.GetEntityCell(kit) != target) return;
                ZoneRenderHooks.MarkCellDirty(target, "FixtureSetDown");
                if (intakeSource != null && reach == 1 && kit.HasPart<CampPumpIntakePart>())
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetIntake);
                else if (reach == 1 && kit.BlueprintName == "CampBench" && kit.HasPart<ForgePart>())
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetBench);
                else if (reach == 1 && kit.BlueprintName == "CampStill" && kit.HasPart<AlchemyStillPart>())
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetStill);
                else if (reach == 1 && kit.BlueprintName == "CampTrough" && kit.HasPart<SteepTroughPart>())
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetTrough);
                else if (kit.HasPart<SettlingTrayPart>() && reach == 1)
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetTray);
                else if (reach == 1 && kit.HasPart<FishTrapPart>() && kit.BlueprintName is ("CampFishTrap" or "WovenFishTrap"))
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetFishTrap, kit.BlueprintName);
                else if (reach == 1 && kit.BlueprintName is ("CampHearth" or "CampBedroll" or "CampAwning" or "CampBox"
                    or "BaseChest" or "CampGuard" or "TimberWallPanel" or "HingedTimberDoor"))
                    EntityVisualHooks.EmitTool(actor, zone, target, ToolGesture.SetCampFixture, kit.BlueprintName);
                Diag.Record("furniture", "SetDown", actor, kit, new { kind = part.Kind, zone = zone.ZoneID, x, y, contents = Contents(kit) });
                InstallEvents.Notify(InstallEvents.Installed, actor, kit, zone, x, y, PlayerOrigin);
                MessageLog.Add("You set " + kit.GetDisplayName() + " down.");
            });
            return true;
        }

        static void RefreshBoundary(Zone zone)
        {
            zone.MarkDoorOcclusionChanged();
            ZoneRenderHooks.MarkFullDirty("Housing.Boundary");
        }

        static bool TakeUp(Entity actor, Entity fixture, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx, int reach = 1)
        {
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, fixture, command, "actor-unavailable");
            var cell = zone.GetEntityCell(fixture); var origin = zone.GetEntityCell(actor); var pack = actor.GetPart<InventoryPart>();
            if (f.Length != 3 || Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[2] != fixture.ID || cell == null || origin == null || pack == null
                || fixture.SpatialZone != zone || !IsPlayerHeld(fixture) || Math.Abs(cell.X - origin.X) > reach || Math.Abs(cell.Y - origin.Y) > reach) return Reject(actor, fixture, command, "stale-selection");
            if (IsReservedCampBox(fixture)) return Reject(actor, fixture, command, PickupReserved);
            var def = PackableFixtureRegistry.Get(part.Kind);
            if (def == null || def.Class != PackableFixtureDefinition.Carried) return Reject(actor, fixture, command, "unknown-kind");
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(fixture, actor, command)) return Reject(actor, fixture, command, "in-progress");
            if (BedInUse(actor, fixture, zone)) return Reject(actor, fixture, command, BedBusy);
            if (!InstallEvents.Allow(InstallEvents.BeforeUninstall, actor, fixture, zone, cell.X, cell.Y, PlayerOrigin, tx)) return Reject(actor, fixture, command, "vetoed");
            if (!WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<InventoryPart>() != pack
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || zone.GetEntityCell(actor) != origin || zone.GetEntityCell(fixture) != cell
                || fixture.GetPart<PackableFixturePart>() != part || !IsPlayerHeld(fixture))
                return Reject(actor, fixture, command, "stale-selection");
            if (IsReservedCampBox(fixture)) return Reject(actor, fixture, command, PickupReserved);
            if (BedInUse(actor, fixture, zone)) return Reject(actor, fixture, command, BedBusy);
            if (ObstructedDoor(fixture, zone, cell)) return Reject(actor, fixture, command, DoorBusy);
            WatchCampBoxReservation(fixture, tx);
            if (CarriedStorage.UsesCarriedContents(fixture) && !CanLift(actor, fixture))
                return Reject(actor, fixture, command, "overweight-load");

            var physics = fixture.GetPart<PhysicsPart>(); var installable = fixture.GetPart<InstallablePart>(); var marker = fixture.GetPart<InstallationMarkerPart>();
            if (physics == null || installable == null || marker == null) return Reject(actor, fixture, command, PlacementCheck.State);
            int x = cell.X, y = cell.Y;

            if (!FieldSiteAssignments.TryDetach(fixture, actor, command, tx))
                return Reject(actor, fixture, command, "in-progress");
            if (!zone.RemoveEntity(fixture)) return Reject(actor, fixture, command, "changed-during-payment");
            tx.Do(null, () => { if (fixture.SpatialZone == null) zone.AddEntity(fixture, x, y); });

            bool wasTakeable = physics.Takeable, wasSolid = physics.Solid, hadOwned = fixture.HasTag(OwnedTag); string ownedValue = fixture.GetTag(OwnedTag);
            string priorState = installable.State; int priorTick = part.SetTick;
            string markerId = marker.InstallationId, markerOrigin = marker.Origin; bool markerRetain = marker.RetainZone; int markerRevision = marker.Revision;
            tx.Do(null, () =>
            {
                physics.Takeable = wasTakeable; physics.Solid = wasSolid;
                if (hadOwned) fixture.SetTag(OwnedTag, ownedValue); else fixture.Tags.Remove(OwnedTag);
                installable.State = priorState; part.SetTick = priorTick;
                if (fixture.GetPart<InstallationMarkerPart>() == null)
                    fixture.AddPart(new InstallationMarkerPart { InstallationId = markerId, Origin = markerOrigin, RetainZone = markerRetain, Revision = markerRevision });
            });
            physics.Takeable = true; physics.Solid = false; fixture.Tags.Remove(OwnedTag);
            if (def.Kind == CampKinds.Bedroll)
            {
                var bed = fixture.GetPart<BedPart>();
                tx.Do(() => fixture.RemovePart(bed), () => fixture.AddPart(bed));
            }
            if (def.Structure)
            {
                if (def.Doorway)
                {
                    var door = fixture.GetPart<DoorPart>();
                    var render = fixture.GetPart<RenderPart>();
                    if (door == null || render == null) return Reject(actor, fixture, command, PlacementCheck.State);
                    string oldGlyph = render.RenderString;
                    tx.Do(() => { fixture.RemovePart(door); render.RenderString = "]"; },
                        () => { fixture.AddPart(door); render.RenderString = oldGlyph; });
                }
                else
                {
                    if (!fixture.HasTag("Solid") || !fixture.HasTag("Wall")) return Reject(actor, fixture, command, PlacementCheck.State);
                    string solid = fixture.GetTag("Solid"), wall = fixture.GetTag("Wall");
                    tx.Do(() => { fixture.Tags.Remove("Solid"); fixture.Tags.Remove("Wall"); },
                        () => { fixture.SetTag("Solid", solid); fixture.SetTag("Wall", wall); });
                }
                tx.AfterCommit(() => RefreshBoundary(zone));
            }
            // Taken up, the kit leaves its camp, so it leaves the camp's name behind (a move puts it back).
            string campName = part.CampName ?? ""; tx.Do(() => part.CampName = "", () => part.CampName = campName);
            installable.State = InstallablePart.Loose; part.SetTick = -1; fixture.RemovePart(marker);

            var receipt = InventoryTransferSnapshot.Capture(pack, fixture);
            tx.Do(null, receipt.Restore);
            // AddObject refuses an over-capacity load (the container's contents weigh with it); nothing spills.
            if (!receipt.Apply(() => pack.AddObject(fixture)) || !receipt.ClaimChanges(tx, actor, command) || !pack.Objects.Contains(fixture))
                return Reject(actor, fixture, command, "overweight-load");

            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(zone.GetCell(x, y), "FixtureTakenUp");
                Diag.Record("furniture", "TakenUp", actor, fixture, new { kind = part.Kind, zone = zone.ZoneID, x, y, contents = Contents(fixture) });
                InstallEvents.Notify(InstallEvents.Uninstalled, actor, fixture, zone, x, y, PlayerOrigin);
                MessageLog.Add("You take up " + fixture.GetDisplayName() + ".");
            });
            return true;
        }

        static bool HandOver(Entity actor, Entity fixture, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx)
        {
            if (part.Kind == CampKinds.Bedroll || PackableFixturePart.IsStructure(fixture)) return Reject(actor, fixture, command, "stale-selection");
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone)) return Reject(actor, fixture, command, "actor-unavailable");
            var cell = zone.GetEntityCell(fixture); var origin = zone.GetEntityCell(actor);
            if (f.Length != 3 || Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[2] != fixture.ID || cell == null || origin == null || fixture.SpatialZone != zone
                || !IsPlayerHeld(fixture) || Math.Abs(cell.X - origin.X) > 1 || Math.Abs(cell.Y - origin.Y) > 1) return Reject(actor, fixture, command, "stale-selection");
            if (IsReservedCampBox(fixture)) return Reject(actor, fixture, command, PickupReserved);
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(fixture, actor, command)) return Reject(actor, fixture, command, "in-progress");
            WatchCampBoxReservation(fixture, tx);
            if (!FieldSiteAssignments.TryDetach(fixture, actor, command, tx))
                return Reject(actor, fixture, command, "in-progress");
            var marker = fixture.GetPart<InstallationMarkerPart>(); bool hadOwned = fixture.HasTag(OwnedTag); string ownedValue = fixture.GetTag(OwnedTag);
            string markerId = marker.InstallationId, markerOrigin = marker.Origin; bool markerRetain = marker.RetainZone; int markerRevision = marker.Revision;
            tx.Do(null, () =>
            {
                if (hadOwned) fixture.SetTag(OwnedTag, ownedValue); else fixture.Tags.Remove(OwnedTag);
                if (fixture.GetPart<InstallationMarkerPart>() == null)
                    fixture.AddPart(new InstallationMarkerPart { InstallationId = markerId, Origin = markerOrigin, RetainZone = markerRetain, Revision = markerRevision });
            });
            // The object stays exactly where it is; only the player's hold on it ends. It is an ordinary, un-held object of the zone from here on.
            fixture.RemovePart(marker); fixture.Tags.Remove(OwnedTag);
            int x = cell.X, y = cell.Y;
            tx.AfterCommit(() =>
            {
                Diag.Record("furniture", "HandedOver", actor, fixture, new { kind = part.Kind, zone = zone.ZoneID, x, y, spoken = true, contents = Contents(fixture) });
                MessageLog.Add("You let go of " + fixture.GetDisplayName() + ". It stays where it is.");
            });
            return true;
        }

        // ── composites: every one is a single transaction, so any refusal anywhere gives everything back ──

        /// <summary>
        /// Lay out every carried kit in one action: the fire first, then the still within its reach, the bench, and the box not beside the fire. Each kit takes the first legal cell of its
        /// preference order (checked against what is already standing, including the kits just set down), kits with no legal cell stay in the pack, and any set-down that is refused
        /// after being chosen fails the whole command.
        /// </summary>
        static bool MakeCamp(Entity actor, Entity trigger, Zone zone, string command, InventoryTransaction tx)
        {
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, trigger, command, "actor-unavailable");
            var origin = zone.GetEntityCell(actor);
            if (f.Length != 5 || !Int(f[2], out int ox) || !Int(f[3], out int oy) || Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[4] != trigger.ID || origin == null || origin.X != ox || origin.Y != oy)
                return Reject(actor, trigger, command, "stale-selection");
            var kits = CarriedKits(actor); if (!kits.Contains(trigger) || kits.Count < 2) return Reject(actor, trigger, command, "stale-selection");
            int hearthX = int.MinValue, hearthY = int.MinValue; int placed = 0; var packed = new List<string>(); string firstRefusal = null;
            foreach (var near in HeldWithin(zone, origin, PackUpReach))
                if (near.GetPart<PackableFixturePart>().Kind == CampKinds.Hearth) { var at = zone.GetEntityCell(near); hearthX = at.X; hearthY = at.Y; break; }
            foreach (var kit in kits)
            {
                var part = kit.GetPart<PackableFixturePart>(); var def = PackableFixtureRegistry.Get(part.Kind); var batch = new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone);
                int bx = int.MinValue, by = int.MinValue; bool preferred = false;
                string limit = null;
                bool missingSource = false;
                foreach (var d in Directions)
                {
                    int x = origin.X + d.x, y = origin.Y + d.y;
                    var verdict = batch.Evaluate(x, y, def.Spec, kit, requireVisibleIntake: true);
                    if (!verdict.Ok)
                    {
                        firstRefusal ??= verdict.First;
                        if (verdict.Reasons.Contains(PlacementCheck.CapZone)) limit = PlacementCheck.CapZone;
                        else if (verdict.Reasons.Contains(PlacementCheck.CapWorld)) limit = PlacementCheck.CapWorld;
                        continue;
                    }
                    // A tray set down by "make camp" with nothing to settle from would only waste the kit: it stays in the pack unless a source is in reach of the cell.
                    if (part.Kind == CampKinds.Tray && !VisibleTraySource(zone, x, y, out _))
                    { missingSource = true; continue; }
                    bool known = hearthX != int.MinValue; int dist = known ? Math.Max(Math.Abs(x - hearthX), Math.Abs(y - hearthY)) : 0;
                    bool wants = part.Kind == CampKinds.Still ? !known || dist <= LiquidSettlingPart.FireReach : part.Kind == CampKinds.Box ? !known || dist >= 2 : true;
                    if (bx == int.MinValue || (wants && !preferred)) { bx = x; by = y; preferred = wants; }
                    if (wants) break;
                }
                if (bx == int.MinValue)
                {
                    if (missingSource) firstRefusal = NoTraySite;
                    string why = limit != null ? Reason(limit)
                        : missingSource ? "No open spot near a visible source."
                        : def.GroundClass == PlacementCheck.ShoreGround || def.GroundClass == PlacementCheck.IntakeGround
                            ? Reason(PlacementCheck.ClassSpecific, def) : "Try more open ground.";
                    packed.Add(kit.GetDisplayName() + ". " + why);
                    continue;
                }
                if (!SetDown(actor, kit, part, zone, SetDownCommand(zone, origin, bx, by, kit), tx)) return false;
                if (part.Kind == CampKinds.Hearth) { hearthX = bx; hearthY = by; }
                placed++;
            }
            if (placed == 0) return Reject(actor, trigger, command, firstRefusal ?? PlacementCheck.OpenNeighbours);
            tx.AfterCommit(() =>
            {
                MessageLog.Add("You make camp.");
                foreach (var group in packed.GroupBy(line => line))
                    MessageLog.Add("Still packed · " + (group.Count() > 1 ? N(group.Count()) + " × " : "") + group.Key);
            });
            return true;
        }

        /// <summary>Take up everything the player holds within <see cref="PackUpReach"/> in one action. All or nothing: if the whole camp cannot be carried, nothing is taken.</summary>
        static bool PackUp(Entity actor, Entity trigger, Zone zone, string command, InventoryTransaction tx)
        {
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, trigger, command, "actor-unavailable");
            var origin = zone.GetEntityCell(actor); var cell = zone.GetEntityCell(trigger);
            if (f.Length != 3 || Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[2] != trigger.ID || origin == null || cell == null || !IsPlayerHeld(trigger)
                || Math.Abs(cell.X - origin.X) > 1 || Math.Abs(cell.Y - origin.Y) > 1) return Reject(actor, trigger, command, "stale-selection");
            if (PackableFixturePart.IsStructure(trigger)) return Reject(actor, trigger, command, "stale-selection");
            var camp = HeldWithin(zone, origin, PackUpReach); if (camp.Count < 2) return Reject(actor, trigger, command, "stale-selection");
            if (camp.Any(piece => BedInUse(actor, piece, zone))) return Reject(actor, trigger, command, BedBusy);
            if (camp.Any(IsReservedCampBox)) return Reject(actor, trigger, command, PickupReserved);
            var pack = actor.GetPart<InventoryPart>();
            bool carriesStorage = camp.Any(CarriedStorage.UsesCarriedContents);
            if (!CanLiftCamp(pack, camp))
                return Reject(actor, trigger, command, "overweight-load");
            foreach (var fixture in camp)
                if (!TakeUp(actor, fixture, fixture.GetPart<PackableFixturePart>(), zone, TakeUpPrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + fixture.ID, tx, PackUpReach)) return false;
            if (carriesStorage && (actor.GetPart<InventoryPart>() != pack || !CarriedStorage.FitsCombinedLoad(pack, 0)))
                return Reject(actor, trigger, command, "overweight-load");
            int n = camp.Count; tx.AfterCommit(() => MessageLog.Add("You pack up camp (" + n + " things)."));
            return true;
        }

        /// <summary>Move one standing fixture one cell: the same take-up and set-down as the ordinary verbs, in one action, so it keeps its ID, contents, fuel and escrow.</summary>
        static bool Move(Entity actor, Entity fixture, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx)
        {
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, fixture, command, "actor-unavailable");
            var origin = zone.GetEntityCell(actor); var cell = zone.GetEntityCell(fixture);
            if (f.Length != 5 || !Int(f[3], out int x) || !Int(f[4], out int y) || Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[2] != fixture.ID || origin == null || cell == null || !IsPlayerHeld(fixture)
                || Math.Abs((long)x - origin.X) > MoveReach || Math.Abs((long)y - origin.Y) > MoveReach || (x == cell.X && y == cell.Y)) return Reject(actor, fixture, command, "stale-selection");
            bool closed = fixture.GetPart<DoorPart>()?.IsClosed == true;
            string name = part.CampName ?? "";
            if (!TakeUp(actor, fixture, part, zone, TakeUpPrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + fixture.ID, tx)) return false;
            if (!SetDown(actor, fixture, part, zone, SetDownCommand(zone, origin, x, y, fixture), tx, MoveReach, closed)) return false;
            // A moved kit is still part of its camp: the name that taking it up cleared comes back with it.
            tx.Do(() => part.CampName = name, () => part.CampName = "");

            var destination = zone.GetCell(x, y);
            var definition = PackableFixtureRegistry.Get(part.Kind);
            // Check the placement we still own after action observers. A separate relocation owns its new cell.
            tx.BeforeCommit(() => zone.GetEntityCell(fixture) != destination
                || WorldResourceActions.ActorCurrent(actor, zone) && zone.GetEntityCell(actor) == origin
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone, fixture)
                    .Evaluate(x, y, definition.Spec, fixture, requireVisibleIntake: true).Ok);
            return true;
        }

        private static string Pieces(int count) => count == 1 ? "1 piece" : N(count) + " pieces";

        /// <summary>Gives the whole camp (every held fixture within <see cref="HeldFixtureReader.ClusterRadius"/>, single-link) the next name in the list, or clears it after the last. Free, and undone with the rest of the transaction.</summary>
        static bool NameCamp(Entity actor, Entity trigger, Zone zone, string command, InventoryTransaction tx)
        {
            string[] f = command.Split('|');
            if (zone == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, trigger, command, "actor-unavailable");
            var origin = zone.GetEntityCell(actor); var cell = zone.GetEntityCell(trigger);
            if (f.Length != 5 || Uri.UnescapeDataString(f[1]) != zone.ZoneID || f[2] != trigger.ID || origin == null || cell == null || !IsPlayerHeld(trigger)
                || PackableFixturePart.IsStructure(trigger) || Math.Abs(cell.X - origin.X) > 1 || Math.Abs(cell.Y - origin.Y) > 1)
                return Reject(actor, trigger, command, "stale-selection");
            var camp = HeldFixtureReader.ClusterOf(zone, trigger);
            string current = HeldFixtureReader.CampNameOf(camp);
            if (f[3] != N(camp.Count) || f[4] != Uri.EscapeDataString(current))
                return Reject(actor, trigger, command, "stale-selection");
            string name = HeldFixtureReader.NextCampName(current);
            var parts = new List<PackableFixturePart>(); var before = new List<string>();
            foreach (var fixture in camp) { var p = fixture.GetPart<PackableFixturePart>(); if (p == null) continue; parts.Add(p); before.Add(p.CampName ?? ""); }
            tx.Do(() => { foreach (var p in parts) p.CampName = name; }, () => { for (int i = 0; i < parts.Count; i++) parts[i].CampName = before[i]; });
            string receipt = name == "" ? "You clear the name " + current : "You call this camp " + name;
            tx.AfterCommit(() => MessageLog.Add(receipt + " (" + Pieces(parts.Count) + ")."));
            return true;
        }

        // ── helpers ──

        static int Contents(Entity fixture) => fixture.GetPart<ContainerPart>()?.Contents.Count ?? 0;
        static bool Int(string text, out int value) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

        static bool Reject(Entity actor, Entity fixture, string command, string reason)
        {
            Diag.Record("furniture", "FixtureRefused", actor, fixture, new { command = (command ?? "").Split('|')[0], reason });
            MessageLog.Add(Reason(reason, PackableFixtureRegistry.Get(fixture?.GetPart<PackableFixturePart>()?.Kind)));
            return false;
        }
    }
}
