using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Core.Anatomy;

namespace CavesOfOoo.Core
{
    /// <summary>Explicit physical capabilities for cutting particular kinds of stock.</summary>
    public sealed class CuttingToolPart : Part, IDescribeUse, IInventoryActionReceiptOwner
    {
        public override string Name => "CuttingTool";
        public bool FlexibleStock = true;
        public bool WoodStock;
        public int Order => 35;

        const string TimberKey = "CutTimber";
        const string BarrierKey = "CutBarrier";
        internal static bool WoodCommand(string command) => command?.StartsWith(TimberKey + "|", StringComparison.Ordinal) == true
            || command?.StartsWith(BarrierKey + "|", StringComparison.Ordinal) == true;

        public bool OwnsInventoryReceipt(string command) => WoodCommand(command) || ScraperPart.IsBladeCommand(command);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == WorldInteractionSystem.WorldCellActionsEvent)
                ScraperPart.AddBladeRows(ParentEntity, e);
            if (e.ID == "InventoryAction" && ScraperPart.IsBladeCommand(e.GetStringParameter("Command"))
                && ScraperPart.WorkWithBlade(ParentEntity, e))
            {
                e.Handled = true;
                return false;
            }
            return !WoodStock || HandleWood(this, e);
        }

        // A fitted extraction head and a hatchet offer the same wood actions,
        // each with the receipt belonging to the exact provider on that item.
        internal static bool HandleWood(Part provider, GameEvent e)
        {
            var tool = provider.ParentEntity;
            if (e.ID == "GetInventoryActions"
                && (e.GetParameter<Cell>("WorldToolCell") is not Cell cell || cell.Objects.Any(Barrier)))
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = actor?.SpatialZone;
                if (tool != null && RouteWorkMenu.ActorReady(actor, zone))
                    RouteWorkMenu.Rows(tool, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                        TimberChoices(actor, zone, tool).Concat(BarrierChoices(actor, zone, tool)), true, packSource: provider);
            }
            if (e.ID == "InventoryAction" && WoodCommand(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(tool, e, provider))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }

        // A thicket is a solid wall of plants or a woody hedge. A tree is
        // timber stock, and a solid mushroom is neither of those things.
        static bool Barrier(Entity target)
        {
            var material = target?.GetPart<MaterialPart>();
            return material?.MaterialID == "Plant" && target.HasTag("Vegetation")
                && (target.HasTag("Wall") || material.HasMaterialTag("Wood"))
                && target.GetPart<PhysicsPart>() is { Solid: true, Takeable: false }
                && target.GetPart<DestructiblePart>() is { Indestructible: false, Gone: false, HP: > 0 }
                && !target.HasTag("Creature") && !target.HasPart<SpatialFootprintPart>()
                && !target.HasPart<CropPart>() && !target.HasPart<HarvestablePart>() && !target.HasPart<ContainerPart>();
        }

        static IEnumerable<RouteWorkMenu.Entry> BarrierChoices(Entity actor, Zone zone, Entity tool)
        {
            var origin = zone.GetEntityCell(actor);
            if (origin == null || tool.HasEffect<FrozenEffect>() || RepairablePart.BlocksFunction(tool)) yield break;
            for (int y = origin.Y - 1; y <= origin.Y + 1; y++)
            for (int x = origin.X - 1; x <= origin.X + 1; x++)
            {
                var cell = zone.GetCell(x, y);
                if (cell == origin || !RouteWorkMenu.Visible(cell)) continue;
                foreach (var target in cell.Objects)
                {
                    if (!Barrier(target) || !WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)) continue;
                    var selected = MaterialCuttingWorkReceipt.ForTool(actor, target, tool, zone, woodStock: true);
                    if (selected == null) continue;
                    var sameTarget = RouteWorkMenu.Identity(target);
                    var structure = target.GetPart<DestructiblePart>();
                    int hp = structure.HP, max = structure.MaxHP, hardness = structure.Hardness;
                    string name = target.GetDisplayName(), bearing = SoundingRodPart.Bearing(x - origin.X, y - origin.Y);
                    yield return new RouteWorkMenu.Entry
                    {
                        Actor = actor, Zone = zone, Cell = cell, WorldTarget = target, Key = BarrierKey, Claims = new[] { target },
                        Label = $"Cut back {name} {bearing} ({hp}/{max})", Hint = "One chop. No timber.",
                        Before = () => RouteWorkMenu.ActorReady(actor, zone) && zone.GetEntityCell(actor) == origin
                            && selected.Current() && !tool.HasEffect<FrozenEffect>() && !RepairablePart.BlocksFunction(tool)
                            && sameTarget() && Barrier(target) && WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)
                            && structure.HP == hp && structure.MaxHP == max && structure.Hardness == hardness
                            && target.GetDisplayName() == name,
                        Resolve = () =>
                        {
                            var cut = new Damage(10);
                            cut.AddAttribute("Slashing");
                            DestructionSystem.RouteDamage(target, cut, actor, zone, narrateStrike: false);
                            if (!structure.Gone && actor.HasTag("Player"))
                                MessageLog.Add(structure.HP > 0 && structure.HP < hp
                                    ? $"You cut back the {name}. {structure.HP}/{max} remains."
                                    : $"The {name} resists the cut.");
                        }
                    };
                }
            }
        }

        // The guide and the pack see the same stock. Prefer ordinary wood to
        // destroying storage or a workshop, without choosing for the player.
        static IEnumerable<(Entity Target, HarvestablePart Stock, Cell Cell, string Bearing, string Action, int Cost)>
            NearbyTimber(Entity actor, Zone zone)
        {
            var origin = zone?.GetEntityCell(actor);
            if (origin == null) yield break;
            for (int y = origin.Y - 1; y <= origin.Y + 1; y++)
            for (int x = origin.X - 1; x <= origin.X + 1; x++)
            {
                var cell = zone.GetCell(x, y);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var target in cell.Objects)
                {
                    if (target?.GetPart<HarvestablePart>() is not HarvestablePart stock
                        || !WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)
                        || stock.TimberActionFor(actor, zone) is not string action) continue;
                    string bearing = cell == origin ? "underfoot" : SoundingRodPart.Bearing(x - origin.X, y - origin.Y);
                    int cost = FieldWorkRigRules.IsRig(target) ? 2 : target.HasPart<ContainerPart>() ? 1 : 0;
                    yield return (target, stock, cell, bearing, action, cost);
                }
            }
        }

        static string TimberGuide(Entity actor, Zone zone)
        {
            var best = NearbyTimber(actor, zone).OrderBy(row => row.Cost).FirstOrDefault();
            if (best.Target == null) return null;
            string where = best.Bearing == "underfoot" ? best.Bearing : "to the " + best.Bearing;
            return $"Press C and select the {best.Target.GetDisplayName()} {where}.\nChoose \"{best.Action}\"."
                + (best.Stock.TimberWarning is string warning ? "\n" + warning : "");
        }

        static IEnumerable<RouteWorkMenu.Entry> TimberChoices(Entity actor, Zone zone, Entity tool)
        {
            var origin = zone.GetEntityCell(actor);
            foreach (var (target, stock, cell, bearing, action, cost) in NearbyTimber(actor, zone).OrderBy(row => row.Cost))
            {
                // Only promise a quantity where the stock guarantees it.
                if (stock.YieldMin != stock.YieldMax || stock.YieldChance != 100) continue;
                var selected = MaterialCuttingWorkReceipt.ForTool(actor, target, tool, zone, woodStock: true);
                if (selected == null) continue;
                int count = stock.YieldMin;
                string name = target.GetDisplayName(), id = target.ID;
                var storage = target.GetPart<ContainerPart>();
                bool workshop = FieldWorkRigRules.IsRig(target);
                string verb = workshop || action.StartsWith("dismantle", StringComparison.OrdinalIgnoreCase) ? "Dismantle" : "Cut";
                bool Current() => RouteWorkMenu.ActorReady(actor, zone) && zone.GetEntityCell(actor) == origin
                    && RouteWorkMenu.Visible(cell) && selected.Current() && target.ID == id && stock.ParentEntity == target
                    && target.GetPart<HarvestablePart>() == stock && target.GetPart<ContainerPart>() == storage
                    && stock.YieldBlueprint == "SalvagedTimber" && stock.YieldMin == count && stock.YieldMax == count && stock.YieldChance == 100;
                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = cell, Key = TimberKey, Claims = new[] { target },
                    Label = $"{verb} {name} {bearing} ({count} timber)",
                    Hint = stock.TimberWarning is string warning ? warning
                        : workshop ? "You lose workshop access here. Dismantling cannot be undone."
                        : "One turn. Excess timber stays on the ground.",
                    Before = () => Current() && WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)
                        && target.GetDisplayName() == name && FieldWorkRigRules.IsRig(target) == workshop
                        && stock.TimberActionFor(actor, zone) == action,
                    Apply = tx => stock.DoHarvest(actor, zone, tx, selectedTool: tool),
                    After = () => Current() && stock.Harvested
                        && (stock.RetainsFixedSource ? zone.GetEntityCell(target) == cell : target.SpatialZone == null)
                };
            }
        }

        /// <summary>Describe existing material-side work without gathering a
        /// material menu, replacing quote tokens or creating example entities.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            var owner = ParentEntity;
            if (owner == null || owner.GetPart<CuttingToolPart>() != this) return;
            if ((!FlexibleStock && !WoodStock) || owner.Parts.Count(p => p is CuttingToolPart) != 1)
            {
                guide.How.Add("Flexible-stock cutting is unavailable for this tool.");
                guide.WhyNot = "this tool's cutting capability is unavailable";
                return;
            }
            const string keepTool = "Keep one sound tool carried or equipped. ";
            if (WoodStock)
            {
                bool carried = UseGuides.CarriedBy(context.Viewer, owner);
                if (carried && MaterialCuttingWorkReceipt.CanSeparateWoodTool(context.Viewer, owner, context.Zone))
                    guide.WhyNot = MaterialCuttingWorkReceipt.SeparateWoodTool;
                bool ready = carried && MaterialCuttingWorkReceipt.Usable(context.Viewer, owner, context.Zone, woodStock: true);
                string nearby = ready ? TimberGuide(context.Viewer, context.Zone) : null;
                var barrier = ready ? BarrierChoices(context.Viewer, context.Zone, owner).FirstOrDefault() : null;
                if (barrier != null) guide.How.Add($"Choose \"{barrier.Label}\" here or press C toward the barrier.");
                else guide.How.Add("Cut back vine walls and hedges one chop at a time. They yield no timber.");
                if (nearby != null || barrier == null) guide.How.Add(nearby ?? "Press C toward a tree or hollow log and choose Chop for timber.");
                (nearby == null ? guide.Choices : guide.Notes).Add("Cut living or dead trees, hollow logs or a dry, exposed fallen branch. "
                    + "Pallets, fallen frames and field work rigs also yield timber.");
                guide.Notes.Add("In your pack, shape plain timber or take gear apart for timber.");
                guide.Limits.Add("One action. The hatchet can stay in your pack.");
                if (!FlexibleStock)
                {
                    if (!ready) guide.WhyNot = !carried ? UseGuides.PickUpFirst : "this exact tool must be sound and usable as one item";
                    else if (nearby == null && barrier == null) guide.WhyNot = "stand beside wood you can cut";
                    return;
                }
            }
            guide.How.Add((WoodStock ? "" : keepTool) + "In your pack, choose the prepared material, then its cutting action.");
            guide.How.Add("Use C on natural brine, acid or mire to skim loose crust. You can stand beside the pool or in it.");
            guide.How.Add("Use C on a frost vent or ice sheet underfoot or beside you. Choose Shave for one rime flake.");
            guide.Needs.Add("compatible prepared stock and the exact extra inputs shown in the material's preview");
            guide.Limits.Add("Each preparation spends its materials and one action; the tool is kept. The material preview states the output and discarded trimming. Flexible workshop stock and purchased components remain useful alternatives.");
            var factory = ForgePart.Factory;
            bool catalogue = factory != null && MaterialProcessRegistry.ValidateForWork(factory, "HandCutting").Count == 0;
            if (catalogue)
            {
                string Label(string blueprint) => factory.Blueprints[blueprint].Parts.TryGetValue("Render", out var p)
                    && p.TryGetValue("DisplayName", out var label) ? label : blueprint;
                var examples = MaterialProcessRegistry.ForWorkKind("HandCutting").OrderBy(d=>d.Mode=="Reclaim"?1:0).Take(3).Select(d =>
                {
                    var inputs = new[] { d.InputCount + " " + Label(d.SourceBlueprint) }
                        .Concat(d.AdditionalInputBlueprints.Select((bp, i) => d.AdditionalInputCounts[i] + " " + Label(bp)));
                    var outputs = d.OutputBlueprints.Select((bp, i) => d.OutputCounts[i] + " " + Label(bp));
                    return string.Join(" + ", inputs) + " -> " + string.Join(" + ", outputs);
                }).ToArray();
                if (examples.Length > 0) guide.How.Add("\nExamples:\n" + string.Join("\n", examples));
                else catalogue = false;
            }
            guide.WhyNot = !UseGuides.CarriedBy(context.Viewer, owner) ? UseGuides.PickUpFirst
                : !MaterialCuttingWorkReceipt.Usable(context.Viewer, owner, context.Zone) ? "this exact tool is unavailable for cutting; it must be sound, owned and usable as one item"
                : WoodStock && !catalogue ? "choose the cutting action on a dry, exposed fallen branch"
                : !catalogue ? "the preparation catalogue is unavailable right now"
                : "choose a prepared material in your pack to see its cutting actions and exact requirements";
        }
        internal const string DefinitionSeen="CuttingToolDefinitionSeen";
        public override void Initialize(){if(ParentEntity!=null)ParentEntity.IntProperties[DefinitionSeen]=1;}
        internal static void UpgradeLoadedDefinition(Entity item,CavesOfOoo.Data.EntityFactory factory)
        {
            if(item==null || item.IntProperties.ContainsKey(DefinitionSeen) || item.Parts.Any(p=>p is CuttingToolPart)
                || factory?.Blueprints==null || item.BlueprintName==null || !factory.Blueprints.TryGetValue(item.BlueprintName,out var blueprint)
                || blueprint?.Parts==null || !blueprint.Parts.TryGetValue("CuttingTool",out var values) || values==null
                || !values.TryGetValue(nameof(FlexibleStock),out var flexibleText) || !bool.TryParse(flexibleText,out bool flexible))return;
            bool wood = false;
            if (values.TryGetValue(nameof(WoodStock), out var woodText) && !bool.TryParse(woodText, out wood)) return;
            if (!flexible && !wood) return;
            // A post-parse, explicit definition upgrade only. Never replay creation,
            // restore removed instance Parts, change damage, or populate inventory.
            item.AddPart(new CuttingToolPart { FlexibleStock = flexible, WoodStock = wood });
        }
        // Generic structural splitting cannot copy private effect state. Refuse
        // these instances rather than laundering a broken tool into a fresh one.
        internal static bool CanSplitInstance(Entity item)
        {
            if(item==null)return false;
            var parts=item.Parts.OfType<CuttingToolPart>().ToArray();
            if(parts.Length==0 && !item.IntProperties.ContainsKey(DefinitionSeen))return true;
            return parts.Length<=1 && parts.All(p=>p.ParentEntity==item)
                && item.Parts.OfType<StatusEffectsPart>().All(p=>p.ParentEntity==item && p.EffectCount==0);
        }
        internal static bool CompatibleStackState(Entity a,Entity b)
        {
            if(a==null || b==null)return false;
            var left=a.Parts.OfType<CuttingToolPart>().ToArray();var right=b.Parts.OfType<CuttingToolPart>().ToArray();
            bool seenA=a.IntProperties.TryGetValue(DefinitionSeen,out int markA),seenB=b.IntProperties.TryGetValue(DefinitionSeen,out int markB);
            if(left.Length==0 && right.Length==0 && !seenA && !seenB)return true;
            return left.Length<=1 && right.Length<=1 && left.Length==right.Length && left.All(p=>p.ParentEntity==a) && right.All(p=>p.ParentEntity==b)
                && (left.Length==0 || left[0].FlexibleStock==right[0].FlexibleStock && left[0].WoodStock==right[0].WoodStock)
                && seenA==seenB && markA==markB
                && (a.GetPart<StatusEffectsPart>()?.EffectCount??0)==0 && (b.GetPart<StatusEffectsPart>()?.EffectCount??0)==0;
        }
    }

    /// <summary>One exact accessible tool, not a consumable or a workshop location.
    /// A cancelled process does not undo independent effects on the tool.</summary>
    internal sealed class MaterialCuttingWorkReceipt : IMaterialWorkReceipt
    {
        internal readonly Entity Tool;
        Entity IMaterialWorkReceipt.Tool=>Tool;
        bool IMaterialWorkReceipt.Current()=>Current();
        bool IMaterialWorkReceipt.Begin(InventoryTransaction transaction,string command)=>Begin(transaction,command);
        readonly Entity actor,source;
        readonly Zone zone;
        readonly InventoryPart pack;
        readonly PhysicsPart physics;
        readonly CuttingToolPart capability;
        readonly WeaponAssemblyPart assembly;
        readonly string head, haft, binding;
        readonly Part[] parts;
        readonly BodyPart[] slots;
        readonly string[] keys;
        readonly string id,blueprint;
        readonly bool held;
        readonly bool woodStock;
        readonly int weight;
        MaterialCuttingWorkReceipt(Entity actor,Entity source,Entity tool,Zone zone,bool woodStock)
        {
            this.actor=actor;this.source=source;Tool=tool;this.zone=zone;this.woodStock=woodStock;pack=actor.GetPart<InventoryPart>();
            physics=tool.GetPart<PhysicsPart>();capability=tool.GetPart<CuttingToolPart>();parts=tool.Parts.ToArray();
            id=tool.ID;blueprint=tool.BlueprintName;held=physics.Equipped==actor;weight=physics.Weight;
            slots=Slots(actor,tool);keys=Keys(pack,tool);
            assembly = tool.GetPart<WeaponAssemblyPart>();
            head = assembly?.BladeBlueprint;
            haft = assembly?.HaftBlueprint;
            binding = assembly?.BindingBlueprint;
        }
        static BodyPart[] Slots(Entity actor,Entity item)=>actor.GetPart<Body>()?.GetParts().Where(p=>p._Equipped==item).ToArray()??Array.Empty<BodyPart>();
        static string[] Keys(InventoryPart pack,Entity item)=>pack.EquippedItems.Where(p=>p.Value==item).Select(p=>p.Key).OrderBy(k=>k,StringComparer.Ordinal).ToArray();
        internal const string SeparateWoodTool = "Open the hatchets in your pack and choose Separate one.";

        internal static bool CanSeparateWoodTool(Entity actor, Entity tool, Zone zone)
            => tool?.GetPart<StackerPart>() is { StackCount: > 1 } stack && stack.StackCount <= stack.MaxStack
                && Available(actor, null, tool, zone, woodStock: true, bundle: true)
                && new SeparateOneCommand(tool).Validate(new InventoryContext(actor, zone)).IsValid;

        static bool Available(Entity actor,Entity source,Entity item,Zone zone,bool woodStock, bool bundle = false)
        {
            var pack=actor?.GetPart<InventoryPart>();var p=item?.GetPart<PhysicsPart>();
            if(pack==null || item==source || item==actor || string.IsNullOrEmpty(item?.ID) || item.ID==actor.ID || item.ID==source?.ID
                || !PreparationActions.CurrentActor(actor,zone) || item.SpatialZone!=null || p?.ParentEntity!=item || !p.Takeable || p.Solid
                || !item.HasTag("Item") || item.HasTag("Creature") || item.HasTag("Terrain") || item.HasPart<SpatialFootprintPart>()
                || item.Parts.Count(v=>v is PhysicsPart)!=1 || !OwnedOptional<StackerPart>(item) || !OwnedOptional<DestructiblePart>(item) || !OwnedOptional<StatusEffectsPart>(item)
                || !CanCut(item, woodStock, bundle) || item.HasEffect<BrokenEffect>()
                || CombatSystem.IsDeathHandled(item) || item.GetStat("Hitpoints")!=null && item.GetStatValue("Hitpoints")<=0
                || !bundle && (item.GetPart<StackerPart>()?.StackCount??1)!=1
                || (item.GetPart<StackerPart>()?.MaxStack??1)<1
                || item.GetPart<DestructiblePart>() is DestructiblePart d && (d.Gone || d.HP<=0))return false;
            var limbs=Slots(actor,item);var keys=Keys(pack,item);int copies=pack.Objects.Count(e=>e==item);
            if(p.InInventory==actor && p.Equipped==null)
            {if(copies!=1 || keys.Length!=0 || limbs.Length!=0)return false;}
            else if(p.InInventory==null && p.Equipped==actor)
            {
                if(copies!=0 || keys.Length==0)return false;
                if(actor.HasPart<Body>() && (limbs.Length!=keys.Length || limbs.Length==0 || limbs.Count(l=>l.FirstSlotForEquipped)!=1
                    || limbs.Any(l=>!pack.EquippedItems.TryGetValue(l.ID.ToString(),out var e)||e!=item)))return false;
            }
            else return false;
            var owners=pack.Objects.Concat(pack.EquippedItems.Values).Concat(actor.GetPart<Body>()?.GetParts().Select(l=>l._Equipped)??Enumerable.Empty<Entity>()).Where(e=>e!=null).Distinct();
            return owners.Count(e=>e.ID==item.ID)==1 && !zone.GetReadOnlyEntities().Any(e=>e.ID==item.ID);
        }
        static bool CanCut(Entity item, bool woodStock, bool bundle)
        {
            var cutting = item.GetPart<CuttingToolPart>();
            var assembly = item.GetPart<WeaponAssemblyPart>();
            if (cutting == null && assembly == null) return false;
            if (woodStock && (item.HasEffect<FrozenEffect>() || RepairablePart.BlocksFunction(item))) return false;
            if (assembly != null)
                return woodStock && !bundle && cutting == null && assembly.ParentEntity == item && assembly.IsWoodAxe;
            return cutting.ParentEntity == item && item.Parts.Count(p => p is CuttingToolPart) == 1
                && (woodStock ? cutting.WoodStock : cutting.FlexibleStock);
        }
        internal static bool Usable(Entity actor, Entity tool, Zone zone, bool woodStock = false)
            => Available(actor, null, tool, zone, woodStock);
        internal static MaterialCuttingWorkReceipt ForTool(Entity actor, Entity source, Entity tool, Zone zone, bool woodStock = false)
            => Available(actor, source, tool, zone, woodStock)
                ? new MaterialCuttingWorkReceipt(actor, source, tool, zone, woodStock) : null;
        static bool OwnedOptional<T>(Entity item) where T:Part
        {var parts=item.Parts.OfType<T>().ToArray();return parts.Length<=1 && parts.All(p=>p.ParentEntity==item);}
        // A fine cutter can still shape stock. A wood axe can hew a single
        // material or reclaim timber, but can't cut the other ingredients.
        internal static MaterialCuttingWorkReceipt ForGear(Entity actor, Entity source, Zone zone, bool timber)
            => Resolve(actor, source, zone) ?? (timber ? Resolve(actor, source, zone, woodStock: true) : null);

        internal static string GearHint(bool timber, Entity actor = null, Zone zone = null)
        {
            if (!timber) return "Carry a knife or another cutting tool.";
            if (actor?.GetPart<InventoryPart>()?.Objects.Any(tool => CanSeparateWoodTool(actor, tool, zone)) == true)
                return SeparateWoodTool;
            return "Carry a knife, hatchet or assembled wood axe.";
        }

        internal static MaterialCuttingWorkReceipt Resolve(Entity actor,Entity source,Zone zone,bool woodStock=false)
        {
            var pack=actor?.GetPart<InventoryPart>();if(pack==null)return null;
            var item=pack.Objects.Concat(pack.EquippedItems.Values).Where(e=>Available(actor,source,e,zone,woodStock)).Distinct().OrderBy(e=>e.ID,StringComparer.Ordinal).FirstOrDefault();
            return item==null?null:new MaterialCuttingWorkReceipt(actor,source,item,zone,woodStock);
        }
        internal bool Current()=>actor.GetPart<InventoryPart>()==pack && Tool.ID==id && Tool.BlueprintName==blueprint
            && Tool.Parts.SequenceEqual(parts) && Tool.GetPart<PhysicsPart>()==physics && physics.Weight==weight
            && Tool.GetPart<CuttingToolPart>()==capability && (physics.Equipped==actor)==held
            && Tool.GetPart<WeaponAssemblyPart>() == assembly && assembly?.BladeBlueprint == head
            && assembly?.HaftBlueprint == haft && assembly?.BindingBlueprint == binding
            && Slots(actor,Tool).SequenceEqual(slots) && Keys(pack,Tool).SequenceEqual(keys) && Available(actor,source,Tool,zone,woodStock);
        internal bool Begin(InventoryTransaction tx,string command)
        {
            if(tx==null || !Current() || !tx.TryClaim(Tool,actor,command))return false;
            tx.BeforeCommit(Current);return true;
        }
    }
}
