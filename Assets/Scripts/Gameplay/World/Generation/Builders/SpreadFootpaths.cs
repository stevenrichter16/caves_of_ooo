using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Cold generation scratch space. Callers supply clear ground
    /// with an empty border, then connect stops within the largest clearing.</summary>
    internal abstract class SpreadFootpaths
    {
        protected const int W=Zone.Width,H=Zone.Height;
        protected readonly bool[] grass=new bool[W*H],path=new bool[W*H];
        readonly int[] previous=new int[W*H];
        readonly Queue<int> queue=new Queue<int>();

        // Pick the nearest clear landing, then walk there through actual
        // turf. Never paint a route through the wall of a waysite.
        protected int Near(int x,int y)
        {
            for(int d=0;d<=8;d++)
            for(int v=-d;v<=d;v++)for(int u=-d;u<=d;u++)
            {
                if(Math.Abs(u)+Math.Abs(v)!=d||(uint)(x+u)>=W||(uint)(y+v)>=H)continue;
                int k=(y+v)*W+x+u;
                if(grass[k])return k;
            }
            return -1;
        }

        bool Join(int from,int to)
        {
            if(from<0||to<0)return false;
            Array.Clear(previous,0,previous.Length);
            queue.Clear();queue.Enqueue(from);previous[from]=from;
            void Step(int at,int next)
            {
                if(!grass[next]||previous[next]!=0)return;
                previous[next]=at;queue.Enqueue(next);
            }
            while(queue.Count>0&&previous[to]==0)
            {
                int k=queue.Dequeue();
                int dx=to%W-k%W,dy=to/W-k/W;
                int h=dx>=0?1:-1,v=dy>=0?W:-W;
                // Follow the diagonal in short stair steps where space permits.
                bool horizontal=Math.Abs(dx)*(Math.Abs(to/W-from/W)+1)>=Math.Abs(dy)*(Math.Abs(to%W-from%W)+1);
                Step(k,k+(horizontal?h:v));Step(k,k+(horizontal?v:h));
                Step(k,k-h);Step(k,k-v);
            }
            if(previous[to]==0)return false;
            for(int k=to;k!=from;k=previous[k])path[k]=true;
            path[from]=true;
            return true;
        }

        protected bool Trace(params int[] stops)
        {
            for(int i=1;i<stops.Length;i++)if(!Join(stops[i-1],stops[i]))return false;
            return true;
        }

        // The dry border flood admits diagonal travel and non-solid
        // shrubs. A footpath needs shared sides and clear grass all the
        // way through, including beside enclosed ruins.
        protected void MainClearing()
        {
            int label=0,biggest=0,size=0;
            for(int i=0;i<grass.Length;i++)
            {
                if(!grass[i]||previous[i]!=0)continue;
                int count=0;
                label++;
                void Visit(int k)
                {
                    if(!grass[k]||previous[k]!=0)return;
                    previous[k]=label;queue.Enqueue(k);count++;
                }
                Visit(i);
                while(queue.Count>0)
                {
                    int k=queue.Dequeue();
                    Visit(k-1);Visit(k+1);Visit(k-W);Visit(k+W);
                }
                if(count>size){size=count;biggest=label;}
            }
            for(int i=0;i<grass.Length;i++)if(previous[i]!=biggest)grass[i]=false;
        }

        protected void Mark(Zone zone,string key,bool reserve,int wear=0)
        {
            for(int k=0;k<path.Length;k++)
            {
                if(!path[k])continue;
                int mask=(path[k-W]?1:0)|(path[k+1]?2:0)|(path[k+W]?4:0)|(path[k-1]?8:0);
                foreach(var e in zone.GetCell(k%W,k/W).Occupants)
                {
                    if(e.BlueprintName!="Grass")continue;
                    e.SetIntProperty(key,mask);
                    if(wear!=0)e.SetIntProperty(SpreadWorkingPaths.WearKey,wear);
                    break;
                }
                if(reserve)zone.GenReservedCells.Add((k%W,k/W));
            }
        }
    }
}
