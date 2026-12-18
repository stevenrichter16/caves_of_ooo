using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // Floating roots support a step above the pool. The pool and its real
    // volume, coating, conductivity and ordinary shore access all stay put.
    public sealed class FirmMirePart : Part, IDescribeQuickWorldState, IMenuStatus
    {
        const string Shelter=SoddenDistrictPlan.StopZoneID;
        const string Mire="bog-mire";
        const int Lane=53, North=3, South=6;
        public const int Capacity=48;
        public override string Name=>"FirmMire";
        public ReaderScope Scope=>ReaderScope.Both;
        public int Order=>37;
        public int X,Y;
        internal int Row=>Y-North;
        public bool Raised,Soft;
        // A receipt only for an occupant who actually stepped onto this mat.
        // When weather or burden changes they can still finish either way.
        public string Walker;

        static bool IsPool(Entity owner)=>owner?.BlueprintName=="MirePool" && owner.HasTag("Terrain")
            && owner.GetPart<PhysicsPart>() is {Solid:false, Takeable:false}
            && owner.GetPart<DestructiblePart>() is {Gone:false,HP:>0}
            && owner.GetPart<LiquidPoolPart>() is {LiquidId:Mire}
            && owner.GetPart<TileStateSourcePart>() is {EffectiveCoating:Mire}
            && !owner.HasPart<FiniteLiquidFilmPart>() && !owner.HasPart<HarvestablePart>();

        internal static void Bind(OverworldZoneManager world,Zone zone)
        {
            if(zone?.ZoneID!=Shelter || !SoddenDistrict.Eligible(world,Shelter))return;
            // Generation reservations are transient. Check the authored pool
            // and its actual surviving source on both fresh and loaded maps.
            var plan=SoddenDistrictPlan.Create(Shelter,world.WorldSeed);
            for(int y=North;y<=South;y++)
            {
                var c=zone.GetCell(Lane,y);
                if(c.IsInterior || !plan.IsWet(Lane,y) || plan.IsApproach(Lane,y) || plan.RoleAt(Lane,y)!=null)continue;
                Entity bed=null,pool=null;
                foreach(var e in c.Objects)
                {
                    if(e.BlueprintName=="Grass")bed=e;
                    if(!e.HasPart<LiquidPoolPart>())continue;
                    if(pool!=null){pool=null;break;}
                    pool=e;
                }
                if(bed==null || bed.GetIntProperty("FirmMire.Surveyed")!=0 || !IsPool(pool)
                    || pool.HasPart<FirmMirePart>() || SecondExplorationActions.Special(pool))continue;
                bed.IntProperties["FirmMire.Surveyed"]=1;
                pool.AddPart(new FirmMirePart{X=Lane,Y=y});
            }
        }

        static bool Season(Zone zone,int tick)
        {
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            return now.Valid && now.Season==3 && !now.Raining && now.Window%RegionalWeather.WindowsPerSeason>0
                && !RegionalWeather.IsRainWindow(WorldLocationContext.For(zone).WorldSeed,BiomeType.Sodden,now.Window-1);
        }

        bool InPlace(Cell cell)=>cell!=null && cell.ParentZone.ZoneID==Shelter && X==Lane && X==cell.X && Y==cell.Y
            && Y>=North && Y<=South && !cell.IsInterior && IsPool(ParentEntity)
            && ParentEntity.GetPart<LiquidPoolPart>().Volume>0
            && cell.ParentZone.GetEntityCell(ParentEntity)==cell;

        // Four indexed owners, never a walk over the map. No new mat through
        // cargo, actors, structures, a drained cut or a broken stretch of bank.
        public static void Reconcile(Zone zone,int tick)
        {
            if(zone?.ZoneID!=Shelter || WorldLocationContext.For(zone)?.ActiveZone!=zone)return;
            var beds=zone.GetReadOnlyEntitiesWithPart<FirmMirePart>();
            if(beds.Count==0)return;
            bool active=Season(zone,tick),occupied=false,complete=beds.Count==South-North+1;
            for(int i=0;i<beds.Count;i++)
            {
                var p=beds[i].GetPart<FirmMirePart>();
                var c=zone.GetEntityCell(beds[i]);
                if(!p.InPlace(c)){complete=false;continue;}
                bool grass=false,standing=false;
                foreach(var o in c.Occupants)
                {
                    if(o==beds[i])continue;
                    if(o.BlueprintName=="Grass" && o.GetIntProperty("FirmMire.Surveyed")==1
                        && !o.HasPart<CultivatedSoilPart>()){grass=true;continue;}
                    occupied=true;
                    if(o.ID==p.Walker)standing=true;
                }
                if(!standing)p.Walker=null;
                if(!grass || beds[i].HasEffect<BurningEffect>() || beds[i].GetPart<ThermalPart>()?.IsAflame==true
                    || LocalPorterReservationPart.Blocks(beds[i]) || SecondExplorationActions.Special(beds[i]))complete=false;
            }
            for(int i=0;i<beds.Count;i++)
            {
                var p=beds[i].GetPart<FirmMirePart>();
                var c=zone.GetEntityCell(beds[i]);
                bool raised=p.InPlace(c) && (occupied ? p.Raised : active && complete);
                bool soft=raised && (!active || !complete);
                if(p.Raised==raised && p.Soft==soft)continue;
                p.Raised=raised;p.Soft=soft;
                if(!raised)p.Walker=null;
                if(c==null)continue;
                ZoneRenderHooks.MarkCellDirty(c,"Mire footing");
                for(int d=-1;d<=1;d+=2)ZoneRenderHooks.MarkCellDirty(zone.GetCell(c.X,c.Y+d),"Mire join");
            }
        }

        public static FirmMirePart At(Cell cell,bool observed=true)
        {
            if(cell?.ParentZone?.ZoneID!=Shelter || cell.X!=Lane || cell.Y<North || cell.Y>South
                || observed && !CellStatusReadout.IsDisclosedCell(cell.ParentZone,cell))return null;
            foreach(var owner in cell.Objects)
                if(owner.GetPart<FirmMirePart>() is {Raised:true} p && p.InPlace(cell)
                    && (!observed || owner.GetPart<RenderPart>() is {Visible:true}))return p;
            return null;
        }

        static long Burden(Entity actor,int proposed)
        {
            long carried=actor.GetPart<InventoryPart>()?.GetCarriedWeight()??0;
            var load=DragSystem.GetDragged(actor);
            return carried+Math.Max(0,proposed)+(load==null ? 0 : Math.Max(0,DragRules.WeightOf(load)));
        }

        bool Supports(Entity actor,Cell origin,int proposed,out long burden)
        {
            burden=0;
            if(actor==null || !actor.HasTag("Creature"))return false;
            if(!Soft)
            {
                burden=Burden(actor,proposed);
                if(burden<=Capacity)return true;
            }
            // Only a real step from a still-supported square can continue.
            return proposed==0 && !string.IsNullOrEmpty(actor.ID) && At(origin,false) is { } previous
                && previous.Walker==actor.ID && previous.ParentEntity.SpatialZone==ParentEntity.SpatialZone;
        }

        internal static bool Contact(Entity pool,Entity actor,Cell cell,Cell from)
        {
            if(pool?.GetPart<FirmMirePart>() is not {Raised:true} mat || !mat.InPlace(cell))return false;
            bool carried=mat.Supports(actor,from,0,out _);
            if(actor.HasTag("Creature"))mat.Walker=carried?actor.ID:null;
            return carried;
        }

        internal static bool Safe(Cell cell,Entity actor,int proposed=0)
            => actor!=null && At(cell,false) is { } mat
                && mat.Supports(actor,cell.ParentZone.GetEntityCell(actor),proposed,out _);

        internal static string Read(Cell cell,Entity viewer)
        {
            var mat=At(cell);
            if(mat==null)return null;
            if(viewer==null)return mat.Soft?"Softening roots. Use the bank.":$"Firm roots over mire. Load limit {Capacity} lb.";
            bool safe=mat.Supports(viewer,cell.ParentZone.GetEntityCell(viewer),0,out long load);
            if(mat.Soft)return safe?"Roots are sinking. Finish crossing now.":"Sinking roots. Go around or get mire-soaked.";
            if(!safe)return $"Load {load} lb. Roots hold {Capacity} lb. Go around or wade through mire.";
            if(load>Capacity)return "Finish crossing. Too heavy to return dry.";
            return $"Firm roots. {load}/{Capacity} lb. You can cross dry.";
        }

        public string DescribeState(DescribeContext context)
            => context?.Owner==ParentEntity ? Read(context.Cell,context.Viewer) : null;
        public void AppendMenuStatus(DescribeContext context,List<string> lines)
        {
            if(DescribeState(context) is { } advice)lines.Add(advice);
        }
    }
}
