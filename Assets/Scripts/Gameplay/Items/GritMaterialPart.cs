using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Explicit suitable-grit capability. No inferred material yield,
    /// saved job or creation work; only the admitted unit is spent.</summary>
    public sealed class GritMaterialPart : Part,IDescribeUse,IDescribeUseRows,IInventoryActionReceiptOwner
    {
        public override string Name=>"GritMaterial";
        public int Order=>40;
        const string Prefix="ScatterGritMaterial|";
        public bool OwnsInventoryReceipt(string command)=>ParentEntity?.GetPart<GritMaterialPart>()==this && command?.StartsWith(Prefix,StringComparison.Ordinal)==true;
        static ZoneTileState.Layer Layer(Zone zone,Cell cell)=>zone.TileState.Get(cell.X,cell.Y)?.Residues
            .FirstOrDefault(r=>r.Id==CombatUtilityActions.GritResidue && string.IsNullOrEmpty(r.ProjectionOwnerId));
        private static bool GroundTarget(Entity actor, Zone zone, Cell cell) =>
            cell != null && cell.ParentZone == zone && zone.GetCell(cell.X, cell.Y) == cell && !cell.BlocksMovement(actor);

        private static bool CanApply(Entity actor, Zone zone, Cell cell)
        {
            if (!GroundTarget(actor, zone, cell)) return false;
            var layers=zone.TileState.Get(cell.X,cell.Y)?.Residues.Where(r=>r.Id==CombatUtilityActions.GritResidue).ToArray();
            return layers==null || layers.Length==0 || layers.Length==1 && string.IsNullOrEmpty(layers[0].ProjectionOwnerId)
                && layers[0].Turns<CombatUtilityActions.GritTurns;
        }

        private MaterialProcessItemState CapturePayload()
        {
            var item = ParentEntity;
            var factory = HarvestablePart.Factory;
            if (factory == null || item?.GetPart<GritMaterialPart>() != this || item.Parts.Count(p => p is GritMaterialPart) != 1)
                return null;
            return MaterialProcessTemplate.Capture(factory, item.BlueprintName)?.Snapshot(item, true);
        }

        internal bool IsUsableMaterial() => CapturePayload() != null;

        // The caller supplies the authority to use this holder and the rule
        // for the treated square. Neither may depend on the unpaid quantity.
        internal bool TryApplyFrom(Entity actor, Entity holder, Zone zone, Cell target, InventoryTransaction tx,
            Func<bool> current, Func<bool> finalTarget) =>
            TryApplyFrom(actor, holder, zone, target, tx, current, finalTarget, CapturePayload(), out _);

        private bool TryApplyFrom(Entity actor, Entity holder, Zone zone, Cell target, InventoryTransaction tx,
            Func<bool> current, Func<bool> finalTarget, MaterialProcessItemState payload, out Func<bool> applied)
        {
            applied = null;
            var item = ParentEntity;
            if (tx == null || zone == null || holder == null || payload == null || payload.Owner != item
                || current == null || finalTarget == null || !RouteWorkMenu.ActorReady(actor, zone)) return false;

            var origin = zone.GetEntityCell(actor);
            if (!CanApply(actor, zone, target) || Math.Abs(target.X - origin.X) > 1 || Math.Abs(target.Y - origin.Y) > 1)
                return false;

            var pack = holder.GetPart<InventoryPart>();
            var container = holder.GetPart<ContainerPart>();
            bool ownPack = holder == actor;
            bool fromPack = pack != null;
            if (fromPack ? pack.ParentEntity != holder || !ownPack && container != null
                : ownPack || container?.ParentEntity != holder)
                return false;

            var contents = fromPack ? pack.Objects : container.Contents;
            var physics = item.GetPart<PhysicsPart>();
            var stack = item.GetPart<StackerPart>();
            int count = stack?.StackCount ?? 1;
            var factory = HarvestablePart.Factory;
            string itemId = item.ID;
            string actorId = actor.ID;
            string zoneId = zone.ZoneID;
            bool SameItem(Entity entry) => entry == item || entry?.ID == itemId;
            bool HolderCurrent() => holder.GetPart<InventoryPart>() == pack
                && (ownPack || WorldResourceActions.Nearby(actor, holder, zone))
                && (fromPack ? pack.ParentEntity == holder && pack.Objects == contents
                        && (ownPack || holder.GetPart<ContainerPart>() == null)
                    : holder.GetPart<ContainerPart>() == container && container.ParentEntity == holder
                        && container.Contents == contents && !container.IsLocked && container.AllowsCleanAccess);
            bool Context() => RouteWorkMenu.ActorReady(actor, zone) && actor.ID == actorId && zone.ZoneID == zoneId
                && zone.GetEntityCell(actor) == origin && HarvestablePart.Factory == factory && HolderCurrent() && current()
                && !string.IsNullOrEmpty(itemId) && item.GetPart<GritMaterialPart>() == this && payload.Matches()
                && !zone.GetReadOnlyEntities().Any(SameItem)
                && (ownPack || !MaterialProcessStock.ListedInGroundedContainer(zone, item, holder));
            bool Unequipped() => !fromPack || !pack.EquippedItems.Values.Any(SameItem) && pack.FindEquippedBodyPart(item) == null;
            bool Listed() => item.SpatialZone == null && physics?.ParentEntity == item && physics.Takeable
                && physics.Equipped == null && physics.InInventory == holder
                && contents.Count(SameItem) == 1 && contents.Contains(item)
                && (!fromPack || WorldResourceActions.Carried(holder, item, false)) && Unequipped();
            bool Paid() => Context() && item.SpatialZone == null && physics.Equipped == null
                && (count > 1 ? Listed() && stack.StackCount == count - 1
                    : physics.InInventory == null && (stack?.StackCount ?? 1) == 1 && !contents.Any(SameItem) && Unequipped());

            if (!Context() || !Listed() || !tx.TryClaim(holder, actor, Prefix) || !tx.TryClaim(item, actor, Prefix)
                || !MaterialProcessService.ReserveInput(item, tx)
                || !MaterialProcessPayment.Spend(actor, item, holder, zone, tx, payload.Matches)
                || !Paid() || !CanApply(actor, zone, target)) return false;

            var previous = Layer(zone, target);
            int previousTurns = previous?.Turns ?? 0;
            ZoneTileState.Layer staged = null;
            tx.Do(null, () =>
            {
                var layer = Layer(zone, target);
                if (staged == null || !ReferenceEquals(layer, staged) || layer.Turns != CombatUtilityActions.GritTurns) return;
                if (previous == null) zone.TileState.RemoveResidue(target.X, target.Y, CombatUtilityActions.GritResidue);
                else
                {
                    layer.Turns = previousTurns;
                    zone.TileState.WriteResidue(target.X, target.Y, CombatUtilityActions.GritResidue, previousTurns);
                }
            });
            // The exact layer receipt is assigned before synchronous tile observers run.
            zone.TileState.WriteResidue(target.X, target.Y, CombatUtilityActions.GritResidue, CombatUtilityActions.GritTurns, out staged);
            bool After() => Paid() && GroundTarget(actor, zone, target) && staged != null
                && ReferenceEquals(Layer(zone, target), staged) && staged.Turns == CombatUtilityActions.GritTurns && finalTarget();
            if (!After()) return false;
            tx.BeforeCommit(After);
            tx.AfterCommit(() => ZoneRenderHooks.MarkCellDirty(target, "GritMaterial.Scattered"));
            applied = After;
            return true;
        }

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor,Zone zone)
        {
            var item=ParentEntity;var factory=HarvestablePart.Factory;
            if(!RouteWorkMenu.ActorReady(actor,zone) || !WorldResourceActions.Carried(actor,item,false) || !actor.GetPart<InventoryPart>().Objects.Contains(item) || factory==null
                || item.GetPart<GritMaterialPart>()!=this || item.Parts.Count(p=>p is GritMaterialPart)!=1)yield break;
            var payload=CapturePayload();if(payload==null)yield break;
            var pack=actor.GetPart<InventoryPart>();var stack=item.GetPart<StackerPart>();
            int count=stack?.StackCount??1;var origin=zone.GetEntityCell(actor);string actorId=actor.ID,zoneId=zone.ZoneID;
            bool Context()=>RouteWorkMenu.ActorReady(actor,zone) && actor.ID==actorId && zone.ZoneID==zoneId
                && zone.GetEntityCell(actor)==origin && actor.GetPart<InventoryPart>()==pack && HarvestablePart.Factory==factory
                && item.GetPart<GritMaterialPart>()==this && payload.Matches() && !zone.GetReadOnlyEntities().Any(e=>e.ID==item.ID);
            foreach(var d in new[]{(x:0,y:0,name:"here"),(x:0,y:-1,name:"north"),(x:1,y:-1,name:"northeast"),(x:1,y:0,name:"east"),
                (x:1,y:1,name:"southeast"),(x:0,y:1,name:"south"),(x:-1,y:1,name:"southwest"),(x:-1,y:0,name:"west"),(x:-1,y:-1,name:"northwest")})
            {
                var at=zone.GetCell(origin.X+d.x,origin.Y+d.y);if(!RouteWorkMenu.Visible(at) || !CanApply(actor,zone,at))continue;
                Func<bool> applied = null;
                bool Before()=>Context() && WorldResourceActions.Carried(actor,item,false) && pack.Objects.Contains(item)
                    && (stack?.StackCount??1)==count && RouteWorkMenu.Visible(at) && CanApply(actor,zone,at);
                yield return new RouteWorkMenu.Entry{Actor=actor,Zone=zone,Cell=at,Key=Prefix+at.X+","+at.Y,
                    Label="scatter grit "+d.name+" (1 unit)",
                    Hint="12 turns of shared firm footing. Oil, ice, acid and other contact hazards remain.",Before=Before,
                    After=()=>applied?.Invoke()==true,
                    Apply=tx=>Before() && TryApplyFrom(actor,actor,zone,at,tx,()=>Context() && RouteWorkMenu.Visible(at),
                        ()=>RouteWorkMenu.Visible(at),payload,out applied),
                    Publish=()=>
                    {
                        Diag.Record("event","GritMaterialUsed",actor,item,new{blueprint=item.BlueprintName,x=at.X,y=at.Y,spent=1,turns=CombatUtilityActions.GritTurns});
                        MessageLog.Add("You scatter grit for firm footing. Other ground hazards remain.");
                    }};
            }
        }
        public override bool HandleEvent(GameEvent e)
        {
            var actor=e.GetParameter<Entity>("Actor");var zone=PreparationActions.ZoneFor(e,actor);
            if(e.ID=="GetInventoryActions")RouteWorkMenu.Rows(ParentEntity,actor,zone,e.GetParameter<InventoryActionList>("Actions"),Choices(actor,zone),true);
            if(e.ID=="InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command")))
            {
                if(RouteWorkMenu.Act(ParentEntity,e)){e.Handled=true;return false;}
                Diag.Record("event","GritMaterialRejected",actor,ParentEntity,new{command=e.GetStringParameter("Command"),reason="stale-or-unavailable-selection"});
            }
            return true;
        }
        public void AddUseRows(Entity actor,Zone zone,InventoryActionList rows)=>RouteWorkMenu.Rows(ParentEntity,actor,zone,rows,Choices(actor,zone),false);
        public void DescribeUse(DescribeContext context,UseGuide guide)
        {
            guide.How.Add("Carry this suitable grit; scatter one unit here or onto visible adjacent clear ground.");
            guide.Needs.Add("one actual carried unit; an available ground surface");
            guide.Limits.Add("One action gives 12 turns of firm footing to ordinary movers. It prevents slipping, not liquid contact, heat or other hazards. No grit is recovered afterward.");
            guide.WhyNot="carry plain suitable grit beside visible clear ground without a longer grit layer";
        }
    }
}
