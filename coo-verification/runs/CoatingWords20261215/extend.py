from pathlib import Path
import sys
root=Path('Assets/Scripts/Gameplay')
f=root/'Installations/PackableFixtures.cs'
s=f.read_text()
i=s.index('        public bool TryBlock(',s.index('public static bool IsInertKit'))
s=s[:i]+'''        /// <summary>A traveler can remove goods already collected by a loose kit.
        /// This never authorizes operating a station from the pack.</summary>
        internal static bool CanUnload<T>(Entity actor, Zone zone, T contents) where T : Part
        {
            var owner = contents?.ParentEntity;
            var kit = owner?.GetPart<PackableFixturePart>();
            return kit != null && kit.ParentEntity == owner && kit.SetTick == -1
                && owner.GetPart<T>() == contents && owner.Parts.Count(p => p is T) == 1
                && owner.Parts.Count(p => p is PackableFixturePart) == 1 && owner.Parts.Count(p => p is PhysicsPart) == 1
                && owner.Parts.OfType<InstallablePart>().All(p => p.State == InstallablePart.Loose)
                && !owner.HasPart<InstallationMarkerPart>() && IsInertKit(owner)
                && PackableFixtureRegistry.Get(kit.Kind)?.Blueprint == owner.BlueprintName
                && WorldResourceActions.ActorCurrent(actor, zone) && !string.IsNullOrEmpty(actor.ID)
                && WorldResourceActions.Carried(actor, owner) && actor.GetPart<InventoryPart>().Objects.Contains(owner)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
        }

'''+s[i:]
f.write_text(s)
f=root/'Items/FishTrapPart.cs';s=f.read_text()
i=s.index('        bool CarriedKit(');j=s.index('        string PackedChoice',i)
s=s[:i]+'''        bool CarriedKit(Entity actor, Zone zone) => PackableFixturePart.CanUnload(actor, zone, this);

'''+s[j:]
f.write_text(s)
f=root/'Items/SettlingTrayPart.cs';s=f.read_text()
def rep(a,b):
 global s
 assert s.count(a)==1,(a,s.count(a))
 s=s.replace(a,b)
rep('Carried it is a kit (no rows, no catching); the clock starts at the set-down. What it holds stays in it when it is taken up.', 'A carried tray stops collecting. Its recorded contents can be gathered without setting it down again.')
rep('SettlingTrayPart : Part, IDescribeState, IDescribeUse','SettlingTrayPart : Part, IDescribeState, IDescribeUse, IInventoryActionReceiptOwner')
rep('        public const string Command = "GatherTray";','''        public const string Command = "GatherTray";
        const string UnpackPrefix = "UnpackTray|";
        static bool IsUnpack(string command) => command?.StartsWith(UnpackPrefix, StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => IsUnpack(command) && ParentEntity?.GetPart<SettlingTrayPart>() == this;''')
rep('                guide.How.Add($"Set it down within', '''                if (Held > 0) guide.How.Add("Choose Gather in your pack to take what is in the tray.");
                guide.How.Add($"Set it down within''')
rep('            guide.How.Add("When the tray is ready, press C, point toward it and choose Gather.");','''            else guide.How.Add("Press C, point toward the tray and choose Gather.");''')
rep('            guide.WhyNot = "you are not beside it";','''            guide.WhyNot = standing ? "you are not beside it" : "set down the tray to collect more";''')
rep('            if (e.ID == "InventoryAction" && e.GetStringParameter("Command") == Command)','''            string command = e.ID == "InventoryAction" ? e.GetStringParameter("Command") : null;
            if (command == Command || IsUnpack(command))''')
rep('if (Take(actor, zone, e.GetParameter<InventoryTransaction>', 'if (Take(actor, zone, command, e.GetParameter<InventoryTransaction>')
rep('        void AddRows(Entity actor, Zone zone, InventoryActionList actions)', '''        // Only pickup can charge a source. A packed tray uses the saved material
        // even after the traveler reaches a different kind of ground.
        string PackedChoice(Entity actor, Zone zone, out int amount)
        {
            amount = 0;
            if (Held <= 0 || Held > MaxHeld || !PackableFixturePart.CanUnload(actor, zone, this)) return null;
            var kind = ProofingRegistry.ById(Element);
            var factory = HarvestablePart.Factory;
            if (factory == null || string.IsNullOrEmpty(kind?.Collects)) return null;
            int unit = SiftableStockPart.Weight(factory, kind.Collects);
            if (unit <= 0) return null;
            var pack = actor.GetPart<InventoryPart>();
            amount = pack.MaxWeight < 0 ? Held : Math.Min(Held, Math.Max(0, pack.MaxWeight - pack.GetCarriedWeight()) / unit);
            var kit = ParentEntity.GetPart<PackableFixturePart>();
            return $"{UnpackPrefix}{PreparationActions.Escaped(ParentEntity)}|{PreparationActions.Escaped(actor)}|"
                + $"{kit.PlacementSerial},{LastTick},{Progress},{Held},{amount}|{Uri.EscapeDataString(Element)}|{Uri.EscapeDataString(kind.Collects)}";
        }

        void AddRows(Entity actor, Zone zone, InventoryActionList actions)''')
rep('            if (actions == null || actor == null || zone == null || !Standing(zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;', '''            if (actions == null || actor == null || zone == null) return;
            if (!Standing(zone))
            {
                string choice = PackedChoice(actor, zone, out int amount);
                if (choice == null) return;
                string label = "gather the " + ReagentName(ProofingRegistry.ById(Element));
                if (amount == 0)
                    actions.AddDisabled("UnpackTray", label, "no-room", "Make room in your pack. The material stays in the tray.", 'g', 20);
                else
                    actions.AddActionWithHint("UnpackTray", $"{label} ({amount})", choice,
                        amount < Held ? $"Room for {amount} of {Held}. The rest stays in the tray." : "Take the material and keep the tray packed.",
                        'g', 20, false, ActionTime.OneAction);
                return;
            }
            if (!WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;''')
rep('        bool Take(Entity actor, Zone zone, InventoryTransaction tx)','        bool Take(Entity actor, Zone zone, string command, InventoryTransaction tx)')
rep('            if (actor == null || zone == null || pack == null || !Standing(zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return Block(actor, "invalid-context", "You cannot reach the tray now.");','''            if (actor == null || zone == null || pack == null) return false;
            bool packed = IsUnpack(command);
            int quoted = 0;
            var owner = ParentEntity;
            var kit = owner?.GetPart<PackableFixturePart>();
            var saved = (owner?.ID, actor.ID, kit?.PlacementSerial, Element, Held, LastTick, Progress);
            bool Reachable() => ParentEntity == owner && actor.GetPart<InventoryPart>() == pack
                && (packed ? PackableFixturePart.CanUnload(actor, zone, this) && owner.GetPart<PackableFixturePart>() == kit
                    && (owner.ID, actor.ID, kit?.PlacementSerial, Element, Held, LastTick, Progress) == saved
                    : Standing(zone) && WorldResourceActions.Nearby(actor, owner, zone));
            if (!Reachable()) return Block(actor, "invalid-context", "You cannot reach the tray now.");
            if (packed && (tx == null || PackedChoice(actor, zone, out quoted) != command || quoted == 0))
                return Block(actor, "changed-catch", "The material or the room in your pack changed. Check the tray again.");''')
rep('                if (reagent == null) return Block', '                if (reagent == null || reagent.BlueprintName != kind.Collects) return Block')
rep('                if (!Standing(zone) || actor.GetPart<InventoryPart>() != pack || !WorldResourceActions.Nearby(actor, ParentEntity, zone))','                if (!Reachable())')
rep('                if (give <= 0) return Block', '                if (packed && give != quoted) return Block(actor, "changed-catch", "The amount that fits changed. Check the tray again.");\n                if (give <= 0) return Block')
rep('                if (!Standing(zone) || actor.GetPart<InventoryPart>() != pack || !WorldResourceActions.Nearby(actor, ParentEntity, zone)\n                    || after.Holder', '                if (!Reachable() || after.Holder')
rep('''                if (!StageCatch(actor, zone, now, after, tx)) return false;
                Held -= give;
                if (Held == 0) Element = "";
                var owner = ParentEntity; string label = ReagentName(kind);''','''                if (packed)
                {
                    // Leave later listeners' independent changes intact if they veto this transfer.
                    receipt.WatchChangedOwners(tx);
                    tx.BeforeCommit(() => Reachable() && ProofingRegistry.ById(Element) == kind
                        && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
                    tx.ApplyAtCommit(() => { Held -= give; if (Held == 0) Element = ""; },
                        () => { Held = saved.Held; Element = saved.Element; });
                }
                else
                {
                    if (!StageCatch(actor, zone, now, after, tx)) return false;
                    Held -= give;
                    if (Held == 0) Element = "";
                }
                string label = ReagentName(kind);''')
rep('                    ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner), "Settling tray emptied");','                    if (!packed) ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner), "Settling tray emptied");')
rep('MessageLog.Add("You lift the pan and take " + give', 'MessageLog.Add((packed ? "You take " : "You lift the pan and take ") + give')
rep('Only pickup can charge a source.', 'Pickup has already charged the source.')
f.write_text(s)
