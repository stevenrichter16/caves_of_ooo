using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public sealed partial class SoddenCompositionPlan
    {
        // The long working face has one plank crossing. In the older
        // workings, shorter opposing cuts leave space to turn around the ends.
        private void ComposePeatCuts()
        {
            bool broad=WestY+EastY<=24;
            int depth=Condition=="high water" ? 1 : 0;
            int Offset(int salt)=>Hash(worldX,worldY,salt)%5-2;
            int dock=broad ? Math.Min(FocalX+1,36+Offset(191)) : Math.Max(FocalX+4,46+Offset(191));
            int top=broad ? 4 : 15;
            int bottom=top+3+depth;
            int load=broad ? bottom+1 : top-1;
            if (broad)
            {
                Cut(8+Offset(193),69+Offset(197),top,bottom);
                Cut(9+Offset(199),31+Offset(211),15,19+depth,true);
                Cut(44+Offset(223),70+Offset(227),17,20+depth);
            }
            else
            {
                Cut(7+Offset(229),24+Offset(233),6,11+depth);
                Cut(29+Offset(239),47+Offset(241),3,6+depth,true);
                Cut(55+Offset(251),71+Offset(257),7,12+depth);
                Cut(16+Offset(263),33+Offset(269),17,20+depth);
                Cut(39+Offset(271),54+Offset(277),top,bottom);
            }
            // The boards replace the peat and liquid. Both banks remain
            // accessible on foot even if the whole crossing burns away.
            for (int y=Math.Min(load,top); y<=Math.Max(load,bottom); y++)
            {
                objects[dock,y]="Duckboard";
                wet[dock,y]=false;
                approach[dock,y]=true;
            }
            objects[dock-1,load]="WovenBasket";
            // The crown occupies the two rows above the trunk. Set it
            // back on the south shore so water never cuts off its crown.
            objects[dock-3,broad ? load+2 : load]="DeadTree";
            ReserveHaul(dock,top,bottom,load);

            // Reeds reclaim the quiet ends of the cuts, in groups that
            // follow the water. Leave the working side of the bank bare.
            for (int y=2;y<=22;y++)
            for (int x=2;x<=77;x++)
            {
                if (objects[x,y]!=null || approach[x,y] || Math.Abs(x-dock)<=3) continue;
                bool end=(wet[x-1,y] || wet[x+1,y]) && Roll(x,y,273)<77;
                bool fringe=wet[x,y-1] && Roll(x/4,y,281)<54 && Roll(x,y,279)<72;
                if (end || fringe)
                {
                    objects[x,y]="Reeds";
                    int dx=wet[x+1,y] ? -1 : wet[x-1,y] ? 1 : 0;
                    int dy=dx==0 ? 1 : 0;
                    for (int i=1;i<=1+Roll(x,y,283)%3;i++)
                    {
                        int u=x+dx*i,v=y+dy*i;
                        if (u<2 || u>77 || v>22 || approach[u,v] || objects[u,v]!=null) break;
                        objects[u,v]="Reeds";
                    }
                }
            }
            for (int y=2;y<=22;y++)
            for (int x=2;x<=77;x++)
                if (objects[x,y]=="Reeds" && objects[x-1,y]!="Reeds" && objects[x+1,y]!="Reeds"
                    && objects[x,y-1]!="Reeds" && objects[x,y+1]!="Reeds") objects[x,y]=null;

            void Cut(int left,int right,int face,int end,bool drained=false)
            {
                for (int x=left; x<=right; x++)
                {
                    objects[x,face]="PeatBank";
                    // A partially drained end leaves one shelf below
                    // the ledge. The exposed peat is reachable from the side.
                    int shelf=drained && x>=right-7 ? 1 : 0;
                    for (int y=face+1+shelf; y<=end; y++)
                    {
                        wet[x,y]=true;
                        objects[x,y]="MirePool";
                    }
                }
            }
        }

        // Find the existing dry routes after cutting. Carving a diagonal
        // through the pools breaks a single trench into shallow fragments.
        private void ReserveHaul(int dock,int top,int bottom,int load)
        {
            // A zero entry is undiscovered. Store the parent's index plus
            // one so the corner (0,0) can also be a parent.
            var parent=new int[Zone.Width*Zone.Height];
            const int middle=12*Zone.Width+40;
            var frontier=new Queue<int>();
            parent[middle]=-1;
            frontier.Enqueue(middle);
            while (frontier.Count>0)
            {
                int at=frontier.Dequeue(), x=at%Zone.Width, y=at/Zone.Width;
                Step(x-1,y,at); Step(x+1,y,at); Step(x,y-1,at); Step(x,y+1,at);
            }
            void Step(int x,int y,int at)
            {
                if (!InBounds(x,y) || objects[x,y]!=null) return;
                int n=y*Zone.Width+x;
                if (parent[n]!=0) return;
                parent[n]=at+1;
                frontier.Enqueue(n);
            }

            Trace(0,WestY); Trace(79,EastY); Trace(NorthX,0); Trace(SouthX,24);
            Trace(FocalX,FocalY);
            Trace(dock,Math.Min(top,load)-1);
            Trace(dock,Math.Max(bottom,load)+1);
            Trace(dock-3,load<top ? load-1 : load+1);
            void Trace(int x,int y)
            {
                int p=y*Zone.Width+x;
                while (p>=0)
                {
                    int cx=p%Zone.Width,cy=p/Zone.Width;
                    for (int u=cx-1;u<=cx+1;u++)
                    for (int v=cy-1;v<=cy+1;v++)
                        if (InBounds(u,v) && objects[u,v]==null) approach[u,v]=true;
                    p=parent[p]-1;
                }
            }
        }
    }
}
