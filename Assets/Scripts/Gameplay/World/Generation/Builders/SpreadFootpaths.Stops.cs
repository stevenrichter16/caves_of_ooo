using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Paths worn between places people actually use in a fresh
    /// meadow or croft. A lookout or possible flank can stay unmarked.</summary>
    internal abstract class SpreadWorkingPaths : SpreadFootpaths
    {
        internal const string WearKey="Spread.FootWear";
        readonly List<(int x,int y,string kind)> stops=new List<(int,int,string)>();
        readonly HashSet<int> ends=new HashSet<int>();
        protected int West,East;

        protected void FindStops(Zone z,SpreadCompositionPlan plan,int westY,int eastY)
        {
            MainClearing();
            foreach(var e in z.GetReadOnlyEntities())
            {
                if(e.BlueprintName is not ("Sack" or "StrongBox" or "Crate" or "StairsDown" or "RiverShrine"
                    or "HollowStump" or "BerryBush" or "OverturnedCart" or "Signpost" or "TokenDish"))continue;
                var (x,y)=z.GetEntityPosition(e);
                stops.Add((x,y,e.BlueprintName));
            }

            // Favour working stops in opposite thirds. When one is absent,
            // meet the actual border lane where the two-cell apron begins.
            West=Stop(12,westY,0,22,2,H-3,inward:true);
            East=Stop(68,eastY,54,W-1,2,H-3,inward:true);
            int left=W*plan.WestY+2,right=W*plan.EastY+W-3;
            if(West<0)West=grass[left]?left:Stop(2,westY,0,30,1,H-2,inward:true);
            if(East<0)East=grass[right]?right:Stop(77,eastY,49,W-1,1,H-2,inward:true);
        }

        // Use a real interaction step, on the side facing the route.
        // A diagonal can reach a shrine surrounded by its four reeds.
        protected int Stop(int x,int y,int minX,int maxX,int minY,int maxY,string prefer=null,bool inward=false)
        {
            int dest=-1,best=int.MaxValue;
            int faceX=inward?W/2:x,faceY=inward?H/2:y;
            foreach(var pt in stops)
            {
                if(pt.x<minX||pt.x>maxX||pt.y<minY||pt.y>maxY)continue;
                int rank=Math.Abs(x-pt.x)+Math.Abs(y-pt.y);
                if(pt.kind==prefer)rank-=16;
                else if(pt.kind is "RiverShrine" or "StairsDown" or "StrongBox" or "HollowStump")rank-=5;
                for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++)
                {
                    if(u==0&&v==0)continue;
                    int k=(pt.y+v)*W+pt.x+u;
                    if((uint)k>=grass.Length||!grass[k])continue;
                    int cost=rank*128+2*Math.Abs(pt.x+u-faceX)+Math.Abs(pt.y+v-faceY)+(u*v!=0?6:0);
                    if(cost<best||cost==best&&k<dest){best=cost;dest=k;}
                }
            }
            return dest;
        }

        // Join a supply to the nearest part of the walk, never a second
        // parallel pass to a nominal junction on the far side of a hedge.
        protected void Branch(int stop)
        {
            if(stop<0)return;
            if(path[stop]){ends.Add(stop);return;}
            int closest=int.MaxValue,join=-1;
            for(int k=0;k<path.Length;k++)
            {
                if(!path[k])continue;
                int cost=Math.Abs(k%W-stop%W)+Math.Abs(k/W-stop/W);
                if(cost<closest){join=k;closest=cost;}
            }
            if(Trace(join,stop))ends.Add(stop);
        }

        // Two individually short legs may run back over one another.
        // Remove blind stubs and tiny circuits before reserving turf or
        // moving any flowers. A second way round a stand remains useful.
        protected void FinishWalk(bool through=true)
        {
            if(through){ends.Add(West);ends.Add(East);}
            int[] adjacent=new int[4];
            bool removed;
            do
            {
                removed=false;
                for(int k=0;k<path.Length;k++)
                {
                    if(!path[k]||ends.Contains(k))continue;
                    int n=0;
                    if(path[k-W])adjacent[n++]=k-W;
                    if(path[k+1])adjacent[n++]=k+1;
                    if(path[k+W])adjacent[n++]=k+W;
                    if(path[k-1])adjacent[n++]=k-1;
                    path[k]=false;
                    for(int i=1;i<n;i++)
                    {
                        if(ShortCut(adjacent[0],adjacent[i]))continue;
                        path[k]=true;
                        break;
                    }
                    if(!path[k])removed=true;
                }
            }
            while(removed);
        }

        // Check up to eighteen other steps (a circuit of twenty cells).
        // Mark each visited tile once per search, even in a dense junction.
        readonly int[] seen=new int[W*H];
        readonly Queue<int> frontier=new Queue<int>();
        int stamp;

        bool ShortCut(int from,int to)
        {
            stamp++;
            frontier.Clear();
            void Step(int k)
            {
                if(!path[k]||seen[k]==stamp)return;
                seen[k]=stamp;
                frontier.Enqueue(k);
            }
            Step(from);
            for(int d=0;d<18&&frontier.Count>0;d++)
            {
                for(int count=frontier.Count;count>0;count--)
                {
                    int k=frontier.Dequeue();
                    Step(k-W);Step(k+1);Step(k+W);Step(k-1);
                }
                if(seen[to]==stamp)return true;
            }
            return false;
        }
    }
}
