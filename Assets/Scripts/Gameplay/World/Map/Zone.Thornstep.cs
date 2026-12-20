using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string ThornstepMarker="Spread.Thornstep";
        public bool HasThornstep { get; private set; }

        // Share the surface material with ordinary banks without claiming
        // the original Bellflower or Stubble encounter or editing its tags.
        bool thornstepField;
        public bool HasFallowBank=>HasRillway && !HasRushPier || HasStubble || HasLampWalk || HasThornstep && thornstepField;
        public bool HasMeadowBank=>HasBellflower || HasLarkspur && !HasLampWalk || HasThornstep && !thornstepField;

        void RegisterThornstep(UpperLevelLayout plan,bool field)
        {
            HasThornstep=true;
            thornstepField=field;
            RegisterSurfaceAccess(plan);
            foreach(var at in surfaceAccess)GenReservedCells.Add(at);
        }

        // Only fresh, accepted visits. Work from actual anchors after the hunt,
        // resident, landmark, wildlife and cave placements have settled.
        internal void FinishThornstep(OverworldZoneManager world)
        {
            if(UpperLayout!=null || ZoneID==KitchenBatchPart.KitchenZoneID ||
               !SpreadCompositionPlan.IsWildernessZone(ZoneID))return;
            var entry=world.Exploration?.Find(ZoneID);
            if(entry?.PlacementEligible!=true || entry.Topology==SpreadExplorationTopology.Legacy)return;
            var formation=FormationSelector.For(BiomeType.Spread,ZoneID);
            bool field=formation==Formation.Fallow && entry.Family==SpreadExplorationFamily.HuntThroughCover;
            if(!field && !(formation==Formation.FlowerMeadow && entry.Family==SpreadExplorationFamily.WaysideKitchen))return;
            var p=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,formation,entry.Topology);
            var anchors=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
                if(e.BlueprintName==(field ? "Crate" : "BerryBush"))anchors.Add(GetEntityCell(e));
            foreach(var c in anchors)
            {
                int x=c.X,y=c.Y;
                if(x<9 || x+16>=Width || y<8 || y>=Height-1)continue;
                var layout=new UpperLevelLayout();
                void Row(int j,int a,int b,UpperSupport kind=UpperSupport.Solid)
                {
                    for(int i=a;i<=b;i++)layout.TryAddSurface(x+i,y+j,kind);
                }
                if(field)
                {
                    // A strip of surviving grain inside the croft. Cross the
                    // standing hedge with the crop to reach the loading apron.
                    if(!GetCell(x+1,y-4).Objects.Exists(o=>o.BlueprintName=="Hedge") ||
                       !GetCell(x+4,y-2).Objects.Exists(o=>o.BlueprintName=="Hedge"))continue;
                    Row(-6,4,7);
                    Row(-5,2,9); Row(-4,2,10); Row(-3,2,9);
                    Row(-2,4,5,UpperSupport.Span);
                    Row(-1,-1,8); Row(0,2,7);
                    if(!layout.TryAddStair(x-2,y-1,x-1,y-1) || !layout.TryAddStair(x+11,y-4,x+10,y-4) ||
                       !layout.TryAddStair(x+6,y+1,x+6,y))continue;
                }
                else
                {
                    // Leave the farm approach clear below the flowering bed.
                    // The two sides serve berry picking and drawing water.
                    if(y+7>=Height || !GetCell(x+3,y+1).Objects.TrueForAll(o=>o.BlueprintName=="Grass") ||
                       !GenReservedCells.Contains((x+3,y+1)))continue;
                    Row(-1,-2,1); Row(0,-3,2); Row(1,-4,2); Row(2,-4,2); Row(3,-2,1);
                    Row(1,3,5,UpperSupport.Span); Row(2,3,5,UpperSupport.Span);
                    Row(0,7,13); Row(1,6,13); Row(2,6,12); Row(3,6,12);
                    Row(4,7,13); Row(5,9,12);
                    if(!layout.TryAddStair(x-4,y,x-3,y) || !layout.TryAddStair(x+14,y,x+13,y) ||
                       !layout.TryAddStair(x+11,y+6,x+11,y+5))continue;
                }
                if(FitThornstep(p,world.Factory,layout,x,y,field))return;
            }
            FitFieldEdges(p,world.Factory,field);
        }

        // In tighter crofts the hedge itself determines the length and
        // direction of the bed. Favor a second landing beyond the thorns.
        // In a meadow, follow a stand of live bells to a watering place.
        void FitFieldEdges(SpreadCompositionPlan p,EntityFactory factory,bool field)
        {
            var open=new bool[Width,Height];
            var bare=new bool[Width,Height];
            var stops=new List<(int score,int x,int y,int side,int left,int right,bool bridge)>();
            for(int y=1;y<Height-1;y++)
            for(int x=1;x<Width-1;x++)
            {
                var c=GetCell(x,y);
                if(c.IsInterior || x==40 && y==12 || c.Objects.Count==0 || c.Occupants.Count!=c.Objects.Count ||
                   c.Objects[0].BlueprintName!="Grass" || TileState.Get(x,y) is { IsEmpty:false })continue;
                bare[x,y]=c.Objects.Count==1;
                if(p.IsLawn(x,y) || p.IsApproach(x,y) || GenReservedCells.Contains((x,y)) ||
                   c.Objects[0].GetIntProperty(field ? SpreadFallowBuilder.PathKey : SpreadMeadowBuilder.PathKey)!=0)continue;
                open[x,y]=bare[x,y] || !field && c.Objects.Count==2 && c.Objects[1].BlueprintName=="CharmFlowers";
            }
            bool Hedge(int x,int y)=>GetCell(x,y).Objects.Exists(o=>o.BlueprintName=="Hedge");
            for(int y=4;y<Height-4;y++)
            for(int x=6;x<Width-6;x++)
            for(int side=-1;side<=1;side+=2)
            {
                int row=y+side,edge=row+side;
                if(!open[x,row] || !bare[x,row] || !bare[x-1,row] || !bare[x+1,row])continue;
                int count=0;
                bool valid=true;
                for(int i=x-2;i<=x+2;i++)
                {
                    if(!open[i,row] || !open[i,y]){valid=false;break;}
                    if(field ? Hedge(i,edge) : !bare[i,row] || !bare[i,y])count++;
                }
                if(!valid || count<2)continue;
                // A clear working aisle along the length of the bank.
                int a=x-2,b=x+2;
                while(a>3 && x-a<8 && open[a-1,y])a--;
                while(b<Width-4 && b-x<8 && open[b+1,y])b++;
                while(a<x-2 && (!bare[a-1,y] || !bare[a-2,y] || !bare[a,y]))a++;
                while(b>x+2 && (!bare[b+1,y] || !bare[b+2,y] || !bare[b,y]))b--;
                if(a>=x-2 || b<=x+2)continue;
                bool bridge=field && Hedge(x,edge) && Hedge(x+1,edge)
                    && open[x,edge+side] && open[x+1,edge+side] && open[x+2,edge+side]
                    && bare[x+3,edge+side] && bare[x+4,edge+side];
                int score=count*4+b-a+(bridge?32:0);
                stops.Add((score,x,y,side,a,b,bridge));
            }
            stops.Sort((a,b)=>b.score!=a.score ? b.score.CompareTo(a.score) :
                a.y!=b.y ? a.y-b.y : a.x!=b.x ? a.x-b.x : a.side-b.side);
            int attempts=0;
            foreach(var (_,x,y,side,a,b,bridge) in stops)
            {
                var plan=new UpperLevelLayout();
                for(int i=a;i<=b;i++)
                {
                    plan.TryAddSurface(i,y,UpperSupport.Solid);
                    if(i==a || i==b)continue;
                    if(open[i,y+side] && (i>=x-2 && i<=x+2 || !field || Hedge(i,y+2*side)))
                        plan.TryAddSurface(i,y+side,UpperSupport.Solid);
                    if(i>a+1 && i<b-1 && open[i,y-side])
                        plan.TryAddSurface(i,y-side,UpperSupport.Solid);
                }
                if(!plan.TryAddStair(a-1,y,a,y) || !plan.TryAddStair(b+1,y,b,y))continue;
                if(bridge)
                {
                    int far=y+3*side;
                    for(int i=x;i<=x+1;i++)plan.TryAddSurface(i,y+2*side,UpperSupport.Span);
                    for(int i=x;i<=x+2;i++)plan.TryAddSurface(i,far,UpperSupport.Solid);
                    if(!plan.TryAddStair(x+3,far,x+2,far))continue;
                }
                if(FitThornstep(p,factory,plan,x,y,field,side))return;
                if(++attempts==12)return;
            }
        }


        bool FitThornstep(SpreadCompositionPlan p,EntityFactory factory,UpperLevelLayout plan,int x,int y,bool field,int side=0)
        {
            const WalkLevel top=WalkLevel.Upper;
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return false;
            var lifted=new List<Entity>();
            if(!CheckSpreadGround(p,plan,field,lifted,x,y))return false;
            var before=SurfaceReach(west,true,true);
            var placed=new List<Entity>();
            bool Put(Entity e,int dx,int dy)
            {
                var to=GetCell(x+dx,y+dy,top);
                if(e==null || to==null || to.Objects.Count!=0 || !AddEntity(e,to.X,to.Y,top))return false;
                placed.Add(e);
                return true;
            }
            bool Add(string name,int dx,int dy)=>Put(factory.CreateEntity(name),dx,dy);

            if(!InstallUpperLevel(plan,false,lifted))return false;
            bool keep=false;
            try
            {
                foreach(var e in lifted)
                {
                    var a=GetEntityCell(e);
                    if(!PlaceEntity(e,GetCell(a.X,a.Y,top)))return false;
                }
                if(side!=0)
                {
                    if(!Add("WovenBasket",-1,side))return false;
                    if(field)
                    {
                        if(!Add("RipeCropRow",0,side) || !Add("CropRow",1,side))return false;
                    }
                    else
                    {
                        var empty=factory.CreateEntity("Waterskin");
                        if(empty?.GetPart<WaterskinPart>() is not WaterskinPart vessel)return false;
                        vessel.Charges=0;
                        if(!Add("Cistern",0,side) || !Put(empty,1,side))return false;
                    }
                }
                else if(field)
                {
                    for(int i=4;i<=7;i++)
                        if(!Add("CropRow",i,-6) || !Add(i==6 ? "RipeCropRow" : "CropRow",i,-5))return false;
                    if(!Add("WovenBasket",3,-5) || !Add("Sack",2,0))return false;
                }
                else
                {
                    var skin=factory.CreateEntity("Waterskin");
                    if(skin?.GetPart<WaterskinPart>() is not WaterskinPart bottle)return false;
                    bottle.Charges=0;
                    if(!Add("Cistern",8,0) || !Put(skin,9,0) || !Add("WovenBasket",-2,-1))return false;
                }
                var first=side!=0 ? GetCell(x,y,top) : field ? GetCell(x,y-1,top) : GetCell(x-2,y,top);
                if(!CheckSpreadWalk(p,plan,west,before,first))return false;
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)GetCell(c.X,c.Y).Objects[0].SetIntProperty(ThornstepMarker,field ? 1 : 2);
                RegisterThornstep(plan,field);
                keep=true;
                return true;
            }
            finally
            {
                if(!keep)UndoSpreadWalk(plan,placed,lifted);
            }
        }

        bool CheckSpreadGround(SpreadCompositionPlan p,UpperLevelLayout plan,bool field,List<Entity> lifted,
            int berryX=-1,int berryY=-1)
        {
            foreach(var pair in plan.Supports)
            {
                var (u,v)=pair.Key;
                var c=GetCell(u,v);
                if(c.IsInterior || u==40 && v==12 || c.Objects.Count==0 || c.Occupants.Count!=c.Objects.Count ||
                   c.Objects[0].BlueprintName!="Grass" || TileState.Get(u,v) is {IsEmpty:false})return false;
                if(pair.Value==UpperSupport.Span)
                {
                    if(field ? c.Objects.Count!=2 || c.Objects[1].BlueprintName!="Hedge" : c.Objects.Count!=1)return false;
                    continue;
                }
                if(p.IsLawn(u,v) || p.IsApproach(u,v) || GenReservedCells.Contains((u,v)) ||
                   c.Objects[0].GetIntProperty(field ? SpreadFallowBuilder.PathKey : SpreadMeadowBuilder.PathKey)!=0)return false;
                for(int i=1;i<c.Objects.Count;i++)
                {
                    var e=c.Objects[i];
                    if(field || e.HasPart<SpatialFootprintPart>() ||
                       !(e.BlueprintName=="CharmFlowers" || u==berryX && v==berryY && e.BlueprintName=="BerryBush"))return false;
                    lifted.Add(e);
                }
            }
            return true;
        }

        bool CheckSpreadWalk(SpreadCompositionPlan p,UpperLevelLayout plan,Cell west,HashSet<Cell> before,Cell first,Cell second=null,bool bendWest=false)
        {
            var low=SurfaceReach(west,true,true);
            foreach(var c in before)if(!c.IsFoundation && !low.Contains(c))return false;
            if(!low.Contains(GetCell(79,p.EastY)) || !low.Contains(GetCell(p.NorthX,0)) ||
               !low.Contains(GetCell(p.SouthX,24)) || !low.Contains(GetCell(40,12)))return false;
            foreach(var e in GetReadOnlyEntities())
                if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e)))return false;

            return CheckLandings(plan,low,first,second,bendWest);
        }

        bool CheckLandings(UpperLevelLayout plan,HashSet<Cell> low,Cell first,Cell second=null,bool bendWest=false)
        {
            const WalkLevel top=WalkLevel.Upper;
            if(first==null || first.BlocksMovement())return false;
            var high=SurfaceReach(first,sameLevel:true);
            if(second!=null)
            {
                if(second.BlocksMovement() || high.Contains(second))return false;
                high.UnionWith(SurfaceReach(second,sameLevel:true));
            }
            foreach(var c in UpperCells)
            {
                if(!high.Contains(c) && !c.Objects.Exists(o=>o.BlueprintName=="StoneWall") &&
                   (!c.BlocksMovement() || !high.Contains(GetCell(c.X+1,c.Y,top)) &&
                   !high.Contains(GetCell(c.X-1,c.Y,top)) && !high.Contains(GetCell(c.X,c.Y+1,top)) &&
                   !high.Contains(GetCell(c.X,c.Y-1,top))))return false;
                if(!plan.TryStair(c.X,c.Y,out var f))continue;
                var foot=GetCell(f.x,f.y);
                var apron=StairApproach(f,c.X,c.Y,bendWest);
                var approach=GetCell(apron.x,apron.y);
                if(!high.Contains(c) || !high.Contains(GetCell(2*c.X-f.x,2*c.Y-f.y,top)) ||
                   !low.Contains(foot) || !low.Contains(approach) || foot.Occupants.Count!=1 ||
                   approach.Occupants.Count!=1 || foot.Objects[0].BlueprintName!="Grass" ||
                   approach.Objects[0].BlueprintName!="Grass" || StepDestination(c,f.x,f.y)!=foot ||
                   StepDestination(foot,c.X,c.Y)!=c)return false;
            }
            return true;
        }

        void UndoSpreadWalk(UpperLevelLayout plan,List<Entity> placed,List<Entity> lifted)
        {
            const WalkLevel top=WalkLevel.Upper;
            foreach(var e in placed)RemoveEntity(e);
            RemoveUnoccupiedSurface(plan);
            foreach(var e in lifted)
            {
                var a=GetEntityCell(e);
                if(a.Level==top)PlaceEntity(e,GetCell(a.X,a.Y));
            }
        }
    }
}
