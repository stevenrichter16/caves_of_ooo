using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Slices=LandmarkEnd, Ties=Slices+SoddenPeat.Runs;
        const int TieGroups=6, SplitTies=Ties+TieGroups*4;
        internal const int WetWood=SplitTies+5*4;
        const int FenEnd=WetWood+TreeCount*3;

        internal static bool NarrowWalk(string id) =>
            PeatWorksRelief.IsMarsh(id) &&
            FormationSelector.For(BiomeType.Sodden,id)==Formation.PeatCuts;

        // One loading end on this working cut has a small inset strap.
        // Nothing persists into a gap or a damaged plank. The walk in memory
        // keeps only the material and the last seen connections.
        internal static int Stringer(string id,int x,int y,int mask,int damage,bool live)
        {
            int joins=(mask&1)+((mask>>1)&2);
            if (damage!=0) return SplitTies+4*(damage-1)+joins;
            bool strap=live && id=="Overworld.16.2.0" && x==47 && y==14 && mask==4;
            return Ties+4*(strap ? 5 : (y+2*x)%5)+joins;
        }

        private sealed partial class Painter
        {
            // The middle third has two planes. An empty, disclosed pool
            // is itself a foreground tile. Keep the bole over that water.
            // Restore its original rear layer when a walker takes the cell.
            void WetTrunk(int shape,int tree,int rear,int merged)
            {
                for(int col=0;col<3;col++)
                {
                    int back=page+rear+3*shape+col;
                    int front=page+tree+shape*TreeSlices+3+col;
                    int dest=page+merged+3*shape+col;
                    int Offset(int slot,int y)=>(slot/Columns*H+y)*Width+slot%Columns*W;
                    for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                    {
                        var over=pixels[Offset(front,y)+x];
                        pixels[Offset(dest,y)+x]=over.a>0 ? over : pixels[Offset(back,y)+x];
                    }
                }
            }

            void DrawCuttings()
            {
                for (int i=0;i<SoddenPeat.Runs;i++)
                {
                    Start(Slices+i,i);
                    for(int x=0;x<16;x++)
                    for(int y=0;y<24;y++)
                        Dot(x,y,SoddenPeat.Pixel(i*15+x,y,dusk));
                }
                for(int m=0;m<4;m++)
                {
                    for(int v=0;v<TieGroups;v++)
                    {
                        Start(Ties+4*v+m,139+v);
                        CrossTie(m,v,0);
                    }
                    for(int stage=1;stage<=5;stage++)
                    {
                        Start(SplitTies+4*(stage-1)+m,139);
                        CrossTie(m,0,stage);
                    }
                }
            }

            // Three split stringers with a cleat over the join. The narrow
            // crossings in the cuts have no upper level or handrail.
            void CrossTie(int m,int v,int stage)
            {
                int top=0, end=23;
                int seam=dusk ? 0x171724 : 0x231917;
                int dark=dusk ? 0x412f36 : 0x61392a;
                int old=dusk ? 0x674943 : 0x946045;
                int tan=dusk ? 0x886254 : 0xc18654;
                int edge=dusk ? 0xb0815c : 0xeab56e;
                Span(1,end+1,14,seam,135);
                Rect(1,top,14,end-top+1,seam);
                for(int x=2;x<14;x++)
                {
                    int i=x%4;
                    int wood=x<5 || x>9 ? old : tan;
                    for(int y=top;y<=end;y++)
                    {
                        int c=i==1 ? dark : i==2 ? tan : wood;
                        if(v==3 && x>9) c=i==2 ? edge : i==1 ? dark : tan;
                        if(N(18)==0) c=old;
                        if (x==2 || x==6 && y>4 && y<16) c=edge;
                        Dot(x,y,c);
                    }
                }
                // Wide bearers sit on the two real shore contacts.
                if ((m&1)==0) Bearer(0);
                if ((m&2)==0) Bearer(19);
                void Bearer(int y)
                {
                    Rect(0,y,16,5,seam);
                    Span(0,y+1,16,edge); Span(1,y+2,15,tan);
                    Span(1,y+3,14,dark);
                    Dot(2,y+1,old); Dot(13,y+2,seam);
                    Dot(2,y+2,seam); Dot(7,y+3,old);
                }
                int cleat=m==3 && v%3==1 ? 10 : -8;
                Rect(0,cleat,16,4,seam);
                Span(1,cleat+1,14,edge); Span(1,cleat+2,14,old);
                Dot(3,cleat+1,dark); Dot(12,cleat+1,dark);
                if (v==5 && stage==0)
                {
                    // Tarnished on one edge. Leave a dark stitch between
                    // the two turns, well below the brilliance of a find.
                    Rect(9,3,5,9,dark);
                    for(int i=0;i<2;i++)
                    {
                        Rect(9+3*i,4,2,7,dusk ? 0x805047 : 0xc0693c);
                        Dot(9+3*i,6,dusk ? 0xb87865 : 0xdf925b);
                        Span(9+3*i,10,2,dusk ? 0x31605a : 0x448273);
                    }
                    Span(10,11,3,seam);
                }
                if(stage==0)return;
                for(int i=0;i<stage*2;i++)
                {
                    int x=5+(i%3),y=9+i;
                    Span(x,y,2+stage/2,seam);
                    Dot(x-1,y,edge);
                    if (stage>=4) Dot(x+5,20-i,dark);
                }
                if(stage>2)
                {
                    Stroke(8,10,12,8,seam,2);
                    Stroke(9,9,12,7,edge);
                }
            }
        }
    }
}
