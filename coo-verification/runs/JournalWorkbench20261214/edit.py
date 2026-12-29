from pathlib import Path
import json
def read(path):return Path(path).read_text()
def put(path,s):Path(path).write_text(s)
def replace(s,old,new):
 assert s.count(old)==1,old
 return s.replace(old,new)
p='Assets/Scripts/Gameplay/Storylets/GuidedLesson.cs';s=read(p).replace('using System.Collections.Generic;','using System.Collections.Generic;\nusing System.Linq;')
s=replace(s,'        const string TrackingKey','        public const string Workbench = "LearnBookToWorkbench";\n        const string TrackingKey')
s=s.replace('public readonly string Id, Subject, Title, Outcome;', 'public readonly string Id, Subject, Title, Outcome, Instructions;').replace('string outcome, Func<Entity, LessonStep> next)', 'string outcome, string instructions, Func<Entity, LessonStep> next)').replace('Outcome = outcome; Next','Outcome = outcome; Instructions = instructions; Next')
refs={
'SupperStep':'Get raw food, such as a hearthbulb or fresh perch. Stand beside a working oven or hot campfire. Select the food in your pack and choose Cook.',
'RestStep':'Use C on a campfire and choose Rest. If the tile is crowded, choose Everything here, then campfire. For your own fire, add salvaged timber and light it from a lit torch, nearby flame, or flint striker. A hearth needs enough fuel to last the rest.',
'PlantStep':'Carry a seed. For a seed that needs a bed, carry a wooden hoe and choose Till soil on open grass. Use C on the bed and choose the seed. When the crop ripens, gather it into your pack or harvest it onto the ground.',
'FishStep':'Borrow a cast net from the quartermaster in Tine, or weave one from two knotflax cord. Stand on dry ground beside strong fish rings. Use C on the water and choose Cast net. The shoal dives after a catch. Try another pond or return in a game day.',
'ForgeStep':'Bring a head or blade, a haft, and a binding to a working forge. Use C on it, pick one of each part, then choose Craft with selected items. A portable bench must be set down before use.',
'TradeStep':'Talk to a merchant. Choose Trade. Select an item on the buy or sell side, review the quantity and price, then confirm. You can also compose a barter deal.',
'FreightStep':'Bring fire clay or prepared lining clay to the Gleaners’ loading marker. Open the small lining clay box and choose Store from pack. Leave the packed box on the marker. Stand beside the porter and marker, choose Hire porter, and stay in the district until delivery.'}
for meth,v in refs.items():s=replace(s,', '+meth+')',', "'+v+'", '+meth+')')
s=replace(s,'", FreightStep)\n','", FreightStep),\n            new GuidedLesson(Workbench, "Crafting", "From book to workbench", "Learn a recipe and turn two pieces of salvaged timber into a wooden hoe.",\n                "Read the God Recipe Book in your pack. Carry two sound salvaged timber in one stack. Open Crafting, choose Recipes, then Tools & gear. Select wooden hoe and craft it. The hoe lets you till open grass for planting.", WorkbenchStep)\n')
i=s.index('        static LessonStep FishStep');j=s.index('        static LessonStep ForgeStep',i)
s=s[:i]+'''        internal static bool KnowsHoe(Entity actor) => actor?.GetPart<RecipeKnowledgePart>()?.Knows(PreparationRecipeService.WoodenHoeRecipe) == true;

        static LessonStep WorkbenchStep(Entity actor)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (!KnowsHoe(actor))
            {
                if (pack != null)
                    foreach (var carried in pack.Objects)
                        if (CarriedStorage.UsesCarriedContents(carried) && carried.GetPart<ContainerPart>().Contents
                            .Any(item => item.HasPart<RecipeBookPart>() && item.GetPart<RecipeBookPart>().TeachAll))
                            return new LessonStep("Take the recipe book out of " + InventoryPart.GetUnitDisplayName(carried) + ". Select the book in your pack and choose Read recipe book.");
                return new LessonStep("Open your pack (I). Select the God Recipe Book and choose Read recipe book to unlock the hoe recipe.");
            }
            if (pack != null && pack.Objects.Any(item => item.BlueprintName == "SalvagedTimber"
                && PreparationRecipeService.SoundTimberReady(item) && pack.CanConsumeOne(item) && item.GetPart<StackerPart>()?.StackCount >= 2))
                return new LessonStep("Open Crafting, then Recipes. Expand Tools & gear, select wooden hoe, and craft it.");
            return new LessonStep("Gather two sound salvaged timber in one stack. With a hatchet in your pack, use C on a fallen branch to salvage timber.");
        }

        static LessonStep FishStep(Entity actor)
        {
            var zone = actor?.SpatialZone;
            var nets = actor?.GetPart<InventoryPart>()?.Objects.Where(item => item.HasPart<CastNetPart>()).ToList();
            if (nets == null || nets.Count == 0)
            {
                var counter = Nearest<RentalDeskPart>(actor, e => e.BlueprintName == "Quartermaster" && zone.ZoneID == TineCompositionPlan.ZoneID);
                if (counter != null) return Approach(actor, counter, "Tine’s quartermaster", "Talk to the quartermaster. Choose Can I borrow a fishing net? and check the ink price.");
                return new LessonStep("Rent a cast net from the quartermaster by Tine’s lake (13, 7), or weave one from two knotflax cord in Crafting.");
            }
            var net = nets.Select(item => item.GetPart<CastNetPart>()).FirstOrDefault(part => part.Ready(actor, zone));
            if (net == null) return new LessonStep("You need a usable cast net in your pack. Repair a broken net or borrow one in Tine.");
            var here = zone?.GetEntityCell(actor);
            if (here != null)
            {
                var casts = new InventoryActionList();
                net.AddCastRows(actor, zone, casts);
                var ready = casts.Actions.FirstOrDefault(row => !row.IsDisabled);
                if (ready != null)
                {
                    var target = ready.TargetCells[0];
                    return new LessonStep("Cast from here. Use C on the marked water and choose " + ready.Display + ".", zone.GetCell(target.x, target.y));
                }
                var blocked = casts.Actions.FirstOrDefault();
                if (blocked != null) return new LessonStep(blocked.DisabledReason);
                var marks = new Dictionary<Cell,FishPond.Activity>();
                FishPond.FillShoreMarks(zone, here, WorldClock.CurrentTick, marks);
                var active = marks.Where(mark => mark.Value == FishPond.Activity.Active).OrderBy(mark => Range(here, mark.Key)).FirstOrDefault().Key;
                if (active != null) return new LessonStep("Find dry ground beside the marked fish rings. Cast while standing on the bank.", active);
            }
            return new LessonStep("Walk the freshwater shoreline and watch for strong fish rings. You can also try the duckboards at Tine’s lake.");
        }

'''+s[j:]
s=replace(s,'var forge=Nearest<ForgePart>(actor,e=>true);','var forge=Nearest<ForgePart>(actor, e => !PackableFixturePart.IsInertKit(e) && StationReadiness.Evaluate(e, actor.SpatialZone, "forge", out _));')
s=replace(s,'            return new LessonStep("Take the three parts to a tinker\'s forge.', '''            var unavailable = Nearest<ForgePart>(actor, e => true);
            if (unavailable != null)
            {
                foreach (var item in unavailable.Occupants.Where(e => e.HasPart<ForgePart>()))
                {
                    if (PackableFixturePart.IsInertKit(item)) return new LessonStep("Set down the portable bench to use it, or take the parts to Sill’s forge.", unavailable);
                    if (!StationReadiness.Evaluate(item, actor.SpatialZone, "forge", out string reason))
                        return new LessonStep(ForgePart.RigUnavailableReason(reason) + " You can also use Sill’s forge.", unavailable);
                }
            }
            return new LessonStep("Take the three parts to a tinker's forge.''')
s=replace(s,'Stoke a new fire with salvaged timber.', 'Bring salvaged timber and a lit torch, flint striker, or nearby flame to start your fire.')
s=replace(s,'and stoke it with timber.', 'and stoke it with timber and a flame or flint striker.')
s=replace(s,'if (row.IsDisabled) return new LessonStep(row.DisabledReason + " Examine the hearth for fuel and rest options.",fire);','''if (row.IsDisabled)
                        {
                            var stove = new InventoryActionList();
                            var source = item.GetPart<CampfirePart>();
                            CampfireWorkActions.AddActions(actor, source, zone, stove);
                            var stoke = stove.Actions.FirstOrDefault(option => option.Command == CampfireWorkActions.StokeCommand && !option.IsDisabled);
                            var light = stove.Actions.FirstOrDefault(option => option.Command == "RelightCookingFire" && !option.IsDisabled);
                            if (stoke != null || light != null)
                                return new LessonStep("Use C on the hearth and choose " + (stoke ?? light).Display + ".", fire);
                            if (!CampfireWorkActions.Hot(source))
                            {
                                bool hasFuel = item.GetPart<FuelPart>()?.FuelMass > 0 || CampfireWorkActions.TimberCarried(actor) > 0;
                                bool hasFlame = IgnitionSources.Find(actor, zone, item) != null;
                                if (!hasFuel || !hasFlame) return new LessonStep("Bring " + (!hasFuel && !hasFlame ? "salvaged timber and a flame" : !hasFuel ? "salvaged timber" : "a flame") + " to the hearth. A lit torch, flint striker, or nearby fire can light it.", fire);
                            }
                            return new LessonStep(row.DisabledReason, fire);
                        }''')
s=replace(s,'                Forge => cmd', '''                Workbench => (!KnowsHoe(actor) && cmd == RecipeBookPart.ReadCommand) || (KnowsHoe(actor) && row.RecipeId == PreparationRecipeService.WoodenHoeRecipe),
                Trade => cmd == "Chat" && target?.HasPart<TraderPart>() == true && !TradeSystem.TraderUnableToTrade(target, out _),
                Forge => cmd''').replace('Suggests(Entity actor, InventoryAction row)','Suggests(Entity actor, InventoryAction row, Entity target = null)')
put(p,s)
p='Assets/Scripts/Gameplay/Items/CastNetPart.cs';s=read(p).replace('        bool Ready(', '        internal bool Ready(')
a=s.index('                foreach (var (anchor, shore) in Schools');b=s.index('                return true;',a)
body=s[a:b];s=s[:a]+'                AddCastRows(actor, zone, rows);\n'+s[b:]
from textwrap import dedent,indent
a=s.index('        public override bool HandleEvent');s=s[:a]+'        internal void AddCastRows(Entity actor, Zone zone, InventoryActionList rows)\n        {\n'+indent(dedent(body),'            ')+'        }\n\n'+s[a:];put(p,s)
p='Assets/Scripts/Gameplay/Preparation/PreparationRecipePart.cs';s=read(p);s=replace(s,'            return PreparationActions.Transform(actor, input, zone, factory, tx, command, recipe.Units','            bool prepared = PreparationActions.Transform(actor, input, zone, factory, tx, command, recipe.Units');s=replace(s,' + MadeNote(factory, recipe.Output) + ".");',''' + MadeNote(factory, recipe.Output) + ".");
            if (prepared && id == WoodenHoeRecipe && GuidedLesson.KnowsHoe(actor))
                tx.AfterCommit(() => GuidedLesson.Accomplish(actor, GuidedLesson.Workbench));
            return prepared;''');put(p,s)
p='Assets/Resources/Content/Data/Storylets/GuidedLessons.json';data=json.loads(read(p));import copy
v=copy.deepcopy(data['Storylets'][0]);v['ID']='LearnBookToWorkbench';v['Quest']['Name']='From book to workbench';v['Quest']['Accomplishment']='You made a wooden hoe from a recipe you learned.';stage=v['Quest']['Stages'][0];stage['ID']='Make a wooden hoe';obj=stage['Objectives'][0];obj['Text']='Learn the wooden hoe recipe and craft one from two sound salvaged timber.';obj['Triggers'][0]['Value']=v['ID'];data['Storylets'].append(v);put(p,json.dumps(data,indent=2,ensure_ascii=False)+'\n')
