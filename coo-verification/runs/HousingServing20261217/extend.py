from pathlib import Path
pt,bs,plan,details,ku,stock,groups,obj,icons=map(Path,(Path(__file__).parent/'owned').read_text().splitlines())
buf={}
def r(file,a,b):
    s=buf.get(file,file.read_text())
    assert a in s,(file,a)
    buf[file]=s.replace(a,b)
s=obj.read_text()
idx=s.index('      "Name": "TrailHutPlan"')
start=s.rindex('    {\n',0,idx)
end=s.index('\n    {\n      "Name":',idx)+1
block=s[start:end]
assert block.count('TrailHutPlan')==1 and len(block)<1800
r(obj, block,block+block.replace('TrailHutPlan','WorkroomPlan').replace('trail hut plan','workroom plan').replace('Plan only. Read it in your pack to see two layouts and check your parts. You can build without it.', 'A 5 by 5 workshop. Read the plan to check the parts. You can build without it.'))
icon='    {\n      "Blueprint": "TrailHutPlan",\n      "Frame": 282\n    },'
r(icons,icon,icon+'\n'+icon.replace('TrailHutPlan','WorkroomPlan'))
r(pt,'int otherWeight = reference.GetPart<InventoryPart>().GetCarriedWeight() - Units(reference, Panel)','int otherWeight = reference.GetPart<InventoryPart>().GetCarriedWeight() - Units(reference, Panel) - 22 * Units(reference, Bench)')
r(plan,'        internal static int WallCount', '''        static readonly string[] Workroom = { "##D##", "#ooo#", "#Boo#", "#oWo#", "#####" };
        string[] Layout => ParentEntity?.BlueprintName switch
        {
            "TrailHutPlan" => Hut,
            "WorkroomPlan" => Workroom,
            _ => null
        };

        internal bool Known => Layout != null;
        public string Dimensions => Known ? $"{Layout.Length} by {Layout.Length}" : "unknown";
        internal static int WallCount''')
r(plan,"('A', CampKinds.Awning, \"Shade awning\")","('A', CampKinds.Awning, \"Shade awning\"),\n            ('W', CampKinds.Bench, \"Camp bench\")")
r(plan,'            return true;','''            return def.Kind != CampKinds.Bench
                || (item.HasPart<ForgePart>() && !item.HasEffect<BrokenEffect>() && LooseStock.IsFree(item));''')
r(plan,'internal static IEnumerable<Requirement> Requirements','internal IEnumerable<Requirement> Requirements')
r(plan,'            var pack = viewer.GetPart<InventoryPart>();','''            var layout = Layout;
            if (layout == null) yield break;
            var pack = viewer.GetPart<InventoryPart>();''')
r(plan,'                var def = PackableFixtureRegistry.Get(kind);','''                int needed = layout.Sum(row => row.Count(c => c == mark));
                if (needed == 0) continue;
                var def = PackableFixtureRegistry.Get(kind);''')
r(plan,'Hut.Sum(row => row.Count(c => c == mark))','needed')
r(plan,'            var pack = viewer?.GetPart<InventoryPart>();','''            if (!Known) return "The parts list is incomplete.";
            var pack = viewer?.GetPart<InventoryPart>();''')
r(plan,'            guide.How.Add("Stand inside a clear 4 by 4 square.', '''            var layout = Layout;
            if (layout == null) return;
            guide.How.Add($"Stand inside a clear {Dimensions} square.''')
r(plan,'''            guide.How.Add("Keep the doorway clear.");
            guide.How.Add("\\n# wall   D door   B box   A awning   o floor");''','''            guide.How.Add(layout == Workroom
                ? "Keep the middle clear. An extra box beside the door can hold finished tools."
                : "Keep the doorway clear.");
            string fitting = layout == Workroom ? "W bench" : "A awning";
            guide.How.Add($"\\n# wall   D door   B box   {fitting}   o floor");''')
r(plan,'Hut.Length','layout.Length')
r(plan,'Hut[','layout[')
r(details,'for the 4 by 4 layouts.', 'for the " + plan.Dimensions + " layouts.')
r(ku,'internal Entity Drawing, Holder;', 'internal Entity Drawing, Holder;\n            internal ShelterPlanPart Plan;')
r(ku,'item?.HasPart<ShelterPlanPart>() == true','item?.GetPart<ShelterPlanPart>()?.Known == true')
r(ku,'sheet.GetPart<ShelterPlanPart>()?.ParentEntity == sheet','order.Plan?.Known == true && sheet.GetPart<ShelterPlanPart>() == order.Plan && order.Plan.ParentEntity == sheet')
r(ku,'Drawing = sheet, DrawingId', 'Drawing = sheet, Plan = sheet.GetPart<ShelterPlanPart>(),\n                DrawingId')
r(ku,'ShelterPlanPart.Requirements(PlayerEntity)','order.Plan.Requirements(PlayerEntity)')
r(ku,'            bool shortStock = false;', '            int shortages = 0, panelsShort = 0;')
r(ku,'                shortStock |= shortLine;', '''                if (shortLine)
                {
                    shortages++;
                    if (part.Blueprint == "TimberWallPanel") panelsShort = order.Want(part) - count;
                }''')
r(ku,'            string hint = shortStock ?', '''            bool shortStock = shortages > 0;
            string hint = shortages == 1 && panelsShort > 0
                ? $"Partial order. The shop needs {panelsShort} more wall panel{(panelsShort == 1 ? "" : "s")} to fill this order."
                : shortStock ?''')
r(stock,'"FieldSatchel", "TrailHutPlan",','"FieldSatchel", "TrailHutPlan", "WorkroomPlan",')
r(stock,'new[] { 1, 1, 1, 2, 1, 1, 1, 3, 1, 1, 1, 1, 1 }','new[] { 1, 1, 1, 2, 1, 1, 1, 3, 1, 1, 1, 1, 1, 1 }')
r(stock,'if (item.BlueprintName == "TrailHutPlan")','if (item.BlueprintName is "TrailHutPlan" or "WorkroomPlan")')
r(stock,'("HingedTimberDoor" or "CampBox" or "CampAwning")','("HingedTimberDoor" or "CampBox" or "CampAwning" or "CampBench")')
r(stock,'            if (item.BlueprintName == "CampAwning")','''            if (item.BlueprintName == "CampBench")
                return FreshFixture(item, CampKinds.Bench, 22, 120) && item.GetPart<ForgePart>()?.GetType() == typeof(ForgePart)
                    && !item.HasEffect<BrokenEffect>();
            if (item.BlueprintName == "CampAwning")''')
r(stock,'                int heldPanels = 0;','''                Entity suppliedBench = null;
                string benchKey = null;
                int heldPanels = 0, heldBenches = 0;
                int CountBenches() => pack.Objects.Count(i => i.BlueprintName == "CampBench" && OrderPieceKey(merchant, i) == benchKey);''')
r(stock,'pack.MaxWeight < 0 ? target :','pack.MaxWeight < 0 ? long.MaxValue :')
r(stock,'                        products.InsertRange(products.Count - newSpecials.Count, panels);','''                        products.InsertRange(products.Count - newSpecials.Count, panels);

                        // A workshop is optional. Never displace hut panels, staples or
                        // the heaviest rotating pair to make space for a bench.
                        if (room - panels.Count >= 22)
                        {
                            var bench = create("CampBench");
                            benchKey = OrderPieceKey(staging, bench);
                            if (benchKey == null) return false;
                            heldBenches = CountBenches();
                            if (heldBenches == 0)
                            {
                                suppliedBench = bench;
                                products.Insert(products.Count - newSpecials.Count, bench);
                                productKeys.Add(bench, benchKey); productCounts.Add(bench, 1); productIds.Add(bench, bench.ID);
                            }
                        }''')
r(stock,'                    || panelKey != null && CountPanels() != heldPanels','''                    || panelKey != null && CountPanels() != heldPanels
                    || benchKey != null && CountBenches() != heldBenches''')
r(stock,'                    && (panelKey == null || CountPanels() == heldPanels + panels.Count','''                    && (benchKey == null || CountBenches() == heldBenches + (suppliedBench == null ? 0 : 1))
                    && (suppliedBench == null || suppliedBench.ID == productIds[suppliedBench]
                        && OrderPieceKey(merchant, suppliedBench) == benchKey)
                    && (panelKey == null || CountPanels() == heldPanels + panels.Count''')
r(groups,'        static readonly FieldInfo[] ShadeFields', '''        static readonly FieldInfo[] BenchFields = typeof(ForgePart)
            .GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        static readonly FieldInfo[] ShadeFields''')
r(groups,'                { extra = true; extraFields = ShadeFields; }','''                { extra = true; extraFields = ShadeFields; }
                if (merchantExtras && item.BlueprintName == "CampBench" && type == typeof(ForgePart))
                { extra = true; extraFields = BenchFields; }''')
for p,s in buf.items(): p.write_text(s)
