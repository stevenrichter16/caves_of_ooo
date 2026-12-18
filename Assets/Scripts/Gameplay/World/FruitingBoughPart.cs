using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A tree keeps its ordinary timber action. Shaking a branch is separate work.
    // The last picked year belongs to the root cell, so taking down the tree or
    // regenerating an unloaded area cannot supply a second harvest.
    public sealed class FruitingBoughPart : Part, IDescribeQuickWorldState, IInventoryActionReceiptOwner
    {
        public override string Name => "FruitingBough";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        const string Receipt="Windfall.LastGathering", Prefix="ShakeBough|", Product="Starapple";
        internal enum Crown { None, Flowers, Green, Ripe, Picked, Bare }
        public int RootX, RootY;
        public string Grove;
        internal static event Action<Entity,Cell,Cell> Fallen;

        static bool Wilderness(OverworldZoneManager world,Zone zone)
        {
            if (!GrovelandsCompositionPlan.IsWildernessZone(zone?.ZoneID) || world?.WorldMap == null ||
                !world.CachedZones.TryGetValue(zone.ZoneID,out var current) || current != zone) return false;
            var p=WorldMap.FromZoneID(zone.ZoneID);
            return world.WorldMap.GetBiome(p.x,p.y)==BiomeType.Grovelands && world.WorldMap.GetPOI(p.x,p.y)==null
                && !LairStacks.HasSavedColumn(world,zone.ZoneID);
        }

        static bool GrowsHere(int seed,int wx,int wy,int x,int y)
        {
            unchecked
            {
                uint h=(uint)seed;
                h=(h^(uint)wx)*16777619u; h=(h^(uint)wy)*16777619u;
                h=(h^(uint)x)*16777619u; h=(h^(uint)y)*16777619u;
                return (h^(h>>16))%9==0;
            }
        }

        static bool Living(Entity tree,Zone zone) => tree?.BlueprintName=="Tree"
            && tree.HasTag("Vegetation") && !tree.HasTag("Creature") && !tree.HasTag("Wall")
            && tree.GetPart<HarvestablePart>() is {IsTimberChop:true}
            && tree.GetPart<MaterialPart>()?.MaterialID=="Wood"
            && tree.GetPart<PhysicsPart>() is {Solid:true,Takeable:false}
            && tree.GetPart<DestructiblePart>() is {Gone:false,HP:>0,Indestructible:false}
            && WorldResourceActions.Ground(tree,zone);

        static Entity Soil(Cell cell)
        {
            if (cell==null || cell.IsInterior) return null;
            Entity floor=null;
            foreach(var o in cell.Objects)
                if(o.BlueprintName=="Grass")
                {
                    if(floor!=null || o.HasPart<CultivatedSoilPart>() || SecondExplorationActions.Special(o))return null;
                    floor=o;
                }
            return floor;
        }

        // Bind a sparse, stable subset of living wild trees on fresh and restored
        // graphs. Never regenerate a missing tree, advance the RNG or alter terrain.
        internal static void Bind(OverworldZoneManager world,Zone zone)
        {
            if (!Wilderness(world,zone))return;
            var p=WorldMap.FromZoneID(zone.ZoneID);
            var trees=zone.GetReadOnlyEntitiesWithPart<HarvestablePart>();
            for(int i=0;i<trees.Count;i++)
            {
                var tree=trees[i];
                if(tree.BlueprintName!="Tree" || tree.HasPart<FruitingBoughPart>())continue;
                var at=zone.GetEntityCell(tree);
                if(at!=null && GrowsHere(world.WorldSeed,p.x,p.y,at.X,at.Y) && Soil(at)!=null && Living(tree,zone))
                    tree.AddPart(new FruitingBoughPart {RootX=at.X,RootY=at.Y,Grove=zone.ZoneID});
            }
        }

        internal static bool Retain(OverworldZoneManager world,string id)
        {
            if(!GrovelandsCompositionPlan.IsWildernessZone(id) || !world.CachedZones.TryGetValue(id,out var zone))return false;
            foreach(var item in zone.GetReadOnlyEntities())
                if(item.BlueprintName=="Grass" && item.GetIntProperty(Receipt)>0)return true;
            return false;
        }

        internal Crown Stage(Zone zone,out int year)
        {
            year=0;
            var world=WorldLocationContext.For(zone);
            var tree=ParentEntity;
            if (zone==null || zone.ZoneID!=Grove || world?.ActiveZone!=zone || !Wilderness(world,zone)
                || tree?.GetPart<FruitingBoughPart>()!=this || !Living(tree,zone)
                || tree.HasEffect<BurningEffect>() || tree.GetPart<ThermalPart>()?.IsAflame!=false
                || SecondExplorationActions.Special(tree) || LocalPorterReservationPart.Blocks(tree)
                || zone.GetCell(RootX,RootY) is not { } at || zone.GetEntityCell(tree)!=at
                || !WorldResourceActions.DisclosedGroundOccupant(tree,zone,at)
                || Soil(at) is not Entity floor) return Crown.None;
            var now=RegionalWeather.Current(zone,WorldClock.CurrentTick,RegionalWeather.PolicyVersion);
            if (!now.Valid)return Crown.None;
            year=now.Window/RegionalWeather.CycleWindows+1;
            return now.Season switch
            {
                0=>Crown.Flowers, 1=>Crown.Green,
                2=>floor.GetIntProperty(Receipt)>=year ? Crown.Picked : Crown.Ripe,
                _=>Crown.Bare
            };
        }

        public string DescribeState(DescribeContext context)
        {
            if(context?.Owner!=ParentEntity || context==null)return null;
            return Stage(context.Zone,out _) switch
            {
                Crown.Flowers=>"Starapple blossoms. Come back in Gathering for fruit.",
                Crown.Green=>"The starapple is still green. It ripens in Gathering.",
                Crown.Ripe=>"Shake the tree to drop one ripe starapple nearby. No hatchet needed.",
                Crown.Picked=>"The fruit is gone. Check again next Gathering.",
                Crown.Bare=>"A bare starapple tree. It flowers in Flourishing.",
                _=>null
            };
        }

        static readonly (int x,int y,string name)[] offsets={
            (0,1,"south"),(1,1,"southeast"),(-1,1,"southwest"),(1,0,"east"),
            (-1,0,"west"),(0,-1,"north"),(1,-1,"northeast"),(-1,-1,"northwest")};

        bool Clear(Cell at,Cell actor,Entity fruit=null)
        {
            if(at==null || actor==null || at==actor || !at.IsVisible || !at.Explored ||
                Math.Abs(actor.X-at.X)>1 || Math.Abs(actor.Y-at.Y)>1 ||
                at.Objects.Count!=(fruit==null ? 1 : 2) || Soil(at)==null ||
                at.ParentZone.TileState.Get(at.X,at.Y)?.IsEmpty==false || !at.IsPassable())return false;
            return fruit==null || at.Objects.Contains(fruit);
        }

        bool Reach(Entity actor,Zone zone) => WorldResourceActions.Nearby(actor,ParentEntity,zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;
        string Key(int year,int i) => Prefix+ParentEntity.ID+"|"+year+"|"+i;
        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix,StringComparison.Ordinal)==true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            if(Stage(zone,out int year)!=Crown.Ripe || !Reach(actor,zone)
                || !HarvestablePart.CanCreateYield(WorldLocationContext.For(zone).Factory,Product))return true;
            var from=zone.GetEntityCell(actor);
            var list=e.GetParameter<InventoryActionList>("Actions");
            const string label="shake down a starapple";
            for (int i=0;i<offsets.Length;i++)
            {
                var d=offsets[i];
                var to=zone.GetCell(RootX+d.x,RootY+d.y);
                if(!Clear(to,from))continue;
                string key=Key(year,i);
                if(query)
                    list?.AddActionWithHint("ShakeBough",label,key,"One starapple will fall on the grass "+d.name+" of the tree. Pick it up there.",'s',25,time:ActionTime.OneAction);
                else if(key==e.GetStringParameter("Command") && e.GetParameter<Entity>("Item")==ParentEntity &&
                    Shake(actor,zone,year,from,to,e.GetParameter<InventoryTransaction>("InventoryTransaction")))
                {
                    e.Handled=true;
                    return false;
                }
                return true;
            }
            list?.AddDisabled("ShakeBough",label,"no-fall","Step beside a clear patch of grass at the foot of the tree.",'s',25);
            return true;
        }

        bool Shake(Entity actor,Zone zone,int year,Cell from,Cell to,InventoryTransaction tx)
        {
            if(tx==null || !tx.TryClaim(ParentEntity,actor,Prefix))return false;
            var world=WorldLocationContext.For(zone);
            var root=zone.GetCell(RootX,RootY);
            var soil=Soil(root);
            if(soil==null || !tx.TryClaim(soil,actor,Prefix))return false;
            bool had=soil.IntProperties.TryGetValue(Receipt,out int old);
            var apple=world.Factory.CreateEntity(Product);
            bool Same(Crown expected) => ParentEntity!=null && Stage(zone,out var cycle)==expected && year==cycle
                && Soil(root)==soil && zone.GetEntityCell(actor)==from && Reach(actor,zone);
            if(!PreparationActions.Fresh(apple,Product) || !apple.HasPart<FoodPart>() || !Same(Crown.Ripe)
                || !Clear(to,from) || !tx.TryClaim(apple,actor,Prefix))return false;
            tx.Do(()=>soil.IntProperties[Receipt]=year,()=>{
                if(had)soil.IntProperties[Receipt]=old;else soil.IntProperties.Remove(Receipt);
            });
            tx.Do(null,()=>{if(apple.SpatialZone==zone)zone.RemoveEntity(apple);});
            apple.AddPart(new WindfallJuicePart { Grove=zone.ZoneID, X=to.X, Y=to.Y, Year=year });
            if(!zone.AddEntity(apple,to.X,to.Y))return false;
            tx.BeforeCommit(()=> Same(Crown.Picked) && soil.GetIntProperty(Receipt)==year
                && zone.GetEntityCell(apple)==to && WorldResourceActions.Ground(apple,zone) && Clear(to,from,apple));
            tx.AfterCommit(()=>{
                ZoneRenderHooks.MarkCellDirty(root,"Fruit picked");
                ZoneRenderHooks.MarkCellDirty(to,"Fallen fruit");
                MessageLog.Add("A starapple falls onto the grass.");
                Fallen?.Invoke(apple,root,to);
            });
            return true;
        }
    }
}
