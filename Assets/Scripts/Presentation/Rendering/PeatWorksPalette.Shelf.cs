using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Four edge bits for cut peat, with the same substrate underneath
        // the loaded and bare boards. Glints move but the slats never shift.
        const int Shelf=NurseryEnd, Slats=Shelf+16, ShelfPoses=3, Forms=48;
        internal const int FallenSnake=Shelf+ShelfPoses*Forms, ShelfEnd=FallenSnake+1;
        internal static int ShelfFrame(int mask,PeatShelfPart.Face face)
            => face==PeatShelfPart.Face.Rack ? Slats+mask : face==PeatShelfPart.Face.Empty ? Slats+16+mask : Shelf+mask;

        private sealed partial class Painter
        {
            void DrawShelf()
            {
                // Slack, broken coil. Keep the gold bars of the living snake,
                // but put the snout on the mud and remove the raised neck.
                Field(FallenSnake,
                    "......######....",
                    ".....#cohrobc#..",
                    "...###dbcbhro#..",
                    "..#bh######bd#..",
                    "..#rod#.#cbr#...",
                    ".##bocrhhod##...",
                    "#robcdbbdb#dhb#.",
                    "#cdd#######..##.",
                    ".###.rrd#.......",
                    "....r...........");
                int black=dusk?0x101728:0x201b20, shadow=dusk?0x192736:0x33242a,
                    soil=dusk?0x2e3940:0x52352b, peat=dusk?0x394748:0x704534,
                    fiber=dusk?0x59615b:0x986440, straw=dusk?0x908266:0xd8a25a,
                    wet=dusk?0x18373e:0x234537, moss=dusk?0x365043:0x536331,
                    shine=dusk?0x689d9b:0x7aa48a, bark=dusk?0x505055:0x804a30,
                    sun=dusk?0x877865:0xc78145, light=dusk?0xdfb779:0xffda80;
                for(int pose=0;pose<ShelfPoses;pose++)
                for(int form=0;form<Forms;form++)
                {
                    int mask=form&15;
                    Start(Shelf+pose*Forms+form,mask);
                    bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                    // Continue through the seam at the high-water mark. The
                    // exposed side of the edge carries the wave, not a wall.
                    int sea=water[3],green=dusk?0x265157:0x236255;
                    for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                    {
                        int inset=x<3||x>12 ? 1 : (mask+x/4)%3;
                        int north=n?H:y-inset;
                        int side=Mathf.Min(w?W:x,e?W:W-1-x)-(y<2||y>=H-2?1:(y/5+mask)%3);
                        int d=Mathf.Min(north,side);
                        if(north+side<4)d--;
                        int k=N(13);
                        int col=k==1?fiber:k<5?peat:k==12?shadow:soil;
                        if(d<0)col=sea;
                        else if(d==0)col=k==4?shine:green;
                        else if(d==1)col=k<6?wet:shadow;
                        else if(d==2)col=k<4?moss:shadow;
                        else if(!s && y>=H-2)col=k<5?moss:wet;
                        Dot(x,y,col);
                    }
                    for(int i=0;i<4;i++)
                    {
                        int x=2+N(11), y=5+N(14);
                        Span(x-1,y,3,peat);Span(x,y+1,3,shadow);
                        if(i%2==0)Span(x,y,2,fiber);
                        if(i==2)Dot(x+2,y-1,straw);
                    }
                    int lip=2+N(6),line=(n?4:8)+N(8);
                    int glint=pose==2?1:pose;
                    Span(lip-1,line,6,shadow);Span(lip,line,4,wet);
                    Span(lip+1,line+1,3,green);
                    Span(lip+glint,line,pose==0?1:2,shine);
                    if(!n)
                    {
                        int x=5+pose;
                        Span(x,1+(mask+x/4)%3-1,3,water[5]);
                        if(pose==2)Dot(10,1,shine);
                    }
                    if(!s)
                    {
                        int a=3+N(8);
                        Stroke(a,23,a+1,19,moss);
                        Stroke(a,22,a-2,20,moss);
                        Dot(a+1,19,fiber);
                    }
                    if(form<16)continue;
                    Span(1,20,14,shadow);
                    for(int x=2;x<=13;x+=11)
                    {
                        Rect(x-1,5,3,15,black);Span(x-1,4,3,black);
                        Span(x,5,1,light);Rect(x,6,1,12,bark);
                    }
                    for(int i=0;i<3;i++)
                    {
                        int y=7+4*i;
                        Rect(1,y,14,4,black);Span(2,y+1,12,sun);Span(2,y+2,12,bark);
                        Dot(3,y+1,shadow);Dot(12,y+1,shadow);
                        Span(6+i,y+2,2,soil);
                    }
                    if(form>=32)continue;
                    // One cord-bound brick with a broken corner.
                    Rect(2,8,12,9,black);Rect(3,7,10,8,black);
                    Rect(3,10,10,5,shadow);Rect(4,8,8,3,fiber);
                    Span(4,8,7,straw);Span(4,11,8,peat);
                    Span(4,13,6,soil);Dot(4,14,fiber);
                    for(int x=5;x<=10;x+=5)
                    {
                        Rect(x,8,1,7,straw);Dot(x,8,light);Dot(x,12,sun);
                    }
                    Span(7,9,2,light);
                    Dot(8,6,pose==1?light:straw);
                    if(pose==1){Dot(8,5,straw);Span(7,6,3,light);}
                }
            }
        }
    }
}
