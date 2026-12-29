from pathlib import Path
w=Path(__file__).parent
tests,routes,exam,combat,interaction=map(Path,(w/'owned').read_text().splitlines())
def replace(path,a,b):
 s=path.read_text();assert s.count(a)==1,(path,a);path.write_text(s.replace(a,b))
replace(routes,'''        const string RigLabel = "rig rope (two knotflax cord)";
        const string CordNeeded = "You need two usable knotflax cord.";''','''        const string CordCommand = "TieLandingRope|";
        internal const string CutReason = "This anchor has no matching landing. Use the stairs instead.";
        const string Harvest = "Harvest mature knotflax for cord.";
        internal static bool CutPin(Entity owner) => owner?.BlueprintName == "RopeAnchor"
            && !owner.HasPart<RopeShortcutPart>() && !HasStairs(owner);''')
replace(routes,'''            return context.Viewer == null || HasRiggingCord(context.Viewer)
                ? "Both landings are clear. Rig the rope from here with two knotflax cord."
                : "Both landings are clear. " + CordNeeded;''','''            var count = context.Viewer == null ? 2 : CordPayment(context.Viewer, null).Count;
            return "Both landings are clear. " + (count == 2
                ? "Rig the rope here with two knotflax cord. Stand on the landing to climb."
                : Shortage(count));''')
s=routes.read_text()
i=s.index('        static bool HasRiggingCord')
j=s.index('        bool Endpoint(',i)
s=s[:i]+'''        // Quote and pay the same two usable units. The selected stack gets first use.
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

        static string Shortage(int count) => "You need two knotflax cord. "
            + (count == 1 ? "Bring 1 more. " : "") + Harvest;

        protected override void Choices(Entity actor, Zone zone, InventoryActionList actions)
            => AddChoice(actor, zone, actions, null, "");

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
            bool Available() => part != null && part.ParentEntity == owner && part.Current(actor, zone)
                && WorldResourceActions.DisclosedGroundOccupant(owner, zone, zone.GetEntityCell(owner));
            if (!Available() || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || !Available()) return false;
            var payment = CordPayment(actor, item);
            if (payment.Count != 2 || command != part.Quote(actor, zone, payment)
                || !SecondExplorationActions.Claim(tx, actor, command, owner)
                || !part.Rig(actor, zone, command, tx, payment)) return false;
            SecondExplorationActions.Report(tx, actor, owner, command);
            return true;
        }

'''+s[j:]
routes.write_text(s)
replace(routes,'''        {
            if (command != RigCommand || !CanRig(zone, out var manager, out var otherZone, out var other, out var counterpart)''','''            => command == RigCommand && Rig(actor, zone, command, tx, CordPayment(actor, null));

        bool Rig(Entity actor, Zone zone, string command, InventoryTransaction tx, Payment payment)
        {
            if (!CanRig(zone, out var manager, out var otherZone, out var other, out var counterpart)''')
replace(routes,'!SecondExplorationActions.Spend(tx, actor, "KnotflaxCord", 2, command)','!payment.Spend(tx, actor, command)')
replace(exam,'            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<RopeShortcutPart>()?.ParentEntity == owner','''            if (owner?.GetPart<ExaminablePart>() == this && RopeShortcutPart.CutPin(owner))
                return RopeShortcutPart.CutReason + "\\n" + Text;
            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<RopeShortcutPart>()?.ParentEntity == owner''')
replace(combat,'|| CordSnareActions.IsCommand(command) ||','|| RopeShortcutPart.IsCordCommand(command) || CordSnareActions.IsCommand(command) ||')
replace(combat,'            CordSnareActions.AddActions(actor, item, zone, actions);','''            RopeShortcutPart.AddCordRows(actor, item, zone, actions, Directions);
            CordSnareActions.AddActions(actor, item, zone, actions);''')
replace(combat,'            if (CordSnareActions.IsCommand(command))','''            if (RopeShortcutPart.IsCordCommand(command)) return RopeShortcutPart.RigFromCord(actor, item, zone, command, transaction);
            if (CordSnareActions.IsCommand(command))''')
replace(interaction,'''            foreach (var owner in cell.Occupants)
                AddStairRow(rows.Actions, owner, cell, actor, pile: true);''','''            foreach (var owner in cell.Occupants)
            {
                AddStairRow(rows.Actions, owner, cell, actor, pile: true);
                RopeShortcutPart.AddLocalRow(rows.Actions, owner, cell, actor, pile: true);
            }''')
replace(interaction,'''            AddStairRow(actions, target, cell, actor, pile: false);''','''            AddStairRow(actions, target, cell, actor, pile: false);
            RopeShortcutPart.AddLocalRow(actions, target, cell, actor, pile: false);''')
