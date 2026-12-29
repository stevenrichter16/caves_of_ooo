from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/FishTrapPart.cs')
s=p.read_text()
def change(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
change('Carried it is a kit (no rows, no catching); the clock starts at the set-down. Fish it holds stay in it when it is taken up.', 'A packed trap stops fishing. The traveler may remove fish already paid for at pickup.')
change('private const string StorePrefix = "StoreTrapFish|";','private const string StorePrefix = "StoreTrapFish|", UnpackPrefix = "UnpackTrapFish|";')
change('public bool OwnsInventoryReceipt(string command) => IsStore(command) && ParentEntity?.GetPart<FishTrapPart>() == this;', '''private static bool IsUnpack(string command) => command?.StartsWith(UnpackPrefix, StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => (IsStore(command) || IsUnpack(command)) && ParentEntity?.GetPart<FishTrapPart>() == this;''')
change('Set the trap down to collect them.', 'Take the fish from the trap in your pack.')
change('''                guide.How.Add("Choose Set down from your pack.''','''                if (Held > 0) guide.How.Add("Choose Take on the packed trap to remove the catch. You only need a shore to catch more.");
                guide.How.Add("Choose Set down from your pack.''')
change('if (command == Command || IsStore(command))', 'if (command == Command || IsStore(command) || IsUnpack(command))')
i=s.index('        void AddRows(Entity actor')
s=s[:i]+'''        // Pickup already charged the pond. Opening this kit is a transfer of
        // that recorded catch, independent of the water or clock at this site.
        bool CarriedKit(Entity actor, Zone zone)
        {
            var trap = ParentEntity;
            var kit = trap?.GetPart<PackableFixturePart>();
            return kit != null && kit.ParentEntity == trap && kit.SetTick == -1
                && trap.GetPart<FishTrapPart>() == this && trap.Parts.Count(p => p is FishTrapPart) == 1
                && trap.Parts.Count(p => p is PackableFixturePart) == 1
                && !trap.HasPart<InstallationMarkerPart>() && PackableFixturePart.IsInertKit(trap)
                && PackableFixtureRegistry.Get(kit.Kind)?.Blueprint == trap.BlueprintName
                && WorldResourceActions.ActorCurrent(actor, zone) && WorldResourceActions.Carried(actor, trap)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
        }

        string PackedChoice(Entity actor, Zone zone, out int count)
        {
            count = 0;
            if (Held <= 0 || Held > Capacity || CaughtSpecies?.Count != Held || !CarriedKit(actor, zone)
                || HarvestablePart.Factory == null || CaughtSpecies.Any(s => FishSpecies.NameOf(s) == null)) return null;
            var pack = actor.GetPart<InventoryPart>();
            int room = pack.MaxWeight < 0 ? int.MaxValue : Math.Max(0, pack.MaxWeight - pack.GetCarriedWeight());
            foreach (var species in CaughtSpecies)
            {
                int unit = SiftableStockPart.Weight(HarvestablePart.Factory, species);
                if (unit <= 0) return null;
                if (unit > room) break;
                count++;
                room -= unit;
            }
            var kit = ParentEntity.GetPart<PackableFixturePart>();
            return $"{UnpackPrefix}{PreparationActions.Escaped(ParentEntity)}|{PreparationActions.Escaped(actor)}|"
                + $"{kit.PlacementSerial},{LastTick},{Progress},{Capacity},{count}|{string.Join(",", CaughtSpecies)}";
        }

''' +s[i:]
change('''            if (actions == null || actor == null || zone == null || !Standing(zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;''','''            if (actions == null || actor == null || zone == null) return;
            if (!Standing(zone))
            {
                string choice = PackedChoice(actor, zone, out int count);
                if (choice == null) return;
                if (count == 0)
                    actions.AddDisabled("UnpackTrapFish", "take the fish", "no-room", "Make room in your pack for a fish.", 't', 20);
                else
                    actions.AddActionWithHint("UnpackTrapFish", "take " + CatchLabel(null, null, count), choice,
                        count < Held ? $"Only {count} fit. The rest stay in the trap." : "Move the catch into your pack. Keep the trap.",
                        't', 20, false, ActionTime.OneAction);
                return;
            }
            if (!WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;''')
change('''            if (actor == null || zone == null || pack == null || !Standing(zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return Block(actor, "invalid-context", "You cannot reach the trap now.");''','''            if (actor == null || zone == null || pack == null) return false;
            bool packed = IsUnpack(command);
            int quoted = 0;
            var source = ParentEntity;
            bool Reachable() => ParentEntity == source && actor.GetPart<InventoryPart>() == pack
                && (packed ? CarriedKit(actor, zone) : Standing(zone) && WorldResourceActions.Nearby(actor, source, zone));
            if (!Reachable()) return Block(actor, "invalid-context", "You cannot reach the trap now.");
            if (packed && (tx == null || command != PackedChoice(actor, zone, out quoted) || quoted == 0))
                return Block(actor, "changed-catch", "The catch or the room in your pack changed. Check the trap again.");''')
change('''                foreach (var group in catchList.GroupBy(species => species))''','''                var selected = packed ? catchList.Take(quoted) : catchList;
                foreach (var group in selected.GroupBy(species => species))''')
change('''                if (!Standing(zone) || actor.GetPart<InventoryPart>() != pack || !WorldResourceActions.Nearby(actor, ParentEntity, zone))
                    return Block(actor, "invalid-context", "You cannot reach the trap now.");''','''                if (!Reachable() || packed && (want != quoted || command != PackedChoice(actor, zone, out _)))
                    return Block(actor, "invalid-context", "Check the trap and the room in your pack again.");''')
change('''                if (!Standing(zone) || actor.GetPart<InventoryPart>() != pack || !WorldResourceActions.Nearby(actor, ParentEntity, zone)
                    || after.Anchor''','''                if (!Reachable() || after.Anchor''')
change('''                if (!StageCatch(actor, zone, now, after, tx)) return false;
                // Use a new list, so a late rollback still has the original catch.
                foreach (string species in landed) catchList.Remove(species);''','''                if (packed)
                {
                    var original = CaughtSpecies;
                    var timing = (LastTick, Progress, Capacity);
                    var kit = source.GetPart<PackableFixturePart>();
                    int placement = kit.PlacementSerial;
                    var remainder = catchList.Skip(want).ToArray();
                    tx.Do(null, () =>
                    {
                        if (source.GetPart<FishTrapPart>() == this && CaughtSpecies == catchList)
                        { Held = before.Held; CaughtSpecies = original; }
                    });
                    receipt.WatchChangedOwners(tx);
                    tx.BeforeCommit(() => Reachable() && source.GetPart<PackableFixturePart>() == kit
                        && kit.PlacementSerial == placement && timing == (LastTick, Progress, Capacity)
                        && Held == remainder.Length && CaughtSpecies == catchList && remainder.SequenceEqual(catchList)
                        && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
                }
                else if (!StageCatch(actor, zone, now, after, tx)) return false;
                // Use a new list, so a late rollback still has the original catch.
                foreach (string species in landed) catchList.Remove(species);''')
change('''                    string receipt = storage == null ? $"You lift the trap and take {catchNames}."''','''                    string receipt = packed ? $"You take {catchNames} from the packed trap."
                        : storage == null ? $"You lift the trap and take {catchNames}."''')
p.write_text(s)
