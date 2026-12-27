using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>The same physical sled is either carried or beneath one local
    /// load. References preserve custody; neither mass nor load is reconstructed.</summary>
    public sealed class CargoSledPart : Part, IDescribeUse, IDescribeState,
        IDescribeUseRows, IInventoryActionReceiptOwner
    {
        public override string Name => "CargoSled";
        public Entity Load;
        public bool Separated;
        public int Connection;
        public int Order => 40;
        public ReaderScope Scope => ReaderScope.Both;
        public string DescribeState(DescribeContext context) => Load == null && !Separated ? null
            : CargoSledSupport.Paired(Load, ParentEntity) ? "Fitted beneath " + Load.GetDisplayName() + "."
            : "Separated from its load.";
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            bool paired = CargoSledSupport.Paired(Load, ParentEntity);
            if (Load == null && !Separated)
            {
                guide.How.Add("On a load you can haul, choose Fit sled beneath, then Haul.");
                guide.How.Add("Build a light freight box at a camp bench. Ordinary camp boxes and chests don't fit.");
                guide.WhyNot = "carry the sled beside a load you can haul";
            }
            else
            {
                var hauled = paired && DragSystem.IsBeingDragged(Load) ? Load : ParentEntity;
                if (DragSystem.GetDragged(context.Viewer) == hauled)
                {
                    guide.How.Add("Choose Let go from the load's menu.");
                    guide.WhyNot = "let go before recovering the sled";
                }
                else if (DragSystem.IsBeingDragged(hauled))
                {
                    guide.How.Add("Wait until the haul stops.");
                    guide.WhyNot = "the sled is being hauled";
                }
                guide.How.Add(paired
                    ? "At the load, choose Everything here, then the sled. Choose Recover cargo sled."
                    : "Open the sled's menu and choose Recover cargo sled.");
            }
            if (Load == null && !Separated || paired)
                guide.Limits.Add(CargoSledSupport.Sound(ParentEntity)
                    ? $"Adds {HandlingService.GetWeight(ParentEntity)} lb and halves hauling slowdown."
                    : $"Adds {HandlingService.GetWeight(ParentEntity)} lb. In its current condition it gives no hauling assistance.");
            guide.Notes.Add("Fitting and recovering each take one action. The normal hauling limit and obstacles still apply. The sled follows the load during a local haul.");
            guide.Notes.Add("A broken or frozen sled gives no assistance. If the load moves without being hauled, the sled stays behind.");
            if (ParentEntity.GetPart<CargoFittingsPart>() is { } fittings)
            {
                if (fittings.RunnerFault)
                    guide.How.Add("Repair sled runners with a carried hatchet, one salvaged timber and one knotflax cord.");
                guide.Notes.Add("Carry the sled or leave it fitted to improve it.");
                guide.Notes.Add(CargoWorkService.Instructions);
            }
        }
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<CargoSledPart>() == this
            && command != null && (command.StartsWith("FitCargoSled|", StringComparison.Ordinal)
                || command.StartsWith("TakeCargoSled|", StringComparison.Ordinal));
        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor"); var zone = PreparationActions.ZoneFor(e, actor);
            if(e.ID == "GetInventoryActions") RouteWorkMenu.Rows(ParentEntity,actor,zone,
                e.GetParameter<InventoryActionList>("Actions"),Choices(actor,zone),true);
            if(e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity,e)){e.Handled=true;return false;}
            return true;
        }
        public void AddUseRows(Entity actor,Zone zone,InventoryActionList rows)
            => RouteWorkMenu.Rows(ParentEntity,actor,zone,rows,Choices(actor,zone),false);

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor,Zone zone)
        {
            var sled=ParentEntity;
            if(!RouteWorkMenu.ActorReady(actor,zone) || !CargoSledSupport.PlainSled(sled)
                || !CargoPermitPart.Allows(sled, actor, CargoUse.Couple))yield break;
            var origin=zone.GetEntityCell(actor);var sameSled=RouteWorkMenu.Identity(sled);
            var pack=actor.GetPart<InventoryPart>();var physics=sled.GetPart<PhysicsPart>();
            bool ActorHere()=>RouteWorkMenu.ActorReady(actor,zone) && actor.GetPart<InventoryPart>()==pack
                && zone.GetEntityCell(actor)==origin && sameSled();
            int serial=Connection;
            var sledState=CargoFittingsPart.Snapshot(sled);
            var permit=CargoPermitPart.Snapshot(sled);
            bool Authorized()=>permit() && CargoPermitPart.Allows(sled, actor, CargoUse.Couple);
            if(Load==null && !Separated && WorldResourceActions.Carried(actor,sled) && pack.Objects.Contains(sled) && CargoSledSupport.Sound(sled))
            {
                foreach(var load in zone.GetReadOnlyEntities().ToArray())
                {
                    if(!CargoSledSupport.CanFit(actor,sled,load,zone))continue;
                    var at=zone.GetEntityCell(load);var parts=load.Parts.ToArray();SledLoadPart support=null;
                    var loadState=CargoFittingsPart.Snapshot(load);
                    var loadPermit=CargoPermitPart.Snapshot(load);
                    bool Before()=>ActorHere() && permit() && loadPermit() && sledState() && loadState() && Load==null && !Separated && serial==Connection && serial<int.MaxValue && WorldResourceActions.Carried(actor,sled) && pack.Objects.Contains(sled)
                        && load.Parts.SequenceEqual(parts) && zone.GetEntityCell(load)==at && CargoSledSupport.CanFit(actor,sled,load,zone);
                    bool After()=>ActorHere() && Authorized() && loadPermit() && CargoPermitPart.Allows(load, actor, CargoUse.Couple)
                        && CargoSledSupport.Paired(load,sled) && zone.GetEntityCell(load)==at
                        && load.GetPart<SledLoadPart>()==support && load.Parts.SequenceEqual(parts.Concat(new[]{support}))
                        && DragRules.CanDrag(actor,load)==DragVerdict.Ok
                        && !pack.Objects.Any(e=>e==sled || e?.ID==sled.ID);
                    yield return new RouteWorkMenu.Entry{Actor=actor,Zone=zone,Cell=at,Key="FitCargoSled|"+load.ID,
                        Label=$"fit sled beneath {load.GetDisplayName()} (+{HandlingService.GetWeight(sled)} lb)",
                        Hint=CargoSledSupport.FitHint(actor, load, sled),
                        Claims=new[]{load},Before=Before,After=After,Apply=tx=>
                        {
                            support=new SledLoadPart{Sled=sled, Connection=serial+1};
                            tx.Do(null,()=>
                            {
                                if(load.GetPart<SledLoadPart>()==support)load.RemovePart(support);
                                if(Load==load)Load=null;
                                if(Connection==serial+1 && Load==null) { Connection=serial; Separated=false; }
                                if(Load!=null || sled.GetPart<PhysicsPart>()!=physics || sled.GetPart<CargoSledPart>()!=this)return;
                                var p=physics;
                                // Undo our pickup prohibition without undoing an
                                // independent move or holder's actual custody.
                                p.Takeable=true;
                                if(sled.SpatialZone==zone && zone.GetEntityCell(sled)==at && p.InInventory==null && p.Equipped==null)
                                {
                                    zone.RemoveEntity(sled);p.Takeable=true;
                                    if(!pack.AddRetrievedObject(sled))zone.AddEntity(sled,at.X,at.Y);
                                }
                                else if(sled.SpatialZone==null && p.InInventory==null && p.Equipped==null)
                                {p.Takeable=true;if(!pack.AddRetrievedObject(sled))zone.AddEntity(sled,at.X,at.Y);}
                            });
                            if(!Before() || !pack.RemoveObject(sled))return false;
                            sled.GetPart<PhysicsPart>().Takeable=false;Load=load;Connection=serial+1;load.AddPart(support);
                            return zone.AddEntity(sled,at.X,at.Y) && After();
                        },Publish=()=>{ZoneRenderHooks.MarkCellDirty(at,"CargoSled.Fit");
                            EntityVisualHooks.EmitTool(actor,zone,at,ToolGesture.FitSled,load.BlueprintName);
                            MessageLog.Add("You fit the sled beneath "+load.GetDisplayName()+".");}};
                }
            }
            var current=Load ?? (Separated ? sled : null);
            if(current==null || !CargoPermitPart.Allows(current, actor, CargoUse.Couple) || !WorldResourceActions.Nearby(actor,sled,zone) || DragSystem.IsBeingDragged(sled)
                || CargoSledSupport.Paired(current,sled) && DragSystem.IsBeingDragged(current))yield break;
            var ground=zone.GetEntityCell(sled);var oldSupport=current.GetPart<SledLoadPart>();
            var currentPermit=CargoPermitPart.Snapshot(current);
            bool TakeBefore()=>ActorHere() && permit() && currentPermit() && sledState() && CargoPermitPart.Allows(current, actor, CargoUse.Couple)
                && CargoCapacityRules.Safe(current, null, true)
                && CargoPermitPart.Allows(sled, actor, CargoUse.Couple) && Connection==serial && (current==sled ? Separated && Load==null : Load==current) && WorldResourceActions.Nearby(actor,sled,zone)
                && zone.GetEntityCell(sled)==ground && !DragSystem.IsBeingDragged(sled)
                && !(CargoSledSupport.Paired(current,sled) && DragSystem.IsBeingDragged(current));
            bool TakeAfter()=>ActorHere() && Authorized() && currentPermit()
                && CargoPermitPart.Allows(current, actor, CargoUse.Couple) && Load==null && !Separated && Connection==serial && WorldResourceActions.Carried(actor,sled) && pack.Objects.Contains(sled)
                && (oldSupport==null || current.GetPart<SledLoadPart>()!=oldSupport || oldSupport.Sled!=sled);
            yield return new RouteWorkMenu.Entry{Actor=actor,Zone=zone,Cell=ground,Key="TakeCargoSled|"+sled.ID,
                Label="recover cargo sled",Hint="One action returns the same sled. Release a current haul first; no load is reconstructed.",
                Claims=new[]{current},Before=TakeBefore,After=TakeAfter,Apply=tx=>
                {
                    tx.Do(null,()=>
                    {
                        if(Load!=null || sled.GetPart<PhysicsPart>()!=physics || sled.GetPart<CargoSledPart>()!=this)return;
                        bool carried=WorldResourceActions.Carried(actor,sled) && pack.Objects.Contains(sled);
                        if(!carried && (sled.SpatialZone!=null || physics.InInventory!=null || physics.Equipped!=null))return;
                        if(carried && !pack.RemoveObject(sled))return;
                        if(!zone.AddEntity(sled,ground.X,ground.Y)){pack.AddRetrievedObject(sled);return;}
                        sled.GetPart<PhysicsPart>().Takeable=false;
                        if(oldSupport!=null && oldSupport.Sled==sled && current.GetPart<SledLoadPart>()==null)current.AddPart(oldSupport);
                        Separated=current==sled;
                        Load=Separated ? null : current;
                    });
                    if(!TakeBefore() || !zone.RemoveEntity(sled))return false;
                    sled.GetPart<PhysicsPart>().Takeable=true;Load=null;Separated=false;
                    if(oldSupport?.Sled==sled && current.GetPart<SledLoadPart>()==oldSupport)current.RemovePart(oldSupport);
                    return pack.AddRetrievedObject(sled) && TakeAfter();
                },Publish=()=>{ZoneRenderHooks.MarkCellDirty(ground,"CargoSled.Take");MessageLog.Add("You recover the same cargo sled.");}};
        }
    }
    public sealed class SledLoadPart : Part
    {
        public override string Name=>"SledLoad";
        public Entity Sled;
        public int Connection;
    }
    internal static class CargoSledSupport
    {
        internal const int SledWeight = 6;

        internal static bool PlainSled(Entity sled)=>sled!=null && sled.GetPart<CargoSledPart>()?.ParentEntity==sled
            && sled.Parts.Count(p=>p is CargoSledPart)==1 && sled.GetPart<PhysicsPart>()?.ParentEntity==sled
            && sled.GetPart<PhysicsPart>().Weight==SledWeight && !sled.GetPart<PhysicsPart>().Solid && !sled.HasPart<StackerPart>()
            && !sled.HasPart<ContainerLoadPart>() && !sled.HasPart<SledLoadPart>()
            && !sled.HasPart<HandlingPart>() && !sled.HasPart<ContainerPart>() && !sled.HasTag("Creature")
            && !sled.HasPart<SpatialFootprintPart>() && !sled.HasPart<MultiCellPilotPropPart>();
        internal static bool Sound(Entity sled)=>sled.GetPart<CargoFittingsPart>()?.RunnerFault!=true && !sled.HasEffect<BrokenEffect>() && !sled.HasEffect<FrozenEffect>()
            && !RepairablePart.BlocksFunction(sled) && sled.GetPart<DestructiblePart>()?.Gone!=true;
        static bool Link(Entity load,Entity sled)=>load!=null && PlainSled(sled) && load.ID!=sled.ID
            && load.GetPart<SledLoadPart>() is SledLoadPart support && support.ParentEntity==load && support.Sled==sled
            && load.Parts.Count(p=>p is SledLoadPart)==1 && sled.GetPart<CargoSledPart>() is { Separated: false } link
            && link.Load==load && link.Connection==support.Connection
            && !sled.GetPart<PhysicsPart>().Takeable && !load.HasTag("Creature")
            && !load.HasPart<SpatialFootprintPart>() && !load.HasPart<MultiCellPilotPropPart>();
        internal static bool Paired(Entity load,Entity sled)
        {
            var zone=load?.SpatialZone;
            return zone!=null && Link(load,sled) && WorldResourceActions.Ground(load,zone)
                && WorldResourceActions.Ground(sled,zone) && zone.GetEntityCell(load)==zone.GetEntityCell(sled);
        }
        internal static int Weight(Entity load)=>Paired(load,load?.GetPart<SledLoadPart>()?.Sled)?HandlingService.GetWeight(load.GetPart<SledLoadPart>().Sled):0;
        internal static bool Assists(Entity load)=>Paired(load,load?.GetPart<SledLoadPart>()?.Sled)
            && Sound(load.GetPart<SledLoadPart>().Sled);

        internal static string FitHint(Entity actor, Entity load, Entity sled)
        {
            const string cost = "Fitting takes one action.";
            if (load.GetPart<ContainerPart>()?.IsLocked == true || load.HasPart<GuestLockerPart>()
                || !CargoPermitPart.Allows(load, actor, CargoUse.Open)) return cost;
            int weight = DragRules.WeightOf(load);
            int plain = DragSystem.PreviewSpeed(actor, weight, false);
            int fitted = DragSystem.PreviewSpeed(actor, weight + HandlingService.GetWeight(sled), true);
            return $"Hauling Speed {plain} without the sled, {fitted} with it. {cost}";
        }

        internal static bool CanFit(Entity actor,Entity sled,Entity load,Zone zone)
        {
            var cell = zone?.GetEntityCell(load);
            if(!CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(load, zone, cell) || !WorldResourceActions.Nearby(actor,load,zone)
                || !CargoPermitPart.Allows(load, actor, CargoUse.Couple) || !CargoPermitPart.Allows(sled, actor, CargoUse.Couple)
                || !PlainSled(sled) || !Sound(sled) || load==sled || actor==load
                || load.ID==sled.ID || load.ID==actor.ID || sled.ID==actor.ID
                || SecondExplorationActions.Special(load) || SecondExplorationActions.Special(sled)
                || load.HasPart<SledLoadPart>() || load.HasPart<StackerPart>() || load.HasPart<SpatialFootprintPart>() || load.HasPart<MultiCellPilotPropPart>()
                || load.HasPart<PackableFixturePart>() || load.HasPart<InstallationMarkerPart>() || load.HasPart<RentalPart>()
                || load.GetPart<DestructiblePart>()?.Gone==true || load.HasPart<InventoryPart>()
                || load.HasPart<ContainerPart>() && !load.HasPart<ContainerLoadPart>()
                || DragSystem.IsDragging(actor) || DragSystem.IsBeingDragged(load) || DragSystem.IsDragging(load)
                || DragRules.CanDrag(actor,load,sled)!=DragVerdict.Ok || (long)HandlingService.GetWeight(load)+HandlingService.GetWeight(sled)>DragRules.MaxDragWeight(actor))return false;
            var at=zone.GetEntityCell(load);
            return !at.BlocksMovement(load) && !at.Objects.Any(e=>e!=load && (e.HasTag("Creature") || e.HasPart<LiquidPoolPart>()))
                && zone.GetReadOnlyEntities().Count(e=>e==load || e?.ID==load.ID)==1;
        }
        // Only the coordinated hauling primitive may relocate the pair together.
        // Ordinary movement/removal severs both references permanently. No amount
        // of future co-location can revive the old connection or a retained menu.
        internal static void Separate(Entity moved)
        {
            var sled = moved.GetPart<SledLoadPart>()?.Sled ?? moved;
            var link = sled.GetPart<CargoSledPart>();
            var load = link?.Load;
            var support = load?.GetPart<SledLoadPart>();
            if (support == null || support.Sled != sled || support.Connection != link.Connection
                || moved != load && moved != sled) return;
            link.Load = null;
            link.Separated = true;
            load.RemovePart(support);
        }
    }
}
