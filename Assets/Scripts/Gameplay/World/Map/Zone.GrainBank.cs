using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // The save reader creates the floors before reading entity bodies.
        // Rebuild once the underlying grass has its saved material marker.
        void RestoreSurfaceAccess()
        {
            if (UpperLayout == null || surfaceAccess != null) return;
            foreach (var pair in UpperLayout.Supports)
            {
                if (pair.Value != UpperSupport.Solid) continue;
                var ground = GetCell(pair.Key.x, pair.Key.y);
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(PollenMarker) is >=1 and <=4)
                {
                    RegisterPollen(UpperLayout,(PollenSite)ground.Objects[0].GetIntProperty(PollenMarker));
                    return;
                }
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(HaywaterMarker) is >=1 and <=4)
                {
                    RegisterHaywater(UpperLayout,(HaywaterSite)ground.Objects[0].GetIntProperty(HaywaterMarker));
                    if(HasRushPier)RestoreSpillway();
                    return;
                }
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(BridleMarker) is >=1 and <=5)
                {
                    RegisterBridleway(UpperLayout,(BridleSite)ground.Objects[0].GetIntProperty(BridleMarker));
                    return;
                }
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(RillMarker) is 1 or 2)
                {
                    RegisterRillway(UpperLayout,ground.Objects[0].GetIntProperty(RillMarker)==1);
                    if(HasRushPier)RestoreSpillway();
                    return;
                }
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(LarkspurMarker) is 1 or 2)
                {
                    RegisterLarkspur(UpperLayout,ground.Objects[0].GetIntProperty(LarkspurMarker)==1);
                    return;
                }
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(ThornstepMarker) is 1 or 2)
                {
                    RegisterThornstep(UpperLayout,ground.Objects[0].GetIntProperty(ThornstepMarker)==1);
                    return;
                }
                if(ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(WaypostMarker) is 1 or 2)
                {
                    RegisterWaypost(UpperLayout,ground.Objects[0].GetIntProperty(WaypostMarker)==2);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(FarmsteadMarker) is 1 or 2)
                {
                    RegisterFarmstead(UpperLayout,ground.Objects[0].GetIntProperty(FarmsteadMarker));
                    return;
                }
                if (ground.Objects.Count==1 && RimBankFoundation(ground,ground.Objects[0]))
                {
                    RegisterSurfaceAccess(UpperLayout,rimBank:true);
                    return;
                }
                if (ground.Objects.Count==1 && ProduceFoundation(ground,ground.Objects[0]))
                {
                    RegisterSurfaceAccess(UpperLayout,produce:true);
                    return;
                }
                if (ground.Objects.Count==1 && SkyFoundation(ground,ground.Objects[0]))
                {
                    RegisterSurfaceAccess(UpperLayout,sky:true);
                    return;
                }
                if (ground.Objects.Count==1 && WoodFoundation(ground,ground.Objects[0]))
                {
                    RegisterSurfaceAccess(UpperLayout,wood:true);
                    return;
                }
                if (ground.Objects.Count==1 && SprayFoundation(ground,ground.Objects[0]))
                {
                    RegisterSurfaceAccess(UpperLayout,gorge:true);
                    RestoreSpillway();
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(WillowMarker)>0)
                {
                    RegisterSurfaceAccess(UpperLayout,river:true);
                    RestoreSpillway();
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(StubbleMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,stubble:true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(MeadowMarker)!=0)
                {
                    RegisterSurfaceAccess(UpperLayout,meadow:true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(HeadgateMarker)!=0)
                {
                    RegisterSurfaceAccess(UpperLayout,headgate:true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(LoamMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,loam:true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(SpringMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,spring:true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(SporeMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,spore:true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(FenMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,fen:true);
                    return;
                }
                if (FirebreakFoundation(ground))
                {
                    RegisterSurfaceAccess(UpperLayout,firebreak:true);
                    return;
                }
                if (ground.Objects.Count==1 && WaystationFoundation(ground,ground.Objects[0]))
                {
                    RegisterSurfaceAccess(UpperLayout,station:ground.Objects[0].GetIntProperty(StationMarker));
                    return;
                }
                if (DuneFoundation(ground))
                {
                    RegisterSurfaceAccess(UpperLayout,dune:true);
                    return;
                }
                if (ground.Objects.Count > 0 && ground.Objects[0]?.GetIntProperty(PorticoMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,portico:true);
                    return;
                }
                if (ground.Objects.Count > 0 && ground.Objects[0]?.GetIntProperty(SaltMarker)>0)
                {
                    StrandlineKind=ground.Objects[0].GetIntProperty(ShoreMarker);
                    RegisterSurfaceAccess(UpperLayout,salt:true);
                    return;
                }
                if (ground.Objects.Count > 0 && ground.Objects[0]?.GetIntProperty(CopseMarker)>0)
                {
                    RegisterSurfaceAccess(UpperLayout,copse:true);
                    return;
                }
                if (ground.Objects.Count > 0 && ground.Objects[0]?.GetIntProperty(RimMarker) == 1)
                {
                    RegisterSurfaceAccess(UpperLayout,peat:true);
                    return;
                }
                if (ground.Objects.Count > 0 && ground.Objects[0]?.GetIntProperty(TrestleMarker) == 1)
                {
                    RegisterSurfaceAccess(UpperLayout, true);
                    return;
                }
                if (ground.Objects.Count==1 && ground.Objects[0].GetIntProperty(GleanMarker)==1)
                {
                    RegisterSurfaceAccess(UpperLayout,glean:true);
                    return;
                }
                if (ground.Objects.Count > 0 &&
                    ground.Objects[0]?.GetIntProperty(SpreadGrainBankBuilder.Turf) == 1)
                {
                    RegisterSurfaceAccess(UpperLayout);
                    return;
                }
            }
        }

        public bool HasGrainBank { get; private set; }
        HashSet<(int x,int y)> surfaceAccess;

        // Keep the same approach clear on generation, placement and reload.
        internal static (int x,int y) StairApproach((int x,int y) foot,int x,int y,bool bendWest)
            => bendWest && foot.x<x ? (foot.x,foot.y-1) : (2*foot.x-x,2*foot.y-y);

        void RegisterSurfaceAccess(UpperLevelLayout plan, bool causeway = false, bool peat = false, bool copse = false, bool salt = false, bool portico = false, bool dune = false, int station = 0, bool firebreak = false, bool fen = false, bool spore = false, bool spring = false, bool loam = false, bool headgate = false, bool meadow = false, bool stubble = false, bool river = false, bool gorge = false, bool wood = false, bool sky = false, bool rimBank = false, bool produce = false, bool glean = false)
        {
            HasCauseway=causeway;
            HasSaltShelf=salt;
            HasMossreach=fen;
            HasSporewalk=spore;
            HasSpringwell=spring;
            HasHeadgate=headgate;
            HasBellflower=meadow;
            HasStubble=stubble;
            HasWillowbank=river;
            HasSprayfall=gorge;
            HasHeartwood=wood;
            HasProducePorch=produce;
            HasSkycup=sky;
            HasSuncut=rimBank && OverwritCompositionPlan.RimFormation(ZoneID)==OverwritFormation.DryRim;
            HasWayside=rimBank && OverwritCompositionPlan.RimFormation(ZoneID)==OverwritFormation.PilgrimageRim;
            HasGreenfold=rimBank && !HasSuncut && !HasWayside;
            HasLoamyard=loam;
            HasFirebreak=firebreak;
            StationKind=station;
            HasDunePass=dune;
            HasPortico=portico;
            HasGleanbank=glean;
            HasGrainBank=!HasBridleway && !HasRillway && !HasLarkspur && !HasThornstep && !HasWaypost && !glean && !produce && !rimBank && !sky && !causeway && !peat && !copse && !salt && !portico && !dune && !HasWaystation && !firebreak && !fen && !spore && !spring && !loam && !headgate && !meadow && !stubble && !river && !gorge && !wood;
            HasCopseWalk=copse;
            HasPeatRim=peat;
            surfaceAccess=new HashSet<(int,int)>();
            foreach(var pair in plan.Supports)
            {
                var (x,y)=pair.Key;
                // No permanent walls across the work surface or its approaches.
                // Loose goods and temporary occupants can still use every tile.
                surfaceAccess.Add(pair.Key);
                if(!plan.TryStair(x,y,out var foot)) continue;
                int dx=foot.x-x,dy=foot.y-y;
                surfaceAccess.Add((x-dx,y-dy));
                surfaceAccess.Add(foot);
                surfaceAccess.Add(StairApproach(foot,x,y,Pollen==PollenSite.Grain));
            }
        }

        internal bool KeepsSurfaceAccess(Cell cell,Entity owner)
        {
            if (surfaceAccess==null || owner.HasTag("Creature") || !surfaceAccess.Contains((cell.X,cell.Y))) return true;
            return !owner.HasTag("Solid") && owner.GetPart<PhysicsPart>()?.Solid!=true
                && !owner.HasPart<DoorPart>() && !owner.HasPart<SealedLibraryBarrierPart>();
        }

        // Static generation transaction. PlaceEntity preserves identity, tag indices,
        // container contents and the turn list. The player is not in this zone yet.
        internal bool TryRaiseGrainBank(UpperLevelLayout plan,List<Entity> beds,Entity swap,
            Entity ripe,Entity sack,int x,int y,SpreadCompositionPlan field)
        {
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return false;
            var before=SurfaceReach(origin);
            var moves=new List<(Entity owner,Cell from)>();
            var oldRow=GetEntityCell(ripe);
            var newRow=GetEntityCell(swap);
            if(!InstallUpperLevel(plan,false,beds)) return false;

            bool Put(Entity e,Cell to)
            {
                var from=GetEntityCell(e);
                if(from==null || to==null || !PlaceEntity(e,to)) return false;
                moves.Add((e,from));
                return true;
            }
            bool accepted=false;
            try
            {
                foreach(var bed in beds)
                {
                    var c=GetEntityCell(bed);
                    if(!Put(bed,bed==swap ? oldRow : GetCell(c.X,c.Y,WalkLevel.Upper))) return false;
                }
                if(!Put(ripe,GetCell(newRow.X,newRow.Y,WalkLevel.Upper)) ||
                    sack!=null && !Put(sack,GetCell(x-3,y-2,WalkLevel.Upper))) return false;
                var reached=SurfaceReach(origin);
                if(!reached.Contains(GetCell(0,field.WestY)) || !reached.Contains(GetCell(Width-1,field.EastY)))
                    return false;
                foreach(var e in GetReadOnlyEntities())
                    if(e.HasPart<StairsDownPart>() && !reached.Contains(GetEntityCell(e))) return false;
                // Cardinal edges and stairs are reversible. No existing route
                // or exit may become an island when its original grass is filled.
                foreach(var cell in before)
                    if(!cell.IsFoundation && !reached.Contains(cell)) return false;
                foreach(var cell in UpperCells)
                {
                    if(!cell.BlocksMovement() && !reached.Contains(cell)) return false;
                    if(plan.TryStair(cell.X,cell.Y,out var foot) &&
                        (!reached.Contains(GetCell(foot.x,foot.y)) || !reached.Contains(cell))) return false;
                }
                bool CanUse(Entity e)
                {
                    var at=GetEntityCell(e);
                    return at?.Level==WalkLevel.Upper &&
                        (reached.Contains(GetCell(at.X-1,at.Y,at.Level)) || reached.Contains(GetCell(at.X+1,at.Y,at.Level)) ||
                         reached.Contains(GetCell(at.X,at.Y-1,at.Level)) || reached.Contains(GetCell(at.X,at.Y+1,at.Level)));
                }
                if(!CanUse(ripe) || sack!=null && !CanUse(sack)) return false;
                RegisterSurfaceAccess(plan);
                foreach(var point in surfaceAccess) GenReservedCells.Add(point);
                foreach(var pair in plan.Supports)
                {
                    var c=GetCell(pair.Key.x,pair.Key.y);
                    c.Objects[0].SetIntProperty(SpreadGrainBankBuilder.Turf,1);
                }
                accepted=true;
                return true;
            }
            finally
            {
                if(!accepted)
                {
                    foreach(var pair in plan.Supports) GetCell(pair.Key.x,pair.Key.y).IsFoundation=false;
                    for(int i=moves.Count-1;i>=0;i--) PlaceEntity(moves[i].owner,moves[i].from);
                    upper=null;
                    UpperLayout=null;
                }
            }
        }

        // A conservative floor proof. Do not count diagonal squeezes, opening
        // doors, attacking a creature or moving the sack as a way in or out.
        HashSet<Cell> SurfaceReach(Cell start, bool dry = false, bool groundOnly = false, bool sameLevel = false)
        {
            var seen=new HashSet<Cell>{start};
            var pending=new Queue<Cell>();
            pending.Enqueue(start);
            while(pending.Count!=0)
            {
                var cell=pending.Dequeue();
                void Visit(int x,int y)
                {
                    var dest=StepDestination(cell,x,y);
                    if(dest==null || seen.Contains(dest) || dest.BlocksMovement()) return;
                    if(sameLevel && dest.Level!=start.Level || groundOnly && dest.Level!=WalkLevel.Ground) return;
                    if(dry && dest.Level==WalkLevel.Ground && TileState.Get(x,y) is { IsEmpty:false }) return;
                    seen.Add(dest);
                    pending.Enqueue(dest);
                }
                Visit(cell.X-1,cell.Y);
                Visit(cell.X+1,cell.Y);
                Visit(cell.X,cell.Y-1);
                Visit(cell.X,cell.Y+1);
            }
            return seen;
        }

    }
}
