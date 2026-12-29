from pathlib import Path
def change(file,a,b,count=1):
 p=Path('Assets/Scripts/Gameplay/Preparation')/(file+'.cs')
 s=p.read_text();assert s.count(a)==count,(a,s.count(a));p.write_text(s.replace(a,b))
p='MaterialProcessPlan'
s='MaterialProcessService'
b='CampBoxWork'
change(p,'        internal int StoredScreeningWeight', '''        // A single finished tool occupies one slot. Compute space after
        // payment, including every completely spent secondary stack.
        internal int StoredToolWeight { get; } = -1;
        internal string StockName { get; }
        internal bool RoomForTool(bool inBox)
        {
            if (!inBox) return pack.MaxWeight < 0 || (long)pack.GetCarriedWeight() + StoredToolWeight <= pack.MaxWeight;
            int freed = (count == Definition.InputCount ? 1 : 0)
                + ExtraInputs.Sum(i => i.Takes.Count(t => t.OriginalCount == t.Units));
            return Stock.Container.MaxItems < 0 || Stock.Container.Contents.Count - freed < Stock.Container.MaxItems;
        }

        internal bool ToolStockAccessible(CavesOfOoo.Core.Inventory.InventoryTransaction tx = null)
            => Stock.Current() && StockName == StorageLabels.WithMark(Stock.Box, InventoryPart.GetUnitDisplayName(Stock.Box))
                && WorldResourceActions.DisclosedGroundOccupant(Stock.Box, Zone, Zone.GetEntityCell(Stock.Box))
                && !Stock.Box.HasPart<RentalPart>() && !Stock.Box.HasTag("Rentable")
                && !LocalPorterReservationPart.Blocks(Stock.Box) && Stock.Available(Source, tx)
                && ExtraInputs.All(i => i.Takes.All(t => Stock.Available(t.Owner, tx)));

        internal int StoredScreeningWeight''')
change(p,'            actorCell=zone.GetEntityCell(actor); stationCell=zone.GetEntityCell(station);','''            actorCell=zone.GetEntityCell(actor); stationCell=zone.GetEntityCell(station);
            if (stock != null && definition.WorkKind == "ForgeCold" && definition.OutputBlueprints.Count == 1
                && definition.OutputCounts[0] == 1 && factory.Blueprints.TryGetValue(definition.OutputBlueprints[0], out var output)
                && !output.Parts.ContainsKey("Stacker"))
            {
                StoredToolWeight = SiftableStockPart.Weight(factory, definition.OutputBlueprints[0]);
                StockName = StorageLabels.WithMark(stock.Box, InventoryPart.GetUnitDisplayName(stock.Box));
            }''')
change(s,'            internal readonly bool KeepGritInStock;','''            internal readonly bool KeepGritInStock;
            internal readonly bool StoreTool;''')
change(s,'MaterialProcessTemplate retainedChaff, Cell gritGround, bool keepGritInStock)','MaterialProcessTemplate retainedChaff, Cell gritGround, bool keepGritInStock, bool storeTool)')
change(s,'                KeepGritInStock=keepGritInStock;','''                KeepGritInStock=keepGritInStock;
                StoreTool=storeTool;''')
change(s, 'internal bool Current()=>Plan.Current() && Plan.RoomForStoredScreening(KeepGritInStock)', '''internal bool Current()=>Plan.Current() && Plan.RoomForStoredScreening(KeepGritInStock)
                && (Plan.StoredToolWeight < 0 || Plan.RoomForTool(StoreTool))''')
change(s,'Cell gritGround = null, bool keepGritInStock = false)','Cell gritGround = null, bool keepGritInStock = false, bool storeTool = false)',2)
change(s,'=> TryQuote(plan, out _, gritGround, keepGritInStock);','=> TryQuote(plan, out _, gritGround, keepGritInStock, storeTool);')
change(s,'            if(plan==null || !plan.Current() || !plan.RoomForStoredScreening(keepGritInStock)','''            if(plan==null || !plan.Current() || !plan.RoomForStoredScreening(keepGritInStock)
                || storeTool && plan.StoredToolWeight < 0
                || plan.StoredToolWeight >= 0 && (!plan.ToolStockAccessible() || !plan.RoomForTool(storeTool))''')
change(s,'new Quote(plan, source, state, outputs, chaff, gritGround, keepGritInStock);','new Quote(plan, source, state, outputs, chaff, gritGround, keepGritInStock, storeTool);')
change(s, '            var sourceTemplate=quote.SourceTemplate;var sourceState=quote.SourceState;', '''            bool Accessible() => plan.StoredToolWeight < 0 || plan.ToolStockAccessible(tx);
            if (!Accessible()) return Refuse();
            var sourceTemplate=quote.SourceTemplate;var sourceState=quote.SourceState;''')
change(s,'            if(!quote.Current())return Refuse();\n            var templates=', '            if(!quote.Current() || !Accessible())return Refuse();\n            var templates=')
change(s,'            var packProducts = products.Where(product => product != groundedGrit && product != stockGrit).ToArray();\n            var residents=pack.Objects.Where(o=>result.OutputBlueprints.Contains(o.BlueprintName)', '''            var storedTool = quote.StoreTool ? products.Single() : null;
            var packProducts = products.Where(product => product != groundedGrit && product != stockGrit && product != storedTool).ToArray();
            var residents=pack.Objects.Where(o=>storedTool == null && result.OutputBlueprints.Contains(o.BlueprintName)''')
change(s, '                if(!plan.ContextCurrent() || !sourceState.Matches()', '''                if (!Accessible()) return false;
                if (storedTool != null && (!Loose(storedTool) || storedTool.HasPart<StackerPart>()
                    || MaterialProcessStock.ListedInGroundedContainer(zone, storedTool)
                    || !plan.Stock.Available(storedTool, tx))) return false;
                if(!plan.ContextCurrent() || !sourceState.Matches()''')
change(s, '            string message = $"You pack {output}.";','''            string message = $"You pack {output}.";
            if (storedTool != null)
            {
                // No transient pack admission. Wait until after the station,
                // payment and event checks before exposing this exact tool.
                var box = plan.Stock.Container;
                bool placed = false;
                tx.ApplyAtCommit(() =>
                {
                    if (!Final() || !(placed = box.AddExactItem(storedTool)) || !plan.Stock.Contains(storedTool))
                        throw new InvalidOperationException("The camp box can no longer hold the finished tool.");
                }, () => { if (placed) Detach(storedTool); });
                message = $"You leave {output} in the {plan.StockName}.";
            }''')
change(b,'                        AddChoice(plan, false);','''                        if (plan.StoredToolWeight >= 0)
                        {
                            if (plan.ToolStockAccessible()) AddToolChoice(plan);
                            continue;
                        }
                        AddChoice(plan, false);''')
change(b, '                    void AddChoice(MaterialProcessPlan plan, bool keepGrit)', '''                    void AddToolChoice(MaterialProcessPlan plan)
                    {
                        var actions = e.GetParameter<InventoryActionList>("Actions");
                        if (actions == null) return;
                        var definition = plan.Definition;
                        string name = definition.ActionText;
                        string ingredients = definition.InputCount + " " + Label(factory, definition.SourceBlueprint)
                            + string.Concat(definition.AdditionalInputBlueprints.Select((bp, i) => " + " + definition.AdditionalInputCounts[i] + " " + Label(factory, bp)));
                        string supplies = $"One turn. Use {ingredients} from the {plan.StockName}. ";
                        var choices = new InventoryActionList();
                        InventoryAction Option(bool store)
                        {
                            int weight = plan.StoredToolWeight;
                            if (!plan.RoomForTool(store))
                                return choices.AddDisabled("box-work", name, store ? "box-tool-full" : "tool-pack-full",
                                    store ? $"Make one free slot in the {plan.StockName} or choose Pack."
                                        : $"The tool weighs {weight} lb. Free space in your pack or choose Camp box.", '\\0', 19);
                            var token = Token(plan, false, store);
                            if (token == null) return null;
                            string destination = store ? $"Leave the finished tool in the {plan.StockName}."
                                : $"Put the tool in your pack (+{weight} lb).";
                            return choices.AddActionWithHint("box-work", name, Prefix + token,
                                supplies + destination, '\\0', 19, false, ActionTime.OneAction);
                        }
                        var pack = Option(false);
                        var leave = Option(true);
                        if (pack == null || leave == null) return;
                        // Keep Pack first when possible. A full pack still gets
                        // an explicit, visible destination before confirmation.
                        var options = new[] { ("Pack", pack), ("Camp box", leave) };
                        if (pack.IsDisabled && !leave.IsDisabled) Array.Reverse(options);
                        actions.Actions.Add(options[0].Item2.WithWorldMenuOptions(name, options));
                    }

                    string Token(MaterialProcessPlan plan, bool keepGrit, bool storeTool)
                    {
                        // Reopening Details retains a live choice, never a different destination.
                        var retained = menu.Quotes.FirstOrDefault(p => p.Value.Plan.Actor == actor && p.Value.Plan.Zone == zone
                            && p.Value.Plan.Stock?.Box == box && p.Value.Plan.Source == input
                            && p.Value.KeepGritInStock == keepGrit && p.Value.StoreTool == storeTool
                            && p.Value.Plan.SameDefinition(plan) && p.Value.Current()
                            && (plan.StoredToolWeight < 0 || p.Value.Plan.ToolStockAccessible()));
                        var quote = retained.Value ?? MaterialProcessService.TryQuote(plan, keepGritInStock: keepGrit, storeTool: storeTool);
                        if (quote == null) return null;
                        string token = retained.Key ?? Guid.NewGuid().ToString("N");
                        offered[token] = quote;
                        return token;
                    }

                    void AddChoice(MaterialProcessPlan plan, bool keepGrit)''')
p=Path('Assets/Scripts/Gameplay/Preparation/CampBoxWork.cs')
t=p.read_text();i=t.index('                        // F1 regathers');j=t.index('                        string outputs',i)
p.write_text(t[:i]+'''                        string token = Token(plan, keepGrit, false);
                        if (token == null) return;
'''+t[j:])
