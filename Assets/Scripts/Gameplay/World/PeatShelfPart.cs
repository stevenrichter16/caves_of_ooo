using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // The shallow end of a real cut. A dry step holds the displaced water
    // out of reach until the next rise. No turn income, catch-up or refill.
    public sealed class PeatShelfPart : Part, IDescribeQuickWorldState, IMenuStatus, IMarksActionCells
    {
        const string Works=SoddenDistrictPlan.WorksZoneID, Mire="bog-mire";
        const string Product="DriedPeatBrick", Lift="LiftPeat", Prefix=Lift+"|";
        public override string Name=>"PeatShelf";
        public int X,Y,Held,SourceTurns;
        public bool Rack,Taken;
        public ReaderScope Scope=>ReaderScope.Both;
        public int Order=>37;
        public enum Face { None, Mud, Rack, Empty }
        const int Lip=8;

        static bool Pool(Entity e)=>e?.BlueprintName=="MirePool" && e.HasTag("Terrain")
            && e.GetPart<LiquidPoolPart>() is {LiquidId:Mire}
            && e.GetPart<TileStateSourcePart>() is {EffectiveCoating:Mire}
            && e.GetPart<PhysicsPart>() is {Takeable:false,Solid:false}
            && e.GetPart<DestructiblePart>() is {Gone:false,HP:>0}
            && !e.HasPart<FiniteLiquidFilmPart>() && !e.HasPart<HarvestablePart>();

        // The older layout has different reeds. Anchor to pool coordinates,
        // never to a replacement object found by searching for fresh stock.
        internal static void Bind(OverworldZoneManager world,Zone zone)
        {
            if(zone?.ZoneID!=Works || !SoddenDistrict.Eligible(world,Works))return;
            // All native pool tiles are generation reservations, including this
            // shelf. Check the specific reason and leave the reservation intact.
            var plan=SoddenDistrictPlan.Create(Works,world.WorldSeed);
            int middle=33-(world.WorldSeed&1);
            for(int y=Lip-1;y<=Lip;y++)
            for(int x=middle-1;x<=middle+1;x++)
            {
                var cell=zone.GetCell(x,y);
                if(cell.IsInterior || !plan.IsWet(x,y) || plan.IsApproach(x,y) || plan.RoleAt(x,y)!=null)continue;
                Entity owner=null, ground=null;
                foreach(var e in cell.Objects)
                {
                    if(e.BlueprintName=="Grass")ground=e;
                    if(!e.HasPart<LiquidPoolPart>())continue;
                    if(owner!=null){owner=null;break;}
                    owner=e;
                }
                if(ground==null || ground.GetIntProperty("PeatShelf.Surveyed")!=0 || !Pool(owner)
                    || owner.HasPart<PeatShelfPart>() || SecondExplorationActions.Special(owner))continue;
                ground.IntProperties["PeatShelf.Surveyed"]=1;
                owner.AddPart(new PeatShelfPart{X=x,Y=y,Rack=x==middle && y==Lip-1});
            }
        }

        static int Depth(Zone zone,int tick)
        {
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            if(!now.Valid || now.Season!=1 || now.Raining)return 0;
            int elapsed=now.Window%RegionalWeather.WindowsPerSeason;
            var seed=WorldLocationContext.For(zone).WorldSeed;
            int depth=0;
            while(depth<2 && depth<elapsed && !RegionalWeather.IsRainWindow(seed,BiomeType.Sodden,now.Window-depth-1))depth++;
            return depth;
        }

        // No observer check in physical simulation. Hold the entire escape
        // path open while a traveler or their belongings are still on it.
        public static void Reconcile(Zone zone,int tick)
        {
            if(zone?.ZoneID!=Works || WorldLocationContext.For(zone)?.ActiveZone!=zone)return;
            var beds=zone.GetReadOnlyEntitiesWithPart<PeatShelfPart>();
            if(beds.Count==0)return;
            int depth=Depth(zone,tick);
            bool occupied=false;
            for(int i=0;i<beds.Count;i++)
            {
                var part=beds[i].GetPart<PeatShelfPart>();
                if(part.Held>0)part.CheckSource(zone);
                if(part.Held<=0 || Lip-part.Y<depth)continue;
                if(!occupied && !part.Clear(zone))occupied=true;
            }
            // Return deepest first. Retreat from the grass outward, and
            // never open a second row behind a missing first step.
            for(int y=Lip-1;y<=Lip && !occupied;y++)
                for(int i=0;i<beds.Count;i++)
                {
                    var part=beds[i].GetPart<PeatShelfPart>();
                    if(part.Y==y && part.Held>0 && Lip-y>=depth)part.Rise(zone);
                }
            for(int row=0;row<depth;row++)
                for(int i=0;i<beds.Count;i++)
                {
                    var part=beds[i].GetPart<PeatShelfPart>();
                    if(part.Y!=Lip-row || part.Held!=0 || row>0 && At(zone,part.X,Lip,false)==Face.None)continue;
                    part.Lower(zone);
                }
        }

        bool Intact(Zone zone)
        {
            var e=ParentEntity;
            var cell=zone?.GetCell(X,Y);
            return cell!=null && zone.ZoneID==Works && !cell.IsInterior && Pool(e)
                && zone.GetEntityCell(e)==cell && e.GetPart<PeatShelfPart>()==this
                && WorldResourceActions.Ground(e,zone) && !SecondExplorationActions.Special(e)
                && !LocalPorterReservationPart.Blocks(e) && !e.HasEffect<BurningEffect>()
                && e.GetPart<ThermalPart>() is {IsAflame:false};
        }

        bool Clear(Zone zone)
        {
            if(!Intact(zone))return false;
            var cell=zone.GetCell(X,Y);
            bool grass=false;
            foreach(var obj in cell.Occupants)
            {
                if(obj==ParentEntity)continue;
                if(grass || obj.BlueprintName!="Grass" || obj.GetIntProperty("PeatShelf.Surveyed")!=1
                    || SecondExplorationActions.Special(obj) || obj.HasPart<CultivatedSoilPart>())return false;
                grass=true;
            }
            var state=zone.TileState.Get(X,Y);
            return grass && (state==null || state.Heat==0 && state.Cold==0 && state.Charge==0 && state.CloudTurns==0 && state.Residues.Count==0);
        }

        void Lower(Zone zone)
        {
            if(!Clear(zone))return;
            var liquid=ParentEntity.GetPart<LiquidPoolPart>();
            var source=ParentEntity.GetPart<TileStateSourcePart>();
            var layers=zone.TileState.Get(X,Y)?.Coatings;
            if(liquid.Volume<=0 || liquid.Volume>60 || source.CoatingTurns!=4 || layers?.Count!=1
                || layers[0].Id!=Mire || layers[0].Turns<=0 || !string.IsNullOrEmpty(layers[0].ProjectionOwnerId))return;
            Held=liquid.Volume;
            SourceTurns=source.CoatingTurns;
            liquid.Volume=0;
            source.CoatingTurns=0;
            zone.TileState.RemoveCoating(X,Y,Mire);
            var render=ParentEntity.GetPart<RenderPart>();
            if(render?.DisplayName=="mire")render.DisplayName=Rack ? "old peat rack" : "peat shelf";
            Changed(zone);
        }

        bool Bare(Zone zone)=>Held is >0 and <=60 && SourceTurns==4 && Intact(zone)
            && ParentEntity.GetPart<LiquidPoolPart>().Volume==0 && ParentEntity.GetPart<TileStateSourcePart>().CoatingTurns==0
            && !(zone.TileState.Get(X,Y)?.Coatings.Count>0);

        // A real refill supersedes the displaced water. Draining that new
        // supply later must never bring back the previous volume.
        void CheckSource(Zone zone)
        {
            var liquid=ParentEntity.GetPart<LiquidPoolPart>();
            var source=ParentEntity.GetPart<TileStateSourcePart>();
            if(liquid is {Volume:0,LiquidId:Mire} && source is {CoatingTurns:0,EffectiveCoating:Mire})return;
            if(liquid is {Volume:>0,LiquidId:Mire} && source is {CoatingTurns:0,EffectiveCoating:Mire}
                && SourceTurns==4)source.CoatingTurns=SourceTurns;
            FinishRise(zone);
        }

        void Rise(Zone zone)
        {
            // A spill, replacement or change to the source takes precedence.
            if(!Bare(zone))return;
            ParentEntity.GetPart<LiquidPoolPart>().Volume=Held;
            ParentEntity.GetPart<TileStateSourcePart>().CoatingTurns=SourceTurns;
            zone.TileState.WriteCoating(X,Y,Mire,SourceTurns);
            FinishRise(zone);
        }

        void FinishRise(Zone zone)
        {
            Held=SourceTurns=0;
            var render=ParentEntity.GetPart<RenderPart>();
            if(render?.DisplayName==(Rack ? "old peat rack" : "peat shelf"))render.DisplayName="mire";
            Changed(zone);
        }

        void Changed(Zone zone)
        {
            ZoneRenderHooks.MarkCellDirty(zone.GetCell(X,Y),"Mire waterline");
            for(int d=-1;d<=1;d+=2)
            {
                ZoneRenderHooks.MarkCellDirty(zone.GetCell(X+d,Y),"Mire margin");
                ZoneRenderHooks.MarkCellDirty(zone.GetCell(X,Y+d),"Mire margin");
            }
        }

        public static Face At(Zone zone,int x,int y,bool observe=true)
        {
            if(zone?.ZoneID!=Works || y<Lip-1 || y>Lip)return Face.None;
            var cell=zone.GetCell(x,y);
            if(cell==null || observe && (!cell.IsVisible || !cell.Explored))return Face.None;
            PeatShelfPart bed=null;
            foreach(var e in cell.Occupants)
            {
                if(!e.HasPart<LiquidPoolPart>())continue;
                if(bed!=null || e.GetPart<PeatShelfPart>() is not { } p || p.X!=x || p.Y!=y
                    || !p.Bare(zone) || observe && !WorldResourceActions.DisclosedGroundOccupant(e,zone,cell))return Face.None;
                bed=p;
            }
            return bed==null ? Face.None : !bed.Rack ? Face.Mud : bed.Taken ? Face.Empty : Face.Rack;
        }

        public string DescribeState(DescribeContext context)
        {
            if(context?.Owner!=ParentEntity)return null;
            return At(context.Zone,X,Y) switch
            {
                Face.Mud=>"Firm peat. You can walk here without touching mire. The water returns when the shelf is clear.",
                Face.Rack when Depth(context.Zone,WorldClock.CurrentTick)!=2=>"The brick is damp. Return after two dry spells in High Sun. The water rises when the shelf is clear.",
                Face.Rack=>"One dried peat brick remains on the rack. Take it for fuel or brewing.",
                Face.Empty=>"The last brick is gone. The water returns when the shelf is clear.",
                _=>null
            };
        }

        public void AppendMenuStatus(DescribeContext context,List<string> lines)
        {
            if(DescribeState(context) is { } hint)lines.Add(hint);
        }

        public bool OwnsInventoryReceipt(string command)=>command?.StartsWith(Prefix,StringComparison.Ordinal)==true;
        public override bool HandleEvent(GameEvent e)
        {
            if(!Rack || Taken || Held<=0)return true;
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            bool Accessible()=>WorldResourceActions.Nearby(actor,ParentEntity,zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true && Depth(zone,WorldClock.CurrentTick)==2;
            if(!Accessible() || At(zone,X,Y)!=Face.Rack || actor.GetPart<InventoryPart>() is not { } pack)return true;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!HarvestablePart.CanCreateYield(factory,Product))return true;
            int weight=SiftableStockPart.Weight(factory,Product);
            if(weight<0)return true;
            bool fits=pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+weight<=pack.MaxWeight;
            string key=Prefix+ParentEntity.ID+"|"+WorldClock.CurrentTick/RegionalWeather.WindowTicks;
            const string label="take dried peat brick";
            if(query)
            {
                var list=e.GetParameter<InventoryActionList>("Actions");
                if(fits)list?.AddActionWithHint(Lift,label,key,"Adds up to 10 fuel to a campfire. Also works in a brew. This is the last brick.",'p',100,time:ActionTime.OneAction);
                else list?.AddDisabled(Lift,label,"pack_full","Make room for "+weight+" lb in your pack.",'p',100);
                return true;
            }
            if(!fits || key!=e.GetStringParameter("Command") || e.GetParameter<Entity>("Item")!=ParentEntity
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !tx.TryClaim(ParentEntity,actor,key))return true;
            var item=factory.CreateEntity(Product);
            if(!PreparationActions.Fresh(item,Product))return true;
            var from=zone.GetEntityCell(actor);
            tx.Do(()=>Taken=true,()=>Taken=false);
            var receipt=InventoryTransferSnapshot.Capture(pack,item);
            tx.Do(null,receipt.Restore);
            if(!receipt.Apply(()=>pack.AddCraftedUnitWithinCapacity(item,out _)) || !receipt.ClaimChanges(tx,actor,key))return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(()=>At(zone,X,Y)==Face.Empty && zone.GetEntityCell(actor)==from
                && actor.GetPart<InventoryPart>()==pack && Accessible());
            tx.AfterCommit(()=>{
                ZoneRenderHooks.MarkCellDirty(zone.GetCell(X,Y),"Peat brick taken");
                MessageLog.Add("You lift the last dried peat brick from the rack.");
            });
            e.Handled=true;
            return false;
        }
    }
}
