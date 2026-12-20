using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string RillMarker="Spread.Rillway";
        // These are independent of the original Willowbank and Stubble layouts.
        public bool HasRillway {get; private set;}
        public bool HasRushPier {get; private set;}

        void RegisterRillway(UpperLevelLayout plan,bool river)
        {
            HasRillway=true;
            HasRushPier=river;
            RegisterSurfaceAccess(plan);
            foreach(var xy in surfaceAccess)GenReservedCells.Add(xy);
        }

        // All candidates are measured against the populated cells. Never
        // relocate the actual hive, forage, route, reeds or landing below.
        internal void FinishRillway(OverworldZoneManager world)
        {
            if(UpperLayout!=null || ZoneID==KitchenBatchPart.KitchenZoneID)return;
            var e=world.Exploration?.Find(ZoneID);
            if(e?.PlacementEligible!=true || e.Family!=SpreadExplorationFamily.None)return;
            bool river=SpreadRiverMeadowBuilder.Eligible(e);
            if(!river && !SpreadFallowBuilder.Eligible(e))return;
            var p=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,
                river ? Formation.RiverMeadow : Formation.Fallow,e.Topology);
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return;
            var dry=SurfaceReach(west,true,true);
            var free=new bool[Width,Height];
            var path=river ? SpreadRiverMeadowBuilder.PathKey : SpreadFallowBuilder.PathKey;
            for(int y=1;y<Height-1;y++)
            for(int x=1;x<Width-1;x++)
            {
                var c=GetCell(x,y);
                free[x,y]=dry.Contains(c) && !c.IsInterior && c.Occupants.Count==1 && c.Objects.Count==1 &&
                    c.Objects[0].BlueprintName=="Grass" && c.Objects[0].GetIntProperty(path)==0 &&
                    (x!=40 || y!=12) && !p.IsLawn(x,y) && !p.IsApproach(x,y) && !GenReservedCells.Contains((x,y));
            }
            bool Wet(int x,int y)=>GetCell(x,y)?.Objects is {Count:1} ground &&
                ground[0].GetIntProperty(SpreadRiverMeadowBuilder.Channel)>0 &&
                TileState.CoatingTurns(x,y,"water")==ZoneTileState.Permanent;
            bool Plant(int x,int y,string type)=>GetCell(x,y)?.Objects is {Count:2} cells &&
                cells[0].BlueprintName=="Grass" && cells[1].BlueprintName==type;

            var work=new List<RillPlot>();
            var orchards=new List<RillPlot>();
            if(river)
            {
                // Find two adjacent uninterrupted lines across a real channel.
                // The bridge may overhang the reeds on the far shore. A wider
                // bank can carry the water to a second, open river inlet.
                for(int y=4;y<Height-5;y++)
                for(int x=5;x<Width-10;x++)
                {
                    if(!free[x,y] || !free[x+1,y] || !Wet(x,y+1) || !Wet(x+1,y+1))continue;
                    int end=y+1;
                    bool Over(int i)=>Wet(i,end) || Plant(i,end,"Reeds");
                    while(end<Height-2 && Over(x) && Over(x+1))end++;
                    if(end>=Height-2 || end>y+8 || !free[x,end] || !free[x+1,end])continue;
                    // A cross lane to a farm stays open below the shorter arm.
                    for(int offset=5;offset<=9;offset++)
                    {
                        int lip=x+offset;
                        if(lip+10>=Width || !Wet(lip,y+1) || !free[lip,y] || !free[lip-1,y] || !free[lip+1,y])continue;
                        if(Plant(lip+11,y-1,"Wall") || GetCell(lip+11,y-1)?.IsInterior==true)
                            work.Add(new RillPlot(x,y,end,offset,true));
                        work.Add(new RillPlot(x,y,end,offset,false));
                    }
                }
                work.Sort((a,b)=>b.Rank.CompareTo(a.Rank));
            }
            else
            {
                foreach(var obj in GetReadOnlyEntities())
                {
                    if(obj.BlueprintName!="Beehive" || obj.GetPart<HarvestablePart>()?.Harvested!=false)continue;
                    var at=GetEntityCell(obj);
                    for(int d=6;d<=10;d++)
                    {
                        int x=at.X-d,y=at.Y;
                        if(x<7 || y<6 || y+5>=Height || !Plant(x,y,"Hedge") || !Plant(x,y-1,"Hedge"))continue;
                        work.Add(new RillPlot(x,y,0,0,false));
                    }
                }
                // Tuck the fruit run inside a surviving tree belt. Bring one
                // flight down outside the croft on the far side of the hedge.
                for(int y=6;y<Height-5;y++)
                for(int x=7;x<Width-10;x++)
                {
                    if(!Plant(x,y,"Hedge") || !Plant(x+1,y,"Hedge") || !free[x,y+1] || !free[x+1,y+1])continue;
                    int trees=0;
                    for(int i=7;i<=12 && x+i<Width;i++)
                    for(int j=1;j<=4;j++)
                        if(Plant(x+i,y-j,"Tree"))trees++;
                    if(trees>=2)orchards.Add(new RillPlot(x,y,0,trees,false));
                }
                orchards.Sort((a,b)=>b.Rank.CompareTo(a.Rank));
            }

            int tries=0;
            bool Fit(RillPlot main,RillPlot orchard)
            {
                var plan=new UpperLevelLayout();
                var goods=new List<(string name,int x,int y)>();
                bool valid=true;
                void Row(int y,int left,int right,bool bridge=false)
                {
                    for(int x=left;x<=right && valid;x++)
                    {
                        if(!bridge && !free[x,y]){valid=false;return;}
                        var c=GetCell(x,y);
                        if(bridge && (c.IsInterior || c.Occupants.Count!=c.Objects.Count ||
                           !(river ? Wet(x,y) || Plant(x,y,"Reeds") ||
                               c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass" && dry.Contains(c)
                               : Plant(x,y,"Hedge")))){valid=false;return;}
                        if(!plan.TryAddSurface(x,y,bridge ? UpperSupport.Span : UpperSupport.Solid))valid=false;
                    }
                }
                void Step(int u,int v,int dx,int dy)
                {
                    if(!valid)return;
                    var foot=GetCell(u+dx,v+dy);
                    var apron=GetCell(u+2*dx,v+2*dy);
                    valid=foot!=null && apron!=null && dry.Contains(foot) && dry.Contains(apron) &&
                          foot.Occupants.Count==1 && apron.Occupants.Count==1 && plan.TryAddStair(foot.X,foot.Y,u,v);
                }
                if(main!=null && river)
                {
                    int x=main.X,y=main.Y,end=main.End,lip=x+main.Length;
                    // A short opening in the bank keeps the low reed bed
                    // reachable from the inland side of the pier.
                    for(int j=y-3;j<y;j++)
                    {
                        Row(j,x-1,x+2);
                        Row(j,x+3,x+4,true);
                        Row(j,x+5,lip+(j==y-3 ? 1 : 2));
                    }
                    Row(y,x,x+1);
                    Row(y,lip-1,lip+1);
                    for(int j=y+1;j<end;j++)Row(j,x,x+1,true);
                    Row(end,x-2,x+1);
                    Row(end+1,x-1,x+1);
                    if(main.Farm)
                    {
                        Row(y-2,lip+3,lip+5,true);
                        Row(y-1,lip+3,lip+5,true);
                        Row(y-2,lip+6,lip+7);
                        Row(y-1,lip+6,lip+8);
                        Row(y,lip+6,lip+7);
                        Step(lip+8,y-1,1,0);
                    }
                    else Step(lip+2,y-1,1,0);
                    Step(x-1,y-3,-1,0);
                    Step(x-2,end,-1,0);
                    goods.Add(("Waterskin",lip-1,y-2));
                    goods.Add(("WickrushCandle",main.Farm ? lip+7 : x+2,y-2));
                    goods.Add(("WovenBasket",x+1,end+1));
                }
                if(main!=null && !river)
                {
                    int x=main.X,y=main.Y;
                    Row(y-4,x-2,x-1);
                    Row(y-3,x-3,x-1);
                    Row(y-2,x-3,x-1);
                    Row(y-1,x-4,x-1);
                    Row(y,x-4,x-1);
                    Row(y+1,x-4,x-1);
                    Row(y+2,x-3,x-1);
                    Row(y+3,x-2,x-1);
                    Row(y-1,x,x,true);
                    Row(y,x,x,true);
                    Row(y-2,x+1,x+3);
                    Row(y-1,x+1,x+4);
                    Row(y,x+1,x+4);
                    Row(y+1,x+1,x+3);
                    Step(x-4,y-1,-1,0);
                    Step(x+4,y-1,1,0);
                    Step(x-2,y+3,0,1);
                    goods.Add(("Beehive",x-2,y-2));
                    goods.Add(("WovenBasket",x+2,y-2));
                    goods.Add(("Honeycomb",x+3,y-2));
                }
                if(orchard!=null)
                {
                    int x=orchard.X,y=orchard.Y;
                    Row(y-4,x-3,x+4);
                    Row(y-3,x-3,x+5);
                    Row(y-2,x-3,x+5);
                    Row(y-1,x-3,x+4);
                    Row(y,x,x+1,true);
                    Row(y+1,x-1,x+2);
                    Row(y+2,x,x+1);
                    Step(x-1,y+1,-1,0);
                    Step(x+5,y-2,1,0);
                    Step(x,y+2,0,1);
                    goods.Add(("BerryBush",x,y-4));
                    goods.Add(("BerryBush",x+2,y-4));
                    goods.Add(("BerryBush",x+4,y-3));
                    goods.Add(("WovenBasket",x+2,y-1));
                }
                if(!valid || ++tries>10 || !InstallUpperLevel(plan,false))return false;
                var placed=new List<Entity>();
                bool keep=false;
                try
                {
                    foreach(var (name,i,j) in goods)
                    {
                        var item=world.Factory.CreateEntity(name);
                        if(item==null)return false;
                        if(name=="Waterskin")item.GetPart<WaterskinPart>().Charges=0;
                        if(!AddEntity(item,i,j,WalkLevel.Upper))return false;
                        placed.Add(item);
                    }
                    Cell Top(RillPlot a)=>GetCell(a.X,a.Y-(a==orchard ? 2 : river ? 1 : 0),WalkLevel.Upper);
                    if(!CheckSpreadWalk(p,plan,west,dry,Top(main??orchard),main!=null && orchard!=null?Top(orchard):null))return false;
                    if(river && !OpenSpillway(world.Factory,GetCell(main.X+main.Length,main.Y,WalkLevel.Upper)))return false;
                    foreach(var c in UpperCells)
                        if(GetCell(c.X,c.Y).IsFoundation)GetCell(c.X,c.Y).Objects[0].SetIntProperty(RillMarker,river ? 1 : 2);
                    RegisterRillway(plan,river);
                    keep=true;
                    return true;
                }
                finally
                {
                    if(!keep)UndoSpreadWalk(plan,placed,new List<Entity>());
                }
            }

            foreach(var a in work)
            {
                foreach(var b in orchards)
                    if(System.Math.Abs(a.X-b.X)>15 && Fit(a,b))return;
                if(Fit(a,null))return;
                if(tries>=10)return;
            }
            foreach(var b in orchards)if(Fit(null,b) || tries>=10)return;
        }

        sealed class RillPlot
        {
            internal readonly int X,Y,End,Length;
            internal readonly bool Farm;
            internal int Rank=>(Farm ? 100 : 0)+Length*2+End-Y;
            internal RillPlot(int x,int y,int end,int length,bool farm)
            {X=x;Y=y;End=end;Length=length;Farm=farm;}
        }
    }
}
