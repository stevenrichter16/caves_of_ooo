using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public sealed class MorrowfastPropPart : Part, IDescribeQuickWorldState, IMenuStatus, IInventoryActionReceiptOwner
    {
        public override string Name=>"MorrowfastProp";
        public const string ClearCommand="ClearMorrowfastProp",RoofCommand="ToggleMorrowfastRoof";
        public string ComponentId="";
        public bool MiddleBayLifted;
        private bool BayWorkInProgress => ComponentId == "western-footbridge" && MaterialProcessService.IsProtected(ParentEntity);
        private bool SeatInUse => ParentEntity.GetPart<ChairPart>()?.Occupied == true;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;
        private const string SignHeading = "To Orrit's counter on the river side";
        private const string Lane = "Start on the north side of the rope shop.";
        private const string Bank = "Take the lane west to the river.";
        private const string Coils = "Follow this bank south to the paired coils.";

        internal bool CanReadCustomerSign(Zone zone, Cell cell)
        {
            if ((ComponentId != "southwest-handcart" && ComponentId != "southwest-worktable")
                || zone?.ZoneID != MorrowfastSceneRuntime.ZoneID || cell?.ParentZone != zone
                || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || MorrowfastSceneRuntime.FindOwner(zone, ComponentId) != ParentEntity
                || !MorrowfastSceneRuntime.DisclosedFootprintAnchor(zone, Spec, ParentEntity)) return false;
            return zone.GetEntityCell(ParentEntity) == cell
                || MorrowfastSceneRuntime.BlockingOwner(cell) == ParentEntity;
        }

        public string DescribeState(DescribeContext context)
        {
            if (CanReadCustomerSign(context?.Zone, context?.Cell))
                return SignHeading + "\n" + Lane + " " + Bank + " " + Coils;
            return MorrowfastBridgeBay.Describe(this, context);
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (!CanReadCustomerSign(context?.Zone, context?.Cell)) return;
            lines.Add(SignHeading);
            lines.Add(Lane);
            lines.Add(Bank);
            lines.Add(Coils);
        }
        public bool OwnsInventoryReceipt(string command) => MorrowfastBridgeBay.IsCommand(command);
        private MorrowfastSceneDefinition.OwnerSpec Spec=>MorrowfastSceneDefinition.Load()?.FindOwner(ComponentId);
        private bool Clearable=>Spec!=null&&Spec.mutable&&Spec.kind!="npc"&&Spec.kind!="creature"&&Spec.kind!="door"&&Spec.kind!="roof"&&Spec.kind!="building-shell";
        private const string ClearLabel = "remove whole object";
        private const string ServingInStove = "The stove is holding a serving for a guest.";
        private bool HoldsGuestServing => ComponentId == DryHemServingPart.StoveComponentId && DryHemServingPart.HasServingStock(ParentEntity);

        public override void FinalizeLoad(SaveReader reader)
        {
            var stool = ParentEntity;
            if (stool?.GetPart<ChairPart>() is not { Occupied: true, Occupant: null } chair
                || Spec is not { kind: "stool", roomId: "dry-hem-guesthouse" }) return;
            var zone = stool.SpatialZone;
            var cell = zone?.GetEntityCell(stool);
            if (cell == null || MorrowfastSceneRuntime.FindOwner(zone, ComponentId) != stool) return;

            // The arrival/cancellation DelegateGoal is not written to a save. Only release
            // a claim when neither an exact seated effect nor a possible arrival remains.
            foreach (var actor in reader.LoadedEntities)
            {
                var effects = actor.GetPart<StatusEffectsPart>()?.GetAllEffects();
                if (effects != null)
                    foreach (var effect in effects)
                        if (effect is SittingEffect seated && seated.Furniture == stool) return;
                var brain = actor.GetPart<BrainPart>();
                if (brain == null || actor.SpatialZone != zone || actor.HasTag("Player")) continue;
                if (zone.GetEntityCell(actor) == cell) return;
                foreach (var goal in brain.GetGoalsSnapshot())
                    if (goal is MoveToGoal walk && walk.TargetX == cell.X && walk.TargetY == cell.Y) return;
            }
            chair.Occupied = false;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if(e.ID=="GetInventoryActions")
            {
                var a=e.GetParameter<InventoryActionList>("Actions");
                MorrowfastBridgeBay.AddActions(this, e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone") ?? ParentEntity?.SpatialZone, a);
                if (Clearable)
                {
                    if (HoldsGuestServing) a?.AddDisabled("Clear", ClearLabel, "dry-hem-stove-holds-serving", ServingInStove, 'r', 15);
                    else if (SeatInUse) a?.AddDisabled("Clear", ClearLabel, "seat-in-use", "The seat is in use.", 'r', 15);
                    else a?.AddActionWithHint("Clear", ClearLabel, ClearCommand,
                        $"Permanently removes {ParentEntity.GetDisplayName()}. You receive no items.", 'r', 15);
                }
                if(Spec?.kind=="roof")a?.AddAction("Roof","lift / lower roof",RoofCommand,'r',15);
            }
            else if(e.ID=="InventoryAction")
            {
                string cmd=e.GetStringParameter("Command");var actor=e.GetParameter<Entity>("Actor");var zone=e.GetParameter<Zone>("Zone");
                if (MorrowfastBridgeBay.IsCommand(cmd))
                {
                    if (!MorrowfastBridgeBay.Perform(this, actor, zone, cmd, e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                    e.Handled=true; return false;
                }
                if(cmd==ClearCommand && (BayWorkInProgress || SeatInUse)) return true;
                if(cmd==ClearCommand){TryRemove(actor,zone);e.Handled=true;return false;}
                if(cmd==RoofCommand){TrySetRoofLifted(actor,zone,!MorrowfastSceneRuntime.IsRoofLifted(zone,ComponentId));e.Handled=true;return false;}
            }
            return true;
        }
        private bool Authorized(Entity actor,Zone zone)=>MorrowfastSceneRuntime.IsValidActor(actor,zone)&&ParentEntity!=null&&MorrowfastSceneRuntime.FindOwner(zone,ComponentId)==ParentEntity&&MorrowfastSceneRuntime.WithinOwnerReach(actor,ParentEntity,zone);
        public bool TryRemove(Entity actor,Zone zone)
        {
            if(!Clearable||!Authorized(actor,zone)||BayWorkInProgress||SeatInUse)return false;
            var o=Spec;var at=zone.GetEntityPosition(ParentEntity);
            if(at!=(o.anchorX,o.anchorY)&&o.kind!="stool")return false;
            if (HoldsGuestServing) { MessageLog.Add(ServingInStove); return false; }
            if(ParentEntity.GetPart<ContainerPart>()?.Contents.Count>0){MessageLog.Add("Empty the container first.");return false;}
            if(o.kind=="bridge")foreach(var p in o.bridgeSupport)foreach(var e in zone.GetCell(p.x,p.y).Objects)
                if(e!=ParentEntity&&!e.HasTag(MorrowfastSceneRuntime.TerrainTag)){MessageLog.Add("The crossing must be clear first.");return false;}
            if(!zone.RemoveEntity(ParentEntity))return false;
            MorrowfastSceneRuntime.GetState(zone).RemoveOwner(ComponentId);MorrowfastSceneRuntime.MarkOwnerDirty(zone,ComponentId);
            ZoneRenderHooks.MarkCellDirty(at.x,at.y,"MorrowfastClear");MessageLog.Add("You remove "+ParentEntity.GetDisplayName()+", revealing the surface beneath.");return true;
        }
        public bool TrySetRoofLifted(Entity actor,Zone zone,bool lifted)
        {
            if(Spec?.kind!="roof"||!Authorized(actor,zone)||MorrowfastSceneRuntime.IsRoofLifted(zone,ComponentId)==lifted)return false;
            var room=Spec.roomId;MorrowfastSceneDefinition.BuildingSpec building=null;
            foreach(var b in MorrowfastSceneDefinition.Load().buildings)if(b.id==room)building=b;
            if(lifted&&building!=null&&!MorrowfastSceneRuntime.IsDoorOpen(zone,building.doorId)&&MorrowfastSceneRuntime.GetRoomAt(zone,zone.GetEntityPosition(actor).x,zone.GetEntityPosition(actor).y)!=room)return false;
            MorrowfastSceneRuntime.GetState(zone).SetRoof(ComponentId,lifted);MorrowfastSceneRuntime.MarkOwnerDirty(zone,ComponentId);return true;
        }
    }
}
