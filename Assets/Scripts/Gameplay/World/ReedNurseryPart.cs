using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// One clutch supported by last year's standing stalks. The margin is
    /// still bog-mire. Rain changes the brood, never the pool's contents.
    public sealed class ReedNurseryPart : Part, IDescribeQuickWorldState, IMenuStatus, IMarksActionCells
    {
        const string Product=HarvestablePart.Kindling, Command="CutRushes", Prefix=Command+"|";
        const string Surveyed="ReedNursery.Surveyed", Species="Reedfrog";
        const int Shore=9, MaxFrogs=2;
        public override string Name => "ReedNursery";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        public int RootX, RootY, LastYear;
        public bool Cut;

        public enum Brood { None, Eggs, Tails, Surfacing, Ready, Open, Stubble }
        internal static event Action<Entity> Emerged;

        // Survey the actual fringe on an old or new map once. Older layouts
        // differ even for the same seed. Anchor the survey on the ground so
        // removing the reeds cannot move a nursery to another plant on load.
        internal static void Bind(OverworldZoneManager world, Zone zone)
        {
            if(zone?.ZoneID!=SoddenDistrictPlan.WorksZoneID || !SoddenDistrict.Eligible(world,zone.ZoneID)
                || !world.Factory.Blueprints.ContainsKey(Species)) return;
            Entity west=null,east=null;
            for(int x=7;x<=35;x++)
            {
                var cell=zone.GetCell(x,Shore);
                if(cell.IsInterior)continue;
                foreach(var e in cell.Objects)
                {
                    if(e.IntProperties.ContainsKey(Surveyed) || e.HasPart<ReedNurseryPart>())return;
                    if(!Stems(e,zone))continue;
                    foreach(var lake in zone.GetCell(x,Shore-1).Objects)
                        if(lake.BlueprintName=="MirePool" && lake.HasPart<LiquidPoolPart>())
                        {
                            west??=e;
                            east=e;
                        }
                }
            }
            void BindStand(Entity owner)
            {
                var cell=zone.GetEntityCell(owner);
                foreach(var e in cell.Objects)
                    if(e.BlueprintName=="Grass")
                    {
                        e.IntProperties[Surveyed]=1;
                        owner.AddPart(new ReedNurseryPart{RootX=cell.X,RootY=cell.Y});
                        return;
                    }
            }
            if(west==null)return;
            BindStand(west);
            if(zone.GetEntityCell(east).X-zone.GetEntityCell(west).X>=4)BindStand(east);
        }

        static bool Stems(Entity e,Zone zone) => e?.BlueprintName=="Reeds" && e.HasTag("Vegetation")
            && e.HasTag("Terrain") && e.GetPart<PhysicsPart>() is {Takeable:false,Solid:false}
            && WorldResourceActions.Ground(e,zone) && !SecondExplorationActions.Special(e)
            && !LocalPorterReservationPart.Blocks(e) && !e.HasPart<HarvestablePart>();

        bool Bank(Zone zone,bool observe)
        {
            var stem=ParentEntity;
            var at=zone.GetCell(RootX,RootY);
            if(at==null || at.IsInterior || RootY!=Shore || stem?.GetPart<ReedNurseryPart>()!=this
                || !Stems(stem,zone) || zone.GetEntityCell(stem)!=at
                || observe && !WorldResourceActions.DisclosedGroundOccupant(stem,zone,at))return false;
            bool anchored=false;
            foreach(var e in at.Objects)
            {
                if(e.HasPart<LiquidPoolPart>() || e.HasPart<CultivatedSoilPart>()
                    || e.HasPart<CropPart>() || e.HasEffect<BurningEffect>() || e.GetPart<ThermalPart>()?.IsAflame==true)return false;
                if(e.BlueprintName=="Grass" && e.GetIntProperty(Surveyed)==1 && !SecondExplorationActions.Special(e))anchored=true;
            }
            if(!anchored)return false;
            var water=zone.GetCell(RootX,RootY-1);
            if(water.IsInterior || !zone.TileState.HasCoating(water.X,water.Y,"bog-mire"))return false;
            bool mire=false;
            foreach(var pool in water.Objects)
            {
                if(pool.GetPart<LiquidPoolPart>() is not { } liquid)continue;
                if(mire || pool.BlueprintName!="MirePool" || liquid.LiquidId!="bog-mire" || liquid.Volume<=0
                    || SecondExplorationActions.Special(pool) || !WorldResourceActions.Ground(pool,zone)
                    || observe && !WorldResourceActions.DisclosedGroundOccupant(pool,zone,water))return false;
                mire=true;
            }
            return mire;
        }

        // A cool bed needs an extra shower. Only count completed local
        // windows in this Flourishing, regardless of time away from home.
        Brood Read(Zone zone,int tick,bool observe,out int year)
        {
            year=0;
            if(zone?.ZoneID!=SoddenDistrictPlan.WorksZoneID || tick<0)return Brood.None;
            var world=WorldLocationContext.For(zone);
            if(world?.ActiveZone!=zone)return Brood.None;
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            if(!now.Valid || now.Season!=0 || !Bank(zone,observe))return Brood.None;
            year=now.Window/RegionalWeather.CycleWindows+1;
            if(LastYear>year || LastYear<0)return Brood.None;
            if(LastYear==year)return Cut ? Brood.Stubble : Brood.Open;
            int hatch=5+(unchecked(world.WorldSeed+RootX+year)&1);
            int rain=0;
            for(int w=now.Window-now.Window%RegionalWeather.WindowsPerSeason;w<now.Window;w++)
                if(RegionalWeather.IsRainWindow(world.WorldSeed,BiomeType.Sodden,w) && ++rain>=hatch)return Brood.Ready;
            if(rain==hatch-1)return Brood.Surfacing;
            return rain>=3 ? Brood.Tails : rain>0 || now.Raining ? Brood.Eggs : Brood.None;
        }

        /// Observed growth only. Never show conditions of an unseen pool.
        public Brood Stage(Zone zone,int tick)=>Read(zone,tick,true,out _);

        static string Guide(Brood state)=>state switch
        {
            Brood.Eggs=>"Reedfrog eggs cling to the old stalks. Leave them through more rain to let them hatch.",
            Brood.Tails=>"Tadpoles wriggle at the roots. Leave the reeds standing for young frogs.",
            Brood.Surfacing=>"A little frog is peeking out. Leave it one more spell of rain.",
            Brood.Ready=>"A young frog needs space on the bank. Leave bare grass beside the reeds.",
            Brood.Open=>"Empty egg cases cling to the reeds.",
            Brood.Stubble=>"Only stubble remains. No frogs will hatch here this year.",
            _=>null
        };
        public string DescribeState(DescribeContext context)=>context?.Owner==ParentEntity
            ? Guide(Stage(context.Zone,WorldClock.CurrentTick)) : null;
        public void AppendMenuStatus(DescribeContext context,List<string> lines)
        {
            if(DescribeState(context) is { } hint)lines.Add(hint);
        }

        // Settlement runs once after a paid turn, never from paint or load.
        // No off-zone catch-up. At most two living reedfrogs in this cut.
        public static void OnPlayerTurnEnd(Zone zone,TurnManager turns)
        {
            if(zone?.ZoneID!=SoddenDistrictPlan.WorksZoneID || turns==null || turns!=TurnManager.Active
                || WorldLocationContext.For(zone)?.ActiveZone!=zone)return;
            var beds=zone.GetReadOnlyEntitiesWithPart<ReedNurseryPart>();
            for(int i=0;i<beds.Count;i++)
            {
                var bed=beds[i].GetPart<ReedNurseryPart>();
                if(bed.Read(zone,turns.TickCount,false,out int year)!=Brood.Ready)continue;
                bed.Emerge(zone,turns,year);
            }
        }

        void Emerge(Zone zone,TurnManager turns,int year)
        {
            var at=zone.GetCell(RootX,RootY);
            if(PlacementCheck.Hazard(zone,at))return;
            int living=0;
            var creatures=zone.GetReadOnlyEntitiesWithPart<BrainPart>();
            for(int i=0;i<creatures.Count;i++)
                if(creatures[i].BlueprintName==Species && ++living>=MaxFrogs)return;
            // Adjacent dry grass only. Never replace a fixture, pile, crop,
            // other traveler or road. A blocked clutch can try again later.
            Cell land=null;
            for(int dx=-1;dx<=1;dx+=2)
            {
                var c=zone.GetCell(RootX+dx,RootY);
                if(c is {IsInterior:false} && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass"
                    && !zone.GenReservedCells.Contains((c.X,c.Y)) && !SecondExplorationActions.Special(c.Objects[0])
                    && !c.BlocksMovement() && !PlacementCheck.Hazard(zone,c))
                {land=c;break;}
            }
            if(land==null)return;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!factory.Blueprints.ContainsKey(Species))return;
            var frog=factory.CreateEntity(Species);
            if(frog?.GetPart<BrainPart>() is not {Passive:true,Wanders:true} || !frog.HasTag("Creature")
                || !zone.CanPlaceFootprint(frog,land.X,land.Y) || !zone.AddEntity(frog,land.X,land.Y))return;
            LastYear=year;
            Cut=false;
            var brain=frog.GetPart<BrainPart>();
            brain.CurrentZone=zone;
            brain.StartingCellX=land.X;
            brain.StartingCellY=land.Y;
            brain.Rng=new Random(unchecked(WorldLocationContext.For(zone).WorldSeed*397 ^ RootX*7919 ^ year));
            turns.AddEntity(frog);
            ZoneRenderHooks.MarkCellDirty(at,"Reedfrog emerged");
            ZoneRenderHooks.MarkCellDirty(land,"Reedfrog landed");
            if(WorldResourceActions.DisclosedGroundOccupant(frog,zone,land) && Stage(zone,turns.TickCount)==Brood.Open)
            {
                MessageLog.Add("A young reedfrog hops out of the reeds.");
                Emerged?.Invoke(ParentEntity);
            }
        }

        public bool OwnsInventoryReceipt(string command)=>command?.StartsWith(Prefix,StringComparison.Ordinal)==true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            bool Reach()=>WorldResourceActions.Nearby(actor,ParentEntity,zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;
            var stage=Read(zone,WorldClock.CurrentTick,true,out var year);
            if(stage is not (Brood.Eggs or Brood.Tails or Brood.Surfacing) || !Reach()
                || actor.GetPart<InventoryPart>() is not { } pack)return true;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!HarvestablePart.CanCreateYield(factory,Product))return true;
            int weight=SiftableStockPart.Weight(factory,Product);
            if(weight<0)return true;
            bool fits=pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+weight<=pack.MaxWeight;
            string key=Prefix+ParentEntity.ID+"|"+year+"|"+stage;
            if(query)
            {
                var list=e.GetParameter<InventoryActionList>("Actions");
                const string label="cut kindling (lose this brood)";
                if(fits)list?.AddActionWithHint(Command,label,key,
                    "Take one handful for 5 campfire fuel. No frogs will hatch here this year.",'k',100,time:ActionTime.OneAction);
                else list?.AddDisabled(Command,label,"pack_full","Make room for "+weight+" lb in your pack.",'k',100);
                return true;
            }
            if(!fits || key!=e.GetStringParameter("Command") || e.GetParameter<Entity>("Item")!=ParentEntity
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !tx.TryClaim(ParentEntity,actor,key))return true;
            var item=factory.CreateEntity(Product);
            if(!PreparationActions.Fresh(item,Product))return true;
            var from=zone.GetEntityCell(actor);
            var at=zone.GetEntityCell(ParentEntity);
            int prior=LastYear;bool wasCut=Cut;
            tx.Do(()=>{LastYear=year;Cut=true;},()=>{LastYear=prior;Cut=wasCut;});
            var receipt=InventoryTransferSnapshot.Capture(pack,item);
            tx.Do(null,receipt.Restore);
            if(!receipt.Apply(()=>pack.AddCraftedUnitWithinCapacity(item,out _)) || !receipt.ClaimChanges(tx,actor,key))return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(()=>Read(zone,WorldClock.CurrentTick,true,out var current)==Brood.Stubble
                && current==year && zone.GetEntityCell(actor)==from && actor.GetPart<InventoryPart>()==pack && Reach());
            tx.AfterCommit(()=>{
                ZoneRenderHooks.MarkCellDirty(at,"Reed stalks cut");
                MessageLog.Add("You take a handful of brush kindling. The brood scatters.");
            });
            e.Handled=true;
            return false;
        }
    }
}
