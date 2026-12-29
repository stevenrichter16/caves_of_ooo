from pathlib import Path
p=Path('Assets/Scripts/Gameplay/World/OilStrainingPart.cs');s=p.read_text()
a=s.index('        static bool OutputTemplate(')
b=s.index('            bool Field(',a)
s=s[:a]+'''        // Both creation and settlement validate the same lamp oil. Check the factory
        // before construction so a replacement Part cannot run a creation callback.
        // SaveSystem restores the ward-oil permission on older authored stock.
        static readonly (string Key, Type Type)[] OilParts =
        {
            ("Render", typeof(RenderPart)), ("Physics", typeof(PhysicsPart)),
            ("Examinable", typeof(ExaminablePart)), ("Stacker", typeof(StackerPart)),
            ("Commerce", typeof(CommercePart)), ("Reagent", typeof(ReagentPart)),
            ("TorchRefuel", typeof(TorchRefuelPart)), ("MaterialProcessInput", typeof(MaterialProcessInputPart))
        };
        static bool OutputTemplate(EntityFactory factory)
        {
            if (factory == null || !factory.Blueprints.TryGetValue(MaterialProcessInputPart.WardOilSource, out var bp)
                || bp?.Parts == null || bp.Parts.Count != OilParts.Length) return false;
            foreach (var (key, expected) in OilParts)
                if (!bp.Parts.TryGetValue(key, out var fields) || fields == null
                    || !factory.TryGetRegisteredPartType(key, out var registered) || registered != expected) return false;
            var use = bp.Parts["MaterialProcessInput"];
            if (use.Count != 1 || !use.TryGetValue(nameof(MaterialProcessInputPart.ProcessIds), out var ids)
                || ids != MaterialProcessInputPart.WardOilRecipeId) return false;
''' +s[b:]
a=s.index('        static bool Oil(Entity e)')
b=s.index('            &&e.HasTag("Item")',a)
s=s[:a]+'''        static bool Oil(Entity e) => e?.BlueprintName == MaterialProcessInputPart.WardOilSource
            && e.Parts.Count == OilParts.Length
            && OilParts.All(entry => e.Parts.Any(part => part != null && part.ParentEntity == e && part.GetType() == entry.Type))
            && e.GetPart<MaterialProcessInputPart>()?.ProcessIds == MaterialProcessInputPart.WardOilRecipeId
''' +s[b:]
p.write_text(s)
