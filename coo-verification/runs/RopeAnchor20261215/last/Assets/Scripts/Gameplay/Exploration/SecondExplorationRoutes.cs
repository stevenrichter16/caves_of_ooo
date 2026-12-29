using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public sealed class RopeShortcutPart : SecondExplorationServicePart, IDescribeState
    {
        public override string Name => "RopeShortcut";
        public string ZoneID, OtherZoneID;
        public int X, Y, OtherX, OtherY;
        public bool Down, Installed;
        const string RigCommand = "RigRopeShortcut";
        const string CordCommand = "TieLandingRope|";
        internal const string CutReason = "This anchor has no matching landing. Use the stairs instead.";
        const string Harvest = "Harvest mature knotflax for cord.";
        internal static bool CutPin(Entity owner) => owner?.BlueprintName == "RopeAnchor"
            && !owner.HasPart<RopeShortcutPart>() && !HasStairs(owner);
        internal const string LegacyGuidance = "\nTwo knotflax cord will rig a reciprocal rope to the corresponding lower terrace. First visit both existing levels and confirm their landings; then use the ordinary stair controls at the installed line.";
        protected override string[] Verbs => new[] { RigCommand };
        protected override bool Civilian => false;
        protected override bool Current(Entity actor, Zone zone) => base.Current(actor, zone)
            && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity));
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        public string DescribeState(DescribeContext context)
        {
            var zone = context?.Zone;
            if (zone == null || context.Owner != ParentEntity || ParentEntity?.GetPart<RopeShortcutPart>() != this
                || !WorldResourceActions.Ground(ParentEntity, zone) || zone.GetEntityPosition(ParentEntity) != (X, Y))
                return null;

            if (Installed)
            {
                if (!Connected(zone))
                    return "Both landings need to be connected before you can use this rope.";
                return Down
                    ? "The rope is rigged. Use the ordinary stair controls to descend when the other landing is clear."
                    : "The rope is rigged. Use the ordinary stair controls to climb when the other landing is clear.";
            }

            string guidance = RigBlock(zone);
            if (guidance != null) return guidance + " Rigging takes two lengths of knotflax cord.";
            var count = context.Viewer == null ? 2 : CordPayment(context.Viewer, null).Count;
            return "Both landings are clear. " + (count == 2
                ? "Use two lengths of knotflax cord here. Stand on the landing to climb."
                : Shortage(count));
        }

        internal bool Connected(Zone zone) => Installed
            && Endpoint(zone, out var manager, out _, out _, out var other)
            && other.Installed && HasLink(manager, this) && HasLink(manager, other);

        static bool HasLink(OverworldZoneManager manager, RopeShortcutPart end)
        {
            string direction = end.Down ? "StairsDown" : "StairsUp";
            if (!end.ParentEntity.HasTag(direction)
                || (end.Down ? !end.ParentEntity.HasPart<StairsDownPart>() : !end.ParentEntity.HasPart<StairsUpPart>()))
                return false;

            var links = manager.GetConnections(end.ZoneID).Where(c => AtAnchor(c, end)).ToArray();
            return links.Length == 1 && links[0].Type == direction && links[0].TargetZoneID == end.OtherZoneID
                && links[0].TargetX == end.OtherX && links[0].TargetY == end.OtherY;
        }

        static bool AtAnchor(ZoneConnection connection, RopeShortcutPart end)
            => connection.SourceZoneID == end.ZoneID && connection.SourceX == end.X && connection.SourceY == end.Y;

        static bool HasStairs(Entity owner) => owner.HasPart<StairsDownPart>() || owner.HasPart<StairsUpPart>();

        bool ClearLandings(Zone zone, Zone otherZone, Entity other)
            => !zone.GetCell(X, Y).BlocksMovement(ParentEntity) && !otherZone.GetCell(OtherX, OtherY).BlocksMovement(other);

        bool CanRig(Zone zone, out OverworldZoneManager manager, out Zone otherZone, out Entity other, out RopeShortcutPart counterpart)
        {
            return Endpoint(zone, out manager, out otherZone, out other, out counterpart)
                && !Installed && !counterpart.Installed && !HasStairs(ParentEntity) && !HasStairs(other)
                && ClearLandings(zone, otherZone, other)
                && !HasConnectionAt(manager, this) && !HasConnectionAt(manager, counterpart);
        }

        static bool HasConnectionAt(OverworldZoneManager manager, RopeShortcutPart end)
            => manager.GetConnections(end.ZoneID).Any(c => AtAnchor(c, end));

        string RigBlock(Zone zone)
        {
            if (CanRig(zone, out var manager, out _, out _, out _)) return null;
            if (!string.IsNullOrEmpty(OtherZoneID) && manager?.CachedZones.ContainsKey(OtherZoneID) == false)
                return "Use the ordinary stairs to reach and check the other landing first.";
            if (zone.GetEntityCell(ParentEntity)?.BlocksMovement(ParentEntity) == true)
                return "Clear this landing first. Stand beside the anchor to rig it.";
            return "Both landings need to be clear and unrigged.";
        }

        // Quote and pay the same two usable units. The selected stack gets first use.
        static bool Usable(Entity actor, Entity cord) => cord?.BlueprintName == "KnotflaxCord"
            && SecondExplorationActions.Carried(actor, cord) && actor.GetPart<InventoryPart>().CanConsumeOne(cord);

        readonly struct Payment
        {
            public readonly Entity First, Second;
            public int Count => First == null ? 0 : Second == null ? 1 : 2;
            public Payment(Entity first, Entity second) { First = first; Second = second; }

            public bool Spend(InventoryTransaction tx, Entity actor, string command)
                => Count == 2 && SecondExplorationActions.Consume(tx, actor, First, First == Second ? 2 : 1, command)
                    && (First == Second || SecondExplorationActions.Consume(tx, actor, Second, 1, command));
        }

        static Payment CordPayment(Entity actor, Entity selected)
        {
            var inventory = actor?.GetPart<InventoryPart>();
            if (inventory == null || (selected != null && !Usable(actor, selected))) return default;
            Entity first = selected ?? inventory.Objects.FirstOrDefault(item => Usable(actor, item));
            if (first == null) return default;
            return new Payment(first, SecondExplorationActions.Units(first) >= 2 ? first :
                inventory.Objects.FirstOrDefault(item => item != first && Usable(actor, item)));
        }

        static string Shortage(int count) => "You need two lengths of knotflax cord. "
            + (count == 1 ? "Bring 1 more. " : "") + Harvest;

        protected override void Choices(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null) return;
            int before = actions.Actions.Count;
            AddChoice(actor, zone, actions, null, "");
            if (actions.Actions.Count > before) actions.Actions[before].AtVisibleEntity(zone, ParentEntity);
        }

        void AddChoice(Entity actor, Zone zone, InventoryActionList actions, Entity selected, string where)
        {
            if (Installed || actions == null) return;
            string label = "rig rope" + where;
            string block = RigBlock(zone);
            if (block != null)
            {
                actions.AddDisabled(RigCommand, label + " (check landings)", "rope-landing-unavailable", block, priority: 24).Hint = block;
                return;
            }
            var payment = CordPayment(actor, selected);
            if (payment.Count < 2)
            {
                string reason = Shortage(payment.Count);
                actions.AddDisabled(RigCommand, label + $" ({payment.Count}/2 knotflax cord)", "rope-cord-missing", reason, priority: 24).Hint = reason;
                return;
            }
            string command = selected == null ? RigCommand : Quote(actor, zone, payment);
            actions.AddActionWithHint(RigCommand, label + " (2 knotflax cord)", command,
                "Spend two cords to join the landings. Stand on either end to climb.", priority: 24, time: ActionTime.OneAction);
        }

        // A ledge often shares an anchor's cell. Keep the action reachable from
        // the pile, while retaining the exact owner and the existing pickup order.
        internal static void AddLocalRow(System.Collections.Generic.List<InventoryAction> rows,
            Entity owner, Cell cell, Entity actor, bool pile)
        {
            var zone = cell?.ParentZone;
            var part = owner?.GetPart<RopeShortcutPart>();
            if ((part == null ? !CutPin(owner) : !pile || part.Installed)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || !SecondExplorationActions.Near(actor, owner, zone)) return;
            var choices = new InventoryActionList();
            if (part == null) AddCutRow(choices, "");
            else if (part.ParentEntity == owner && part.Current(actor, zone)) part.Choices(actor, zone, choices);
            foreach (var row in choices.Actions)
            {
                row.Via = owner;
                rows.Add(row.AtVisibleEntity(zone, owner));
            }
        }

        static void AddCutRow(InventoryActionList actions, string where)
            => actions.AddDisabled(RigCommand, "rig rope" + where + " (no matching landing)",
                "rope-cut-pin", CutReason, priority: 24).Hint = CutReason;

        internal static void AddCordRows(Entity actor, Entity item, Zone zone, InventoryActionList actions,
            (int x, int y, string name)[] directions)
        {
            if (actions == null || !Usable(actor, item) || !WorldResourceActions.ActorCurrent(actor, zone)) return;
            var origin = zone.GetEntityCell(actor);
            foreach (var (dx, dy, name) in directions)
            {
                var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                if (cell?.IsVisible != true || !cell.Explored) continue;
                foreach (var owner in cell.Objects)
                {
                    var part = owner.GetPart<RopeShortcutPart>();
                    if ((part == null && !CutPin(owner)) || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                        || !SecondExplorationActions.Near(actor, owner, zone)) continue;
                    if (part == null) AddCutRow(actions, " " + name);
                    else if (part.ParentEntity == owner && part.Current(actor, zone))
                        part.AddChoice(actor, zone, actions, item, " " + name);
                }
            }
        }

        static string Key(Entity item) => Uri.EscapeDataString(item.ID) + ":" + SecondExplorationActions.Units(item);
        string Quote(Entity actor, Zone zone, Payment payment)
        {
            var origin = zone.GetEntityCell(actor);
            return CordCommand + Uri.EscapeDataString(ParentEntity.ID) + "|" + Uri.EscapeDataString(zone.ZoneID)
                + $"|{origin.X}|{origin.Y}|{X}|{Y}|" + Key(payment.First) + "|" + Key(payment.Second);
        }

        internal static bool IsCordCommand(string command) => command?.StartsWith(CordCommand, StringComparison.Ordinal) == true;

        internal static bool RigFromCord(Entity actor, Entity item, Zone zone, string command, InventoryTransaction tx)
        {
            var fields = command.Split('|');
            if (tx == null || fields.Length != 9 || !Usable(actor, item)) return false;
            var owner = WorldResourceActions.ExactGround(zone, fields[1]);
            var part = owner?.GetPart<RopeShortcutPart>();
            bool Available() => part != null && part.ParentEntity == owner && part.Current(actor, zone);
            if (!Available() || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || !Available()) return false;
            var payment = CordPayment(actor, item);
            if (payment.Count != 2 || command != part.Quote(actor, zone, payment)
                || !SecondExplorationActions.Claim(tx, actor, command, owner)
                || !part.Rig(actor, zone, command, tx, payment)) return false;
            SecondExplorationActions.Report(tx, actor, owner, command);
            return true;
        }

        bool Endpoint(Zone zone, out OverworldZoneManager manager, out Zone otherZone, out Entity other, out RopeShortcutPart counterpart)
        {
            manager = WorldLocationContext.For(zone); otherZone = null; other = null; counterpart = null;
            if (manager == null || ZoneID != zone.ZoneID || !manager.CachedZones.TryGetValue(ZoneID, out var current) || current != zone
                || string.IsNullOrEmpty(OtherZoneID) || OtherZoneID == ZoneID || !manager.CachedZones.TryGetValue(OtherZoneID, out otherZone)
                || WorldLocationContext.For(otherZone) != manager || zone.GetEntityPosition(ParentEntity) != (X, Y) || !zone.InBounds(X,Y) || !otherZone.InBounds(OtherX,OtherY)) return false;
            var found = otherZone.GetCell(OtherX, OtherY).Objects.Where(e => e.GetPart<RopeShortcutPart>() is RopeShortcutPart r
                && r.ZoneID == OtherZoneID && r.OtherZoneID == ZoneID && r.X == OtherX && r.Y == OtherY && r.OtherX == X && r.OtherY == Y && r.Down != Down).ToArray();
            if (found.Length != 1) return false; other = found[0]; counterpart = other.GetPart<RopeShortcutPart>();
            return SecondExplorationActions.Live(other) && WorldResourceActions.Ground(other, otherZone);
        }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
            => command == RigCommand && Rig(actor, zone, command, tx, CordPayment(actor, null));

        bool Rig(Entity actor, Zone zone, string command, InventoryTransaction tx, Payment payment)
        {
            if (!CanRig(zone, out var manager, out var otherZone, out var other, out var counterpart)
                || !tx.TryClaim(other, actor, command)) return false;
            if (!payment.Spend(tx, actor, command) || !Current(actor, zone)
                || !CanRig(zone, out var managerAfter, out var zoneAfter, out var ownerAfter, out var partAfter)
                || managerAfter != manager || zoneAfter != otherZone || ownerAfter != other || partAfter != counterpart) return false;
            var forward = new ZoneConnection { SourceZoneID = ZoneID, SourceX = X, SourceY = Y, TargetZoneID = OtherZoneID, TargetX = OtherX, TargetY = OtherY, Type = Down ? "StairsDown" : "StairsUp" };
            var reverse = new ZoneConnection { SourceZoneID = OtherZoneID, SourceX = OtherX, SourceY = OtherY, TargetZoneID = ZoneID, TargetX = X, TargetY = Y, Type = Down ? "StairsUp" : "StairsDown" };
            Part first = Down ? (Part)new StairsDownPart() : new StairsUpPart(); Part second = Down ? (Part)new StairsUpPart() : new StairsDownPart();
            string firstTag = Down ? "StairsDown" : "StairsUp", secondTag = Down ? "StairsUp" : "StairsDown";
            var owner = ParentEntity;
            bool hadFirstTag = owner.Tags.TryGetValue(firstTag, out string priorFirstTag);
            bool hadSecondTag = other.Tags.TryGetValue(secondTag, out string priorSecondTag);
            tx.Do(null, () =>
            {
                manager.RemoveConnection(forward); manager.RemoveConnection(reverse); owner.RemovePart(first); other.RemovePart(second);
                if (hadFirstTag) owner.Tags[firstTag] = priorFirstTag; else owner.Tags.Remove(firstTag);
                if (hadSecondTag) other.Tags[secondTag] = priorSecondTag; else other.Tags.Remove(secondTag);
                Installed = counterpart.Installed = false;
            });
            // Input/stair approach uses Parts; native destination selection uses tags.
            // Both authorities join the same two-owner rollback receipt.
            ParentEntity.AddPart(first); other.AddPart(second); ParentEntity.SetTag(firstTag); other.SetTag(secondTag);
            manager.RegisterConnection(forward); manager.RegisterConnection(reverse); Installed = counterpart.Installed = true;
            // Inventory observers can still interrupt after both ends have been staged.
            // Validate this exact crossing before the two lengths become payment.
            tx.BeforeCommit(() => ParentEntity == owner && owner.GetPart<RopeShortcutPart>() == this
                && Current(actor, zone) && counterpart.ParentEntity == other && other.GetPart<RopeShortcutPart>() == counterpart
                && WorldLocationContext.For(zone) == manager && other.SpatialZone == otherZone
                && first.ParentEntity == owner && second.ParentEntity == other && Connected(zone)
                && ClearLandings(zone, otherZone, other)
                && manager.GetConnections(zone.ZoneID).Contains(forward) && manager.GetConnections(zone.ZoneID).Contains(reverse)
                && manager.GetConnections(otherZone.ZoneID).Contains(forward) && manager.GetConnections(otherZone.ZoneID).Contains(reverse));
            tx.AfterCommit(() =>
            {
                MessageLog.Add("Rope rigged. Step onto either landing and interact underfoot to climb.");
                ZoneRenderHooks.MarkFullDirty("Rope.Installed");
            });
            return true;
        }
    }
    public sealed class LocalPassagePermitPart : SecondExplorationServicePart
    {
        public override string Name => "LocalPassagePermit";
        public Entity PermitHolder;
        protected override string[] Verbs => new[] { "PermitPassage" };
        internal bool CurrentPost(Zone zone)
        {
            var role = ParentEntity?.GetPart<SpreadTerritoryPart>();
            if (role?.Configured != true || role.ZoneID != zone?.ZoneID || !WorldResourceActions.Ground(role.Post, zone)
                || !WorldResourceActions.Ground(ParentEntity, zone) || !SecondExplorationActions.Live(ParentEntity)) return false;
            return zone.GetEntityPosition(role.Post) == (role.PostX, role.PostY) && role.Left <= role.Right && role.Top <= role.Bottom
                && zone.InBounds(role.Left, role.Top) && zone.InBounds(role.Right, role.Bottom);
        }
        internal bool Inside(Entity actor, Zone zone)
        {
            var role = ParentEntity?.GetPart<SpreadTerritoryPart>(); var cell = actor == null ? null : zone?.GetEntityCell(actor);
            return role != null && cell != null && cell.X >= role.Left && cell.X <= role.Right && cell.Y >= role.Top && cell.Y <= role.Bottom;
        }
        public bool Allows(Entity actor, Zone zone)
        {
            var token = actor?.GetPart<LocalPassageTokenPart>();
            return CurrentPost(zone) && PermitHolder == actor && token?.Guard == ParentEntity && !token.Spent
                && !ParentEntity.GetPart<BrainPart>().IsPersonallyHostileTo(actor);
        }
        internal bool ClaimsEntry(Entity actor, Zone zone) => actor?.HasTag("Player") == true && CurrentPost(zone) && Inside(actor, zone) && !Allows(actor, zone);
        protected override bool Current(Entity actor, Zone zone) => SecondExplorationActions.Near(actor, ParentEntity, zone) && CurrentPost(zone)
            && ParentEntity.GetPart<BrainPart>() is BrainPart b && !b.IsPersonallyHostileTo(actor) && (b.Target == null || b.Target == actor)
            && !FactionManager.IsHostile(ParentEntity, actor);
        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        { if (!Inside(actor, zone) && !Allows(actor, zone)) Offer(a, "(4dr) buy one cutbank passage", "PermitPassage"); }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (command != "PermitPassage" || Inside(actor, zone) || Allows(actor, zone) || !SecondExplorationActions.Pay(tx, actor, ParentEntity, 4)) return false;
            var oldToken = actor.GetPart<LocalPassageTokenPart>(); if (oldToken != null && !oldToken.Spent) return false;
            var prior = PermitHolder; var token = new LocalPassageTokenPart { Guard = ParentEntity };
            tx.Do(() => { if (oldToken != null) actor.RemovePart(oldToken); actor.AddPart(token); PermitHolder = actor; },
                () => { actor.RemovePart(token); if (oldToken != null) actor.AddPart(oldToken); PermitHolder = prior; }); return true;
        }
    }
    /// <summary>Exact local passage state follows actual successful actor moves,
    /// not guard scheduling speed. Public fields are ordinary replacement-save data.</summary>
    public sealed class LocalPassageTokenPart : Part
    {
        public override string Name => "LocalPassageToken";
        public Entity Guard;
        public bool Entered, Spent;
        public override bool HandleEvent(GameEvent e)
        {
            if (Spent || (e.ID != "AfterMove" && e.ID != "EndTurn")) return true;
            var permit = Guard?.GetPart<LocalPassagePermitPart>(); var zone = Guard?.SpatialZone;
            if (permit == null || zone == null || !permit.CurrentPost(zone) || permit.PermitHolder != ParentEntity) { Spent = true; return true; }
            if (ParentEntity.SpatialZone == zone && permit.Inside(ParentEntity, zone)) Entered = true;
            else if (Entered)
            {
                Spent = true; Diag.Record("event", "LocalPassageCompleted", ParentEntity, Guard, new { zoneId = zone.ZoneID });
            }
            return true;
        }
    }
}
