using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // Two finite pools. The river can be wet without having any
        // recoverable water. Only drams that actually fell can be drawn there.
        const string Outlet="Spread.Spillway", Elapsed="Spread.SpillTurns";
        const int Drams=6;
        internal const int TurnsPerDram=12;
        public Entity BankPool {get; private set;}

        Entity installingPool;

        bool IsBankPool(Entity source,Cell cell)
        {
            return source.BlueprintName=="WaterPuddle" && source.GetIntProperty(Outlet)==1
                && source.GetPart<LiquidPoolPart>() is {LiquidId:"water",Volume:>=0}
                && !source.HasPart<SpatialFootprintPart>() && !source.HasPart<FiniteLiquidFilmPart>()
                && UpperLayout!=null && UpperLayout.TrySupport(cell.X,cell.Y,out var support)
                && support==UpperSupport.Solid && !UpperLayout.TryStair(cell.X,cell.Y,out _)
                && (source==installingPool || GetCell(cell.X,cell.Y).Objects.Exists(e=>e.GetIntProperty(RillMarker)==1 || e.GetIntProperty(WillowMarker)>0 || SprayFoundation(GetCell(cell.X,cell.Y),e)))
                && (GetEntityCell(source)==null || GetEntityCell(source)==cell);
        }

        Entity ChannelBelow(Cell high)
        {
            var low=GetCell(high.X,high.Y+1);
            if(low==null || low.IsFoundation || low.Objects.Count==0) return null;
            if(HasSprayfall)
            {
                if(TileState.CoatingTurns(low.X,low.Y,"water")!=ZoneTileState.Permanent) return null;
                foreach(var owner in low.Objects)
                    if(owner.BlueprintName=="SprayPool" && owner.GetIntProperty(Outlet)==2) return owner;
                return null;
            }
            var bed=low.Objects[0];
            if(bed.BlueprintName!="Grass" || bed.GetIntProperty(SpreadRiverMeadowBuilder.Channel)<=0) return null;
            var layers=TileState.Get(low.X,low.Y)?.Coatings;
            if(layers!=null)
                foreach(var layer in layers)
                    if(layer.Id=="water" && layer.Turns==ZoneTileState.Permanent) return bed;
            return null;
        }

        // The receiver is still part of the river even when the last
        // recoverable dram is drawn. Never classify other pools as turf.
        internal bool IsSpillReceiver(Entity e)
        {
            return (HasWillowbank || HasRushPier) && e.GetIntProperty(Outlet)==2 &&
                e.GetPart<LiquidPoolPart>() is {LiquidId:"water",Volume:>=0} pool && pool.ParentEntity==e &&
                GetEntityCell(e) is Cell c && c.Level==WalkLevel.Ground &&
                e.GetIntProperty(SpreadRiverMeadowBuilder.Channel)>0;
        }

        bool OpenSpillway(EntityFactory factory,Cell required=null)
        {
            if(factory==null || !factory.Blueprints.ContainsKey("WaterPuddle")) return false;
            foreach(var top in UpperCells)
            {
                int x=top.X,y=top.Y;
                if(required!=null && (x!=required.X || y!=required.Y)) continue;
                // Set into a broad lip, never the stairs or an isolated corner.
                if(top.Objects.Count!=0 || UpperLayout.TryStair(x,y,out _) ||
                    GetCell(x-1,y,WalkLevel.Upper)==null || GetCell(x+1,y,WalkLevel.Upper)==null ||
                    GetCell(x,y-1,WalkLevel.Upper)==null) continue;
                var bed=ChannelBelow(top);
                if(bed==null || bed.HasPart<LiquidPoolPart>() || GetCell(x,y+1).Occupants.Count!=1) continue;
                var source=factory.CreateEntity("WaterPuddle");
                if(source?.GetPart<LiquidPoolPart>() is not {LiquidId:"water"} pool ||
                    source.GetPart<PhysicsPart>() is not {Solid:false,Takeable:false}) return false;
                source.SetIntProperty(Outlet,1);
                pool.Volume=Drams;
                source.GetPart<RenderPart>().DisplayName="raised pool";
                installingPool=source;
                try
                {
                    if(!AddEntity(source,x,y,WalkLevel.Upper)) continue;
                }
                finally { installingPool=null; }
                bed.AddPart(new LiquidPoolPart{LiquidId="water",Volume=0});
                bed.SetIntProperty(Outlet,2);
                bed.GetPart<RenderPart>().DisplayName="plunge pool";
                BankPool=source;
                return true;
            }
            return false;
        }

        // The seep and the native pool share the same water budget.
        // The fishable owner below stays in place and keeps its wet surface.
        bool OpenGorgeSpring(EntityFactory factory,Cell high)
        {
            const int reserve=12;
            if(high==null || !factory.Blueprints.ContainsKey("WaterPuddle"))return false;
            var low=GetCell(high.X,high.Y+1);
            var bed=low.Objects.Find(e=>e.BlueprintName=="SprayPool");
            if(bed?.GetPart<LiquidPoolPart>() is not { LiquidId:"water", Volume:>reserve } receiver ||
               TileState.CoatingTurns(low.X,low.Y,"water")!=ZoneTileState.Permanent) return false;
            var source=factory.CreateEntity("WaterPuddle");
            if(source?.GetPart<LiquidPoolPart>() is not {LiquidId:"water"} pool ||
               source.GetPart<PhysicsPart>() is not {Solid:false,Takeable:false}) return false;
            source.SetIntProperty(Outlet,1);
            pool.Volume=reserve;
            source.GetPart<RenderPart>().DisplayName="quartz spring";
            installingPool=source;
            try { if(!AddEntity(source,high.X,high.Y,WalkLevel.Upper))return false; }
            finally { installingPool=null; }
            receiver.Volume-=reserve;
            bed.SetIntProperty(Outlet,2);
            BankPool=source;
            return true;
        }

        void RestoreSpillway()
        {
            foreach(var top in UpperCells)
            foreach(var e in top.Objects)
                if(e.GetIntProperty(Outlet)==1 && IsBankPool(e,top)) { BankPool=e; return; }
        }

        public bool CanSpill(out Entity bed)
        {
            bed=null;
            var source=BankPool;
            if(source==null || GetEntityCell(source) is not Cell high || high.Level!=WalkLevel.Upper ||
                source.GetPart<LiquidPoolPart>() is not {LiquidId:"water",Volume:>0} ||
                !LiquidSourcePhase.CanDrawWater(this,source) || !LiquidSourceSafety.IsUnmixedPool(this,source)) return false;
            var target=ChannelBelow(high);
            if(target==null || target.GetIntProperty(Outlet)!=2 ||
                target.GetPart<LiquidPoolPart>() is not {LiquidId:"water",Volume:>=0 and <int.MaxValue} ||
                !LiquidSourcePhase.CanDrawWater(this,target) || !LiquidSourceSafety.IsUnmixedSource(this,target,"water")) return false;
            bed=target;
            return true;
        }

        internal void AdvanceSpillway()
        {
            if(!CanSpill(out var bed)) return;
            int turns=BankPool.GetIntProperty(Elapsed)+1;
            BankPool.SetIntProperty(Elapsed,turns<TurnsPerDram ? turns : 0);
            if(turns<TurnsPerDram) return;
            var upper=BankPool.GetPart<LiquidPoolPart>();
            var lower=bed.GetPart<LiquidPoolPart>();
            upper.Volume--;
            lower.Volume++;
            ZoneRenderHooks.MarkCellDirty(GetEntityCell(BankPool),"Spillway");
            ZoneRenderHooks.MarkCellDirty(GetEntityCell(bed),"Spillway");
            Diag.Record("liquid","BankOverflow",BankPool,bed,new {remaining=upper.Volume,received=lower.Volume});
        }
    }
}
