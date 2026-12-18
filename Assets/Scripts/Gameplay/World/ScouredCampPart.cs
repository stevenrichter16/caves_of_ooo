using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A second, intact vessel lies among the shattered jar at an old camp.
    // The wind only exposes it. The one recovery belongs to the original sand.
    public sealed class ScouredCampPart : Part, IDescribeQuickWorldState, IMenuStatus, IMarksActionCells
    {
        const string Action="RecoverBuriedFlask", Product="TonicFlask", Mark="CampFlaskTaken";
        public override string Name => "ScouredCamp";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 37;
        public string Basin;
        public int X,Y;
        internal enum Exposure { Buried, Stopper, Open, Hollow }

        static bool IsTrace(Entity e,BeatingTrace kind) => e?.BlueprintName=="Rubble"
            && e.GetIntProperty(BeatingPassageBuilder.Trace)==(int)kind && e.HasTag("Terrain")
            && e.GetPart<PhysicsPart>() is {Solid:false,Takeable:false}
            && !SecondExplorationActions.Special(e);

        static bool AtOldCamp(Zone zone,Cell cell)
        {
            // Only the paired hearth and jar from a pitched camp. Sorting
            // beds, way cairns, unmarked rubble and protected sites stay put.
            for(int dx=-1;dx<=1;dx+=2)
                for(int dy=-1;dy<=1;dy+=2)
                    if(zone.GetCell(cell.X+dx,cell.Y+dy) is { } other)
                        foreach(var e in other.Objects)
                            if(IsTrace(e,BeatingTrace.Hearth))return true;
            return false;
        }

        internal static void Bind(OverworldZoneManager world,Zone zone)
        {
            if(!BeatingWildGround.Wild(world,zone))return;
            foreach(var jar in zone.GetReadOnlyEntities())
            {
                if(!IsTrace(jar,BeatingTrace.Jar) || jar.HasPart<ScouredCampPart>())continue;
                var cell=zone.GetEntityCell(jar);
                if(BeatingWildGround.Bed(cell) is not { } floor || !AtOldCamp(zone,cell)
                    || floor.IntProperties.ContainsKey(Mark))continue;
                floor.IntProperties[Mark]=0;
                jar.AddPart(new ScouredCampPart{Basin=zone.ZoneID,X=cell.X,Y=cell.Y});
            }
        }

        internal bool AtHome(Zone zone,Cell cell)=>Basin==zone.ZoneID && cell!=null && X==cell.X && Y==cell.Y;
        internal static bool OriginalSand(Cell cell)=>BeatingWildGround.Bed(cell)?.GetIntProperty(Mark,-1)==0;
        internal static bool ChangedDrift(Zone zone,Entity sand)
        {
            if(!sand.IntProperties.TryGetValue(Mark,out int taken))return false;
            if(taken!=0)return true;
            var cell=zone.GetEntityCell(sand);
            foreach(var item in cell.Objects)
                if(item.GetPart<ScouredCampPart>() is { } drift && drift.AtHome(zone,cell)
                    && IsTrace(item,BeatingTrace.Jar))return false;
            return true;
        }

        internal Exposure Stage(Zone zone,int tick)=>Read(zone,tick,out _);
        Exposure Read(Zone zone,int tick,out Entity floor)
        {
            floor=null;
            var world=WorldLocationContext.For(zone);
            if(zone==null || zone.ZoneID!=Basin || world?.ActiveZone!=zone || !BeatingWildGround.Wild(world,zone)
                || ParentEntity?.GetPart<ScouredCampPart>()!=this || !IsTrace(ParentEntity,BeatingTrace.Jar)
                || LocalPorterReservationPart.Blocks(ParentEntity) || zone.GetCell(X,Y) is not { } at
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity,zone,at)
                || (floor=BeatingWildGround.Bed(at))==null || !floor.IntProperties.TryGetValue(Mark,out int taken))
                return Exposure.Buried;
            if(taken!=0)return Exposure.Hollow;
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            if(!now.Valid || now.Season!=2 || now.Raining)return Exposure.Buried;

            // Grain against the lip moves in dry Gathering weather. A shower
            // packs the surface again. Inspect at most two prior windows,
            // including on a first visit years later. Gas drift is independent.
            int year=now.Window/RegionalWeather.CycleWindows+1;
            int depth=2+((world.WorldSeed^X^Y^year)&1);
            for(int i=1;i<depth;i++)
                if(now.Window%RegionalWeather.WindowsPerSeason<i ||
                    RegionalWeather.IsRainWindow(world.WorldSeed,BiomeType.Beating,now.Window-i))
                    return Exposure.Stopper;
            return Exposure.Open;
        }

        static string Guide(Exposure state)=>state switch
        {
            Exposure.Stopper=>"A clay stopper sticks out of the sand. Use a scraper now or let the wind uncover the flask.",
            Exposure.Open=>"An intact tonic flask lies among the broken pieces. Lift it by hand. It holds four units or one brew.",
            Exposure.Hollow=>"An empty hollow marks where you lifted the flask. The broken jar remains.",
            _=>null
        };
        public string DescribeState(DescribeContext context)=>context!=null && context.Owner==ParentEntity
            ? Guide(Stage(context.Zone,WorldClock.CurrentTick)) : null;
        public void AppendMenuStatus(DescribeContext context,List<string> lines)
        {
            if(context==null || context.Owner!=ParentEntity)return;
            switch(Stage(context.Zone,WorldClock.CurrentTick))
            {
                case Exposure.Stopper: lines.Add("A clay stopper sticks out of the sand.");break;
                case Exposure.Open: lines.Add("The wind has uncovered an intact flask beside the broken jar.");break;
                case Exposure.Hollow: lines.Add("You already recovered the flask.");break;
            }
        }

        public bool OwnsInventoryReceipt(string command)=>command?.StartsWith(Action+"|",StringComparison.Ordinal)==true;
        bool Nearby(Entity actor,Zone zone)=>WorldResourceActions.Nearby(actor,ParentEntity,zone)
            && CellStatusReadout.IsDisclosedCell(zone,zone.GetEntityCell(actor))
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            if(!Nearby(actor,zone) || actor.GetPart<InventoryPart>() is not { } pack)return true;
            int now=WorldClock.CurrentTick;
            var state=Read(zone,now,out var floor);
            if(state is not (Exposure.Stopper or Exposure.Open))return true;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!HarvestablePart.CanCreateYield(factory,Product))return true;
            int weight=SiftableStockPart.Weight(factory,Product);
            if(weight<1)return true;
            bool early=state==Exposure.Stopper;
            bool Working(Entity tool)=>tool!=null && tool.GetPart<ScraperPart>()?.ParentEntity==tool
                && MaterialScreeningWorkReceipt.IsSoundCarriedTool(actor,ParentEntity,tool,zone);
            Entity scraper=null;
            if(early)
                foreach(var tool in pack.Objects)
                    if(Working(tool)){scraper=tool;break;}
            bool fits=pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+weight<=pack.MaxWeight;
            string key=Action+"|"+ParentEntity.ID+"|"+now/RegionalWeather.WindowTicks+"|"+scraper?.ID;
            if(query)
            {
                var rows=e.GetParameter<InventoryActionList>("Actions");
                string label=early ? "scrape out the buried tonic flask" : "lift the empty tonic flask";
                const string dig="Carry a working scraper or return after more dry weather to lift it by hand.";
                if(early && scraper==null)rows?.AddDisabled(Action,label,"no_scraper",dig,'s',100);
                else if(!fits)rows?.AddDisabled(Action,label,"pack_full","Make room for "+weight+" lb in your pack.",'s',100);
                else rows?.AddActionWithHint(Action,label,key,early
                    ? "Use your scraper now or let the wind clear the sand. You keep the scraper."
                    : "Keep the flask for a brew or fill it with up to four units of liquid.",'s',100,time:ActionTime.OneAction);
                return true;
            }
            if(!fits || early && scraper==null || key!=e.GetStringParameter("Command") || e.GetParameter<Entity>("Item")!=ParentEntity
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !tx.TryClaim(ParentEntity,actor,key) || !tx.TryClaim(floor,actor,key)
                || early && !tx.TryClaim(scraper,actor,key))return true;
            var item=factory.CreateEntity(Product);
            if(!PreparationActions.Fresh(item,Product) || item.GetPart<LiquidVesselPart>() is not {Capacity:4,Volume:0})return true;
            var origin=zone.GetEntityCell(actor);
            var here=zone.GetEntityCell(ParentEntity);
            tx.Do(()=>floor.IntProperties[Mark]=1,()=>floor.IntProperties[Mark]=0);
            var receipt=InventoryTransferSnapshot.Capture(pack,item);
            tx.Do(null,receipt.Restore);
            if(!receipt.Apply(()=>pack.AddCraftedUnitWithinCapacity(item,out _)) || !receipt.ClaimChanges(tx,actor,key))return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(()=>Read(zone,WorldClock.CurrentTick,out var bed)==Exposure.Hollow && bed==floor
                && floor.GetIntProperty(Mark)==1 && WorldClock.CurrentTick==now && (!early || Working(scraper))
                && zone.GetEntityCell(actor)==origin && actor.GetPart<InventoryPart>()==pack && Nearby(actor,zone));
            tx.AfterCommit(()=>{
                ZoneRenderHooks.MarkCellDirty(here,"Flask lifted from sand");
                MessageLog.Add("You lift an empty tonic flask from the sand. The jar itself is broken.");
            });
            e.Handled=true;
            return false;
        }
    }
}
