using System;

namespace CavesOfOoo.Core
{
    public sealed partial class SoddenCompositionPlan
    {
        internal UpperLevelLayout CopseWalk { get; private set; }
        internal (int x,int y) TimberLoad { get; private set; }
        internal int WalkAxis { get; private set; }
        internal bool WorkStage { get; private set; }

        // A line of drowned trees leads out to a knoll. In the second
        // formation the old channel widens between two clumps of dead wood.
        // Leave room to pass the cutting on foot at the foot of either bank.
        private void ComposeCopse()
        {
            WorkStage=(Hash(worldX,worldY,301)&1)==0;
            int axis=37+(Hash(worldX,worldY,303)+6)%8;
            WalkAxis=axis;
            int edge=WorkStage ? axis+5+Hash(worldX,worldY,306)%2
                : axis-16-Hash(worldX,worldY,306)%4;
            int side=WorkStage ? 1 : -1, row=WorkStage ? 7 : 6;
            var layout=new UpperLevelLayout();
            bool Put(int x,int y,bool turf=false)
                => layout.TryAddSurface(x,y,turf ? UpperSupport.Solid : UpperSupport.Span);

            if (WorkStage)
            {
                // The two landings are solid. The whole sawing floor stands
                // above water, including the space directly under both loads.
                int rear=4+Hash(worldX,worldY,311)%2;
                int west=axis-3-Hash(worldX,worldY,312)%2;
                for(int x=west;x<edge;x++)
                {
                    int first=x>=axis+4 ? 7 : x<axis || x>=axis+2 ? 5 : rear;
                    int last=x>=axis+4 || x<axis-2 ? 7 : 8;
                    for(int y=first;y<=last;y++) if (!Put(x,y)) return;
                }
                if (!Put(edge,row,true)) return;
                TimberLoad=(axis-2,6);
            }
            else
            {
                int width=10+Hash(worldX,worldY,309)%3;
                for(int k=0;k<width;k++)
                {
                    int end=Math.Min(k,width-1-k);
                    int back=end<2 ? 5 : k>=3 && k<width/2+1 ? 3 : 4;
                    int front=end==0 || k>=width-3 ? 7 : k>=2 && k<6 ? 9 : 8;
                    for(int y=back;y<=front;y++)
                        if (!Put(edge+k,y,true)) return;
                }
                for(int x=edge+width;x<=axis;x++) if (!Put(x,row)) return;
                for(int y=row+1;y<=8;y++) if (!Put(axis,y)) return;
                TimberLoad=(edge+width/2,row-1);
            }
            if(!Put(axis,9,true) || !layout.TryAddStair(axis,10,axis,9) ||
                !layout.TryAddStair(edge+side,row,edge,row)) return;
            CopseWalk=layout;

            double Oval(int x,int y,int cx,int cy,int w,int h)
            {
                double dx=(double)(x-cx)/w,dy=(double)(y-cy)/h;
                return dx*dx+dy*dy;
            }
            int south=WorkStage ? 24+Hash(worldX,worldY,317)%10 : 52+Hash(worldX,worldY,317)%9;
            int inlet=WorkStage ? 54 : 20;
            int bend=Hash(worldX,worldY,313)%5-2;
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                if(layout.TrySupport(x,y,out var kind))
                {
                    wet[x,y]=kind==UpperSupport.Span;
                    approach[x,y]=!wet[x,y];
                    continue;
                }
                int towards=(x-edge)*side;
                // A dry tongue joins each side flight to the old lane.
                // Its outer edge rolls outwards at the foot of the slope.
                bool tongue=y>=row-1 && y<=11 && towards>=0 && towards<=
                    (y==row-1 ? 2 : y<=row+1 ? 3 : y<=row+2 ? 4 : 6);
                if(x<2 || x>77 || y<2 || y>22 || (y>=11 && y<=13)
                    || y>=10 && IsIsland(x,y) || Math.Abs(x-axis)<3 && y>=9 && y<=11 ||
                    tongue)
                {
                    approach[x,y]=true;
                    continue;
                }
                int sway=(int)Math.Round(1.25*Math.Sin(x*.28+phase));
                double pool=WorkStage
                    ? Math.Min(Oval(x,y,axis-7,6+sway,18,4),Oval(x,y,axis+16,6-sway,11,4))
                    : Math.Min(Oval(x,y,axis+3,6+sway,17,4),Oval(x,y,edge+5,6-sway,10,3));
                int far=WorkStage ? 18-sway : 18+sway;
                double water=Math.Min(pool,Oval(x,y,south,far,WorkStage?14:20,WorkStage?4:3));
                water=Math.Min(water,Oval(x,y,inlet+bend,19-sway,WorkStage?11:13,3));
                double shore=1.0+(Roll(x/3,y/2,321)-50)*.003;
                if(water<shore) wet[x,y]=true;
                else if (water<1.76 && Roll(x/2,y,327)<44) objects[x,y]="Reeds";
            }

            // Stagger snags by the course of the drowned channel. Space
            // their roots apart so no enclosure can form around a wader.
            for(int y=2;y<23;y++)
            for(int x=3;x<77;x++)
            {
                if(!wet[x,y] || layout.TrySupport(x,y,out _)) continue;
                bool stand=WorkStage
                    ? Math.Abs(x-(axis-15))<7 || Math.Abs(x-(axis+16))<6 || y>14 && x<south
                    : Math.Abs(y-(5+(axis-x)/7+bend))<=2 || y>14 && Math.Abs(y-19-(south-x)/8)<=2;
                if(Roll(x,y,331)>=(stand ? 34 : 5)) continue;
                bool clear=true;
                for(int dx=-2;dx<=2 && clear;dx++)
                for(int dy=-2;dy<=2;dy++)
                    if(objects[x+dx,y+dy]=="DeadTree" || layout.TrySupport(x+dx,y+dy,out _))
                    { clear=false; break; }
                if(clear) objects[x,y]="DeadTree";
            }

            // A final standing trunk within reach of the low lane. Its
            // ordinary harvest action owns the wood and its removal.
            int trunk=axis+3*side;
            if (trunk==FocalX && FocalY==10) trunk=axis-3*side;
            wet[trunk,10]=false;
            approach[trunk,10]=false;
            objects[trunk,10]="DeadTree";
            approach[trunk,11]=true;
        }
    }
}
