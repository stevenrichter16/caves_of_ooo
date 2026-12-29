from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/FairWeatherDryingPart.cs')
s=p.read_text().replace('in CardinalSteps)', 'in NearbySteps)').replace('''                    var choices = surface.GetPart<FairWeatherDryingPart>()?.Choices(actor, zone, item)''','''                    // A hearth can be reached diagonally or underfoot. Only
                    // cardinal neighbors can serve as a drying shelf or cover.
                    if (surface.GetPart<CampfirePart>() is CampfirePart fire
                        && CampfireWorkActions.DryingChoice(actor, fire, zone, item, true) is { } heat)
                        yield return heat;
                    if (Math.Abs(dx) + Math.Abs(dy) != 1) continue;
                    var choices = surface.GetPart<FairWeatherDryingPart>()?.Choices(actor, zone, item)''').replace('''CardinalSteps = { (0, -1), (1, 0), (0, 1), (-1, 0) };''','''NearbySteps =
            { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1), (0, 0) };''')
p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Settlements/CampfireWorkActions.cs')
s=p.read_text().replace('''&& wet.Moisture > 0 && !(gear''','''&& wet.Moisture > 0 && wet.Moisture <= 1 && wet.Duration != 0
            && !(gear''')
i=s.index('        static float DryingReduction')
j=s.index('\n',i)
s=s[:j]+'''

        // Both ends of the interaction use the same gear, heat and receipt.
        // Only the pack must discover a separate, visible object in the world.
        internal static RouteWorkMenu.Entry DryingChoice(Entity actor, CampfirePart fire, Zone zone,
            Entity gear, bool fromPack)
        {
            if (!WorkHeat(actor, fire, zone) || !Gear(actor, gear)) return null;
            var hearth = fire.ParentEntity;
            var cell = zone.GetEntityCell(hearth);
            var origin = zone.GetEntityCell(actor);
            var wet = gear.GetEffect<WetEffect>();
            var effects = gear.GetPart<StatusEffectsPart>();
            var sameGear = RouteWorkMenu.Identity(gear);
            var sameFire = RouteWorkMenu.Identity(hearth);
            var pack = actor.GetPart<InventoryPart>();
            int duration = wet.Duration;
            float before = wet.Moisture, removed = DryingReduction(before), after = before - removed;
            bool disclosed = WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell);
            bool Context() => sameGear() && sameFire() && fire.ParentEntity == hearth
                && WorkHeat(actor, fire, zone) && zone.GetEntityCell(hearth) == cell && zone.GetEntityCell(actor) == origin
                && (!(fromPack || disclosed) || WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell))
                && actor.GetPart<InventoryPart>() == pack && WorldResourceActions.Carried(actor, gear)
                && !(gear.GetEffect<FrozenEffect>()?.Cold > 0);
            bool SameWet() => gear.GetEffect<WetEffect>() == wet && wet.Owner == gear && wet.Duration == duration;
            string direction = origin == cell ? "here" : SoundingRodPart.Bearing(cell.X - origin.X, cell.Y - origin.Y);
            return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = cell, Claims = new[] { fromPack ? hearth : gear },
                Key = fromPack ? FairWeatherDryingPart.PackPrefix + "heat|" + Uri.EscapeDataString(hearth.ID)
                    : DryPrefix + Uri.EscapeDataString(gear.ID),
                Label = "dry " + (fromPack ? "by " + hearth.GetDisplayName() + " " + direction : gear.GetDisplayName())
                    + $" ({Math.Round(before * 100)}% to {Math.Round(after * 100)}%)",
                Hint = "One action. The item stays in your pack.",
                Before = () => Context() && SameWet() && wet.Moisture == before,
                After = () => Context() && (after == 0 ? !gear.HasEffect<WetEffect>() : SameWet() && wet.Moisture == after),
                Apply = tx =>
                {
                    string cause = wet.LastRemovalCause;
                    int index = 0;
                    while (index < effects.EffectCount && effects.GetAllEffects()[index] != wet) index++;
                    tx.Do(null, () =>
                    {
                        if (gear.GetPart<StatusEffectsPart>() != effects || effects.ParentEntity != gear) return;
                        var current = gear.GetEffect<WetEffect>();
                        // A partial dry never removes an effect. Leave a later
                        // replacement alone. A full dry can trigger fresh exposure
                        // on removal, in which case the two amounts must merge.
                        if (current == wet || (after == 0 && current != null))
                            current.Moisture = Math.Min(1f, current.Moisture + removed);
                        else if (after == 0)
                        {
                            wet.Moisture = before;
                            effects.RestoreRemovedEffectForInventoryUndo(wet, index);
                        }
                        if (after == 0) wet.LastRemovalCause = cause;
                    });
                    wet.Moisture = after;
                    return after != 0 || effects.RemoveEffect(wet);
                },
                Publish = () => MessageLog.Add("You dry " + gear.GetDisplayName() + " beside the heat.")
            };
        }
''' +s[j:]
a=s.index('                    if (!Gear(actor, gear)) return WorldResourceActions.Reject')
b=s.index('\n                }',a)
s=s[:a]+'''                    var choice = DryingChoice(actor, fire, zone, gear, false);
                    if (choice == null || !choice.Before())
                        return WorldResourceActions.Reject(actor, gear, command, "heat_or_dryable_gear_unavailable");
                    if (!tx.TryClaim(gear, actor, command) || !choice.Apply(tx) || !choice.After()) return false;
                    tx.BeforeCommit(choice.After);
                    tx.AfterCommit(choice.Publish);'''+s[b:]
p.write_text(s)
