using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string LarkspurMarker="Spread.Larkspur";
        public bool HasLarkspur { get; private set; }
        public bool HasLampWalk { get; private set; }

        void RegisterLarkspur(UpperLevelLayout plan,bool lamps)
        {
            HasLarkspur=true;
            HasLampWalk=lamps;
            RegisterSurfaceAccess(plan);
            foreach(var c in surfaceAccess)GenReservedCells.Add(c);
        }

        // Let the established crop, kitchen and hunt layouts go first.
        // Never replace a previous visit or use the encounter's food as stock.
        internal void FinishLarkspur(OverworldZoneManager world)
        {
            if(UpperLayout!=null || ZoneID==KitchenBatchPart.KitchenZoneID)return;
            var e=world.Exploration?.Find(ZoneID);
            if(e?.PlacementEligible!=true)return;
            bool lamps=SpreadFallowBuilder.Eligible(e) && e.Family==SpreadExplorationFamily.None;
            if(!lamps && !(SpreadMeadowBuilder.Eligible(e) && e.Family==SpreadExplorationFamily.SnakeForage))return;
            var site=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,
                lamps ? Formation.Fallow : Formation.FlowerMeadow,e.Topology);
            var stops=new List<Cell>();
            var forage=new List<Cell>();
            foreach(var owner in GetReadOnlyEntities())
            {
                if(!lamps && owner.BlueprintName is "BerryBush" or "Viper")
                    forage.Add(GetEntityCell(owner));
                if(lamps ? owner.HasPart<StairsDownPart>() : owner.BlueprintName=="Crate")
                    stops.Add(GetEntityCell(owner));
            }
            foreach(var at in stops)
                if(lamps ? LampBend(world.Factory,site,at) : HerbWalk(world.Factory,site,at))return;
            var anchors=lamps ? stops : forage;
            if(anchors.Count>0)FitVerges(world.Factory,site,anchors,lamps);
        }

        // Smaller crossings follow existing work rather than requiring a
        // building pad. Keep the gathering patch and the cave landing low.
        void FitVerges(EntityFactory factory,SpreadCompositionPlan site,List<Cell> anchors,bool lamps)
        {
            var open=new bool[Width,Height];
            var bare=new bool[Width,Height];
            var flower=new bool[Width,Height];
            var hedge=new bool[Width,Height];
            for(int y=1;y<Height-1;y++)
            for(int x=1;x<Width-1;x++)
            {
                var c=GetCell(x,y);
                if(c.IsInterior || x==40 && y==12 || c.Objects.Count==0 || c.Occupants.Count!=c.Objects.Count ||
                   c.Objects[0].BlueprintName!="Grass" || TileState.Get(x,y) is { IsEmpty:false })continue;
                bare[x,y]=c.Objects.Count==1;
                hedge[x,y]=c.Objects.Count==2 && c.Objects[1].BlueprintName=="Hedge";
                if(site.IsLawn(x,y) || site.IsApproach(x,y) || GenReservedCells.Contains((x,y)) ||
                   c.Objects[0].GetIntProperty(lamps ? SpreadFallowBuilder.PathKey : SpreadMeadowBuilder.PathKey)!=0)continue;
                flower[x,y]=!lamps && c.Objects.Count==2 && c.Objects[1].BlueprintName=="CharmFlowers";
                open[x,y]=bare[x,y] || flower[x,y];
            }

            var bends=new List<(int rank,int x,int y,int side,int a,int b)>();
            for(int y=5;y<Height-5;y++)
            for(int x=6;x<Width-6;x++)
            {
                if(!bare[x,y] || !open[x,y])continue;
                int distance=Width+Height;
                foreach(var at in anchors)
                    distance=System.Math.Min(distance,System.Math.Abs(at.X-x)+System.Math.Abs(at.Y-y));
                if(distance>(lamps ? 18 : 13))continue;
                int a=x,b=x;
                while(a>3 && x-a<9 && open[a-1,y])a--;
                while(b<Width-4 && b-x<9 && open[b+1,y])b++;
                while(a<=x-3 && (!bare[a-2,y] || !bare[a-1,y] || !bare[a,y]))a++;
                while(b>=x+3 && (!bare[b+2,y] || !bare[b+1,y] || !bare[b,y]))b--;
                if(a>x-3 || b<x+3)continue;
                for(int side=-1;side<=1;side+=2)
                {
                    int edge=y+side,far=y+2*side;
                    if(!open[x,far] || !bare[x,far] || !bare[x,far+side] || !bare[x,far+2*side])continue;
                    if(lamps)
                    {
                        if(!hedge[x,edge] || !hedge[x+1,edge] || !open[x+1,far] ||
                            !open[x-1,far] || !open[x,y-side])continue;
                    }
                    else if(!open[x,edge] || !open[x-1,edge] || !open[x+1,edge])continue;
                    int features=0;
                    for(int i=a+1;i<b;i++)
                    {
                        if(lamps ? hedge[i,edge] : flower[i,y])features++;
                        if(!lamps && (flower[i,edge] || flower[i,y-side]))features++;
                    }
                    if(features<(lamps ? 4 : 6))continue;
                    bends.Add((2*distance-features-(b-a)/2,x,y,side,a,b));
                }
            }
            bends.Sort();
            int attempts=0;
            foreach(var (_,x,y,side,a,b) in bends)
            {
                var plan=new UpperLevelLayout();
                int edge=y+side,far=y+2*side;
                for(int i=a;i<=b;i++)
                {
                    plan.TryAddSurface(i,y,UpperSupport.Solid);
                    if(i==a || i==b)continue;
                    if(open[i,y-side] && (lamps ? hedge[i,edge] : flower[i,y-side] || flower[i,y] || i==x))
                        plan.TryAddSurface(i,y-side,UpperSupport.Solid);
                    if(lamps)
                    {
                        if(i==x || i==x+1)plan.TryAddSurface(i,edge,UpperSupport.Span);
                        if(i>=x-1 && i<=x+2 && open[i,far])plan.TryAddSurface(i,far,UpperSupport.Solid);
                    }
                    else if(open[i,edge] && (flower[i,edge] || flower[i,y] || i>=x-1 && i<=x+1))
                        plan.TryAddSurface(i,edge,UpperSupport.Solid);
                }
                if(!lamps)plan.TryAddSurface(x,far,UpperSupport.Solid);
                if(!plan.TryAddStair(a-1,y,a,y) || !plan.TryAddStair(b+1,y,b,y) ||
                   !plan.TryAddStair(x,far+side,x,far))continue;
                if(OpenLarkspur(factory,site,plan,x,y,lamps,side))return;
                if(++attempts>=10)return;
            }
        }

        // Leave the freight recess on the low side of the house. Arrivals
        // from the lane pass through the dispensary to the flowering bend.
        bool HerbWalk(EntityFactory factory,SpreadCompositionPlan site,Cell bay)
        {
            int x=bay.X,y=bay.Y;
            if(x<11 || x+6>=Width || y<7 || y+5>=Height)return false;
            var plan=new UpperLevelLayout();
            void Row(int dy,int a,int b)
            {
                for(int i=a;i<=b;i++)plan.TryAddSurface(x+i,y+dy,UpperSupport.Solid);
            }
            Row(-5,-1,4);
            Row(-4,-4,5);
            Row(-3,-8,5);
            Row(-2,-8,5);
            Row(-1,-8,4);
            Row(0,-8,-1);
            Row(1,-8,-1);
            Row(2,-8,-1);
            Row(3,-7,-1);
            if(!plan.TryAddStair(x-9,y-3,x-8,y-3) || !plan.TryAddStair(x+5,y-5,x+4,y-5) ||
               !plan.TryAddStair(x-1,y+4,x-1,y+3))return false;
            return OpenLarkspur(factory,site,plan,x,y,false);
        }

        // The old croft has one intact screen. Put the torch on dry ground
        // above the mouth, then turn along the screen and cross into the yard.
        bool LampBend(EntityFactory factory,SpreadCompositionPlan site,Cell stair)
        {
            int x=stair.X,y=stair.Y;
            if(x<2 || x+15>=Width || y<6 || y+4>=Height)return false;
            bool Thorn(int i)=>GetCell(x+i,y).Objects.Exists(o=>o.BlueprintName=="Hedge");
            if(!Thorn(1) || !Thorn(8) || !Thorn(9))return false;
            var plan=new UpperLevelLayout();
            void Row(int dy,int a,int b,UpperSupport support=UpperSupport.Solid)
            {
                for(int i=a;i<=b;i++)plan.TryAddSurface(x+i,y+dy,support);
            }
            Row(-4,8,10);
            Row(-3,7,12);
            Row(-2,7,11);
            Row(-1,7,11);
            Row(0,8,9,UpperSupport.Span);
            Row(1,1,11);
            Row(2,2,10);
            Row(3,5,8);
            if(!plan.TryAddStair(x,y+1,x+1,y+1) || !plan.TryAddStair(x+13,y-3,x+12,y-3) ||
               !plan.TryAddStair(x+3,y+3,x+3,y+2))return false;
            return OpenLarkspur(factory,site,plan,x,y,true);
        }

        bool OpenLarkspur(EntityFactory factory,SpreadCompositionPlan site,UpperLevelLayout plan,int x,int y,bool lamps,int verge=0)
        {
            const WalkLevel top=WalkLevel.Upper;
            var west=GetCell(0,site.WestY);
            if(west.BlocksMovement())return false;
            var lifted=new List<Entity>();
            if(!CheckSpreadGround(site,plan,lamps,lifted))return false;
            if(!lamps && lifted.Count<5)return false;
            var before=SurfaceReach(west,true,true);
            var added=new List<Entity>();
            bool Place(Entity e,int u,int v)
            {
                var to=GetCell(u,v,top);
                if(e==null || to==null || to.Objects.Exists(o=>BuildingBlocks.Flooring(o)==BuildingBlocks.Deck.None &&
                   BuildingBlocks.Roofing(o)==BuildingBlocks.Roof.None) || !AddEntity(e,u,v,top))return false;
                added.Add(e);
                return true;
            }
            bool Put(string name,int i,int j)=>Place(factory.CreateEntity(name),x+i,y+j);
            if(!InstallUpperLevel(plan,false,lifted))return false;
            bool keep=false;
            try
            {
                foreach(var plant in lifted)
                {
                    var c=GetEntityCell(plant);
                    if(!PlaceEntity(plant,GetCell(c.X,c.Y,top)))return false;
                }
                if(verge!=0)
                {
                    if(lamps)
                    {
                        if(!Put("Torch",0,-verge) || !Put("Hatchet",1,2*verge))return false;
                    }
                    else if(!Put("Antidote",0,0))return false;
                }
                else if(lamps)
                {
                    var barrel=factory.CreateEntity("WoodenBarrel");
                    if(barrel?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity("LanternOil"))!=true ||
                       !Place(barrel,x+10,y-4) || !Put("Torch",4,2) || !Put("Hatchet",8,-4))return false;
                }
                else
                {
                    var shelf=factory.CreateEntity("AlchemyShelf");
                    if(shelf?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity("Antidote"))!=true ||
                       !BuildingBlocks.Room(factory,x-7,y,Place,
                           "###-##",
                           "#ffom#",
                           "#ffff|",
                           "######") ||
                       !Place(shelf,x-6,y+1) || !Put("Chair",-5,1) || !Put("Bed",-3,1))return false;
                }
                var first=verge!=0 ? GetCell(x,y,top) : lamps ? GetCell(x+1,y+1,top) : GetCell(x-1,y+2,top);
                if(!CheckSpreadWalk(site,plan,west,before,first))return false;
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)GetCell(c.X,c.Y).Objects[0].SetIntProperty(LarkspurMarker,lamps ? 1 : 2);
                RegisterLarkspur(plan,lamps);
                keep=true;
                return true;
            }
            finally
            {
                if(!keep)UndoSpreadWalk(plan,added,lifted);
            }
        }
    }
}
