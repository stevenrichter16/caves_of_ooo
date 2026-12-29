from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/FishTrapPart.cs');s=p.read_text()
def replace(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
replace('''        string CatchLabel(Zone zone, Entity anchor, int count)''','''        static string CatchNames(IEnumerable<string> species) => string.Join(" and ", species.GroupBy(s => s)
            .Select(group => $"{group.Count()} {FishSpecies.NameOf(group.Key)}"));

        string CatchLabel(Zone zone, Entity anchor, int count)''')
replace('''"take " + CatchLabel(null, null, count)''','''"take " + CatchNames(CaughtSpecies.Take(count))''')
replace('''count < Held ? $"Only {count} fit. The rest stay in the trap." : "Move the catch into your pack. Keep the trap."''','''count < Held ? $"Room for {count} of {Held}. The rest stay in the trap." : "Move the catch into your pack. Keep the trap."''')
replace('''                    string catchNames = string.Join(" and ", landed.GroupBy(species => species)
                        .Select(group => $"{group.Count()} {FishSpecies.NameOf(group.Key)}"));''','''                    string catchNames = CatchNames(landed);''')
replace('''            bool Reachable() => ParentEntity == source && actor.GetPart<InventoryPart>() == pack
                && (packed ? CarriedKit(actor, zone) : Standing(zone) && WorldResourceActions.Nearby(actor, source, zone));''','''            var kit = source?.GetPart<PackableFixturePart>();
            var original = CaughtSpecies;
            var state = (source?.ID, actor.ID, kit?.PlacementSerial, LastTick, Progress, Capacity, Held);
            bool Reachable() => ParentEntity == source && actor.GetPart<InventoryPart>() == pack
                && (packed ? CarriedKit(actor, zone) && source.GetPart<PackableFixturePart>() == kit
                    && CaughtSpecies == original && (source.ID, actor.ID, kit?.PlacementSerial, LastTick, Progress, Capacity, Held) == state
                    : Standing(zone) && WorldResourceActions.Nearby(actor, source, zone));''')
replace('''                    if (fish == null) return Block(actor, "no-fish", "The trap holds nothing you can take.");''','''                    if (fish == null || fish.BlueprintName != group.Key) return Block(actor, "no-fish", "The trap holds nothing you can take.");''')
i=s.index('                if (packed)\n                {\n                    var original')
k=s.index('                var owner = ParentEntity;',i)
s=s[:i]+'''                if (packed)
                {
                    // Independent listeners can still change the catch. Validate
                    // the original list before debiting it at final settlement.
                    var remainder = catchList.Skip(want).ToList();
                    receipt.WatchChangedOwners(tx);
                    tx.BeforeCommit(() => Reachable() && original.SequenceEqual(catchList)
                        && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
                    tx.ApplyAtCommit(() => { CaughtSpecies = remainder; Held = remainder.Count; },
                        () => { CaughtSpecies = original; Held = before.Held; });
                }
                else
                {
                    if (!StageCatch(actor, zone, now, after, tx)) return false;
                    // Use a new list, so a late rollback still has the original catch.
                    foreach (string species in landed) catchList.Remove(species);
                    CaughtSpecies = catchList;
                    Held = catchList.Count;
                }
'''+s[k:]
replace('''                && trap.Parts.Count(p => p is PackableFixturePart) == 1''','''                && trap.Parts.Count(p => p is PackableFixturePart) == 1 && trap.Parts.Count(p => p is PhysicsPart) == 1
                && trap.Parts.OfType<InstallablePart>().All(p => p.State == InstallablePart.Loose)''')
replace('''            if (Held <= 0 || Held > Capacity || CaughtSpecies?.Count != Held''','''            if (Held <= 0 || Held > Capacity || Capacity > MaxHeld || CaughtSpecies?.Count != Held''')
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/FishTrapTests.cs');s=p.read_text().replace('staged = net.Held == 0 && Perch() == 1;', 'staged = net.Held == 1 && Perch() == 1; // Original debit waits for commitment.')
p.write_text(s)
