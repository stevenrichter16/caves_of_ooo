from pathlib import Path
import sys
pt,plan,meta,obj,ic,stock,catg,groups,ex,details=map(Path,sys.argv[1:])
def change(p,a,b):
 s=p.read_text();assert s.count(a)==1,(p,a)
 p.write_text(s.replace(a,b))
header='    {\n      "Name": "GodRecipeBook",'
change(obj,header,'''    {
      "Name": "TrailHutPlan",
      "Inherits": "PhysicalObject",
      "Parts": [
        {
          "Name": "Render",
          "Params": [
            { "Key": "DisplayName", "Value": "trail hut plan" },
            { "Key": "RenderString", "Value": "?" },
            { "Key": "ColorString", "Value": "&Y" },
            { "Key": "RenderLayer", "Value": "5" }
          ]
        },
        {
          "Name": "Physics",
          "Params": [
            { "Key": "Takeable", "Value": "true" },
            { "Key": "Weight", "Value": "0" }
          ]
        },
        { "Name": "Commerce", "Params": [{ "Key": "Value", "Value": "2" }] },
        { "Name": "ShelterPlan", "Params": [] },
        {
          "Name": "Examinable",
          "Params": [
            { "Key": "Description", "Value": "Plan only. Read it in your pack to see two layouts and check your parts. You can build without it." }
          ]
        }
      ],
      "Tags": [{ "Key": "Item", "Value": "" }]
    },
'''+header)
header='    {\n      "Blueprint": "SchematicHonedEdge",'
change(ic,header,'''    {
      "Blueprint": "TrailHutPlan",
      "Frame": 282
    },
'''+header)
change(stock,'"LampOil", "FieldSatchel" }','"LampOil", "FieldSatchel", "TrailHutPlan" }')
change(stock,'1, 1, 1, 2, 1, 1, 1, 3, 1 },','1, 1, 1, 2, 1, 1, 1, 3, 1, 1 },')
a='            if (item.BlueprintName == "FieldSatchel")'
change(stock,a,'''            if (item.BlueprintName == "TrailHutPlan")
                return item.GetPart<ShelterPlanPart>() != null && item.HasTag("Item") && item.HasPart<ExaminablePart>()
                    && !item.HasPart<StackerPart>() && item.GetPart<CommercePart>()?.Value == 2
                    && item.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 0 };
'''+a)
change(catg,'entity.HasPart<ReadableDocumentPart>() || entity.HasPart<SchematicPart>()','entity.HasPart<ReadableDocumentPart>() || entity.HasPart<ShelterPlanPart>() || entity.HasPart<SchematicPart>()')
change(groups,'typeof(PackableFixturePart), typeof(GasGrenadePart)','typeof(PackableFixturePart), typeof(GasGrenadePart), typeof(ShelterPlanPart)')
change(ex,'actions?.AddAction("Examine", RepairInstructions != null ? "read repair instructions" : "examine", "Examine", \'x\', 0);','''bool plan = ParentEntity?.HasPart<ShelterPlanPart>() == true;
                string label = RepairInstructions != null ? "read repair instructions" : plan ? "read plan" : "examine";
                actions?.AddAction("Examine", label, "Examine", 'x', plan ? 10 : 0);''')
t=details.read_text()
idx=t.index('        public static string Trade(')
t=t[:idx]+t[idx:].replace('return BaseItem(item) +','return description +',2)
i=t.index('            double perf = TradeSystem.GetTradePerformance(actor);',idx)
t=t[:i]+'''            string description = BaseItem(item);
            if (item.GetPart<ShelterPlanPart>() is { } plan) description += "\\n\\n" + plan.PackingList(actor);
'''+t[i:]
details.write_text(t)
