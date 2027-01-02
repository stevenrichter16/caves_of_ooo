using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DrawFurnaceGoods()
            {
                Start(IBoard,9677);
                Shadow();
                for(int x=2;x<=11;x+=9)
                {
                    Rect(x,4,3,18,wood[0]);Rect(x+1,4,1,17,wood[3]);
                    Span(x,17,3,ScaleIron(4));Dot(x+1,17,ScaleIron(6));
                }
                Rect(0,4,16,12,wood[0]);Rect(1,5,14,10,wood[2]);
                Span(1,5,14,wood[5]);Span(2,14,12,wood[3]);
                Rect(3,6,7,8,Fired(7));Rect(4,6,5,7,Granite(6));Span(4,9,5,Fired(3));
                Span(4,11,3,Fired(4));Dot(6,6,Bronze);
                Rect(10,7,3,6,Granite(4));Dot(11,8,Brass);
                Rect(4,2,8,2,ScaleIron(0));Span(5,2,6,Bronze);
                Start(ITray,9691);
                Shadow();
                // Fixed sealed seam, no changes according to hidden stock.
                Rect(1,13,14,6,Fired(0));Rect(3,11,10,10,Fired(1));Rect(2,12,12,7,Fired(3));
                Span(3,12,10,Fired(6));Span(1,13,3,Fired(5));
                Rect(3,14,10,3,Fired(1));Span(1,17,14,Fired(5));Span(3,19,10,Fired(4));
                Stroke(7,18,9,20,ScaleIron(4));Dot(8,19,ScaleIron(7));
                Rect(10,11,4,6,wood[1]); Rect(10,10,3,5,Granite(6));Dot(11,11,Fired(3));
                Start(ITool,9692);
                Shadow();
                Stroke(3,20,11,11,Ink,3);Stroke(4,20,12,11,wood[4]);
                Stroke(8,12,11,15,Fired(3));Stroke(9,12,11,14,Fired(7));
                Stroke(6,14,9,16,CordRed);Dot(9,15,0xf67035);
                Rect(9,7,5,6,Ink); Rect(10,8,3,4,ScaleIron(3));Span(10,8,4,ScaleIron(6));
                Stroke(11,9,5,6,Ink,3);Stroke(6,6,5,10,Ink,2);
                Stroke(11,9,5,6,ScaleIron(6));Stroke(6,6,5,9,ScaleIron(5));
                Dot(5,9,ScaleIron(7));Dot(11,10,Bronze);Dot(10,13,CordRed);
                for(int i=0;i<2;i++)
                {
                    Start(IWater+i,9670);
                    Shadow();StoneRing(2,false);
                    if(i==1)Rect(3,14,10,3,Ink);
                    for(int x=1;x<12;x+=10)
                    {
                        Rect(x,4,4,12,Fired(0));Rect(x+1,5,2,10,Fired(4)); Rect(x+1,5,1,8,Fired(5));
                        Rect(x,8,4,3,ScaleIron(1));Span(x+1,8,2,ScaleIron(5));
                    }
                    Rect(0,2,16,5,Fired(0));Rect(1,3,14,3,Fired(3));Span(2,3,12,Fired(6));
                    Rect(6,1,4,6,ScaleIron(0));Rect(7,2,2,4,ScaleIron(5));
                    Rect(7,6,1,6,wood[4]);Rect(6,10,4,4,Ink);Span(6,10,4,Bronze);
                    Dot(7,11,ScaleIron(5));Dot(8,11,ScaleIron(4));
                }
                // A narrow-waisted horn for the workbench installed by
                // the spike economy. An iron point rests on its face.
                Start(IDressing,9722);
                Shadow();
                Rect(2,16,12,6,Ink);Rect(3,16,10,5,Fired(3));
                for(int x=4;x<13;x+=5){Rect(x,16,2,5,wood[1]);Dot(x,19,Brass);}
                Span(2,18,12,ScaleIron(2));Span(2,16,12,ScaleIron(5));
                Rect(4,14,9,3,Ink);Rect(6,10,6,5,Ink);Rect(7,11,3,4,ScaleIron(3));
                Span(6,15,6,ScaleIron(4));Span(7,12,1,ScaleIron(6));
                Rect(3,7,13,5,Ink);Rect(5,8,10,3,ScaleIron(4));
                Span(0,8,5,Ink);Span(1,9,8,Ink);Span(2,10,4,Ink);
                Span(1,8,14,ScaleIron(7));Span(3,9,5,ScaleIron(5));Span(5,10,3,ScaleIron(4));
                Stroke(6,7,12,5,Ink,2);Stroke(6,7,12,5,Bronze);Dot(11,5,Brass);
                // Tended boughs. Never suggest fresh fruit from a closed
                // or depleted harvest, or from the host's hidden inventory.
                Start(IBough,9723);
                Shadow();
                for(int x=1;x<=13;x+=12)
                {
                    Rect(x,4,2,17,wood[0]);Rect(x,5,1,15,wood[4]);
                }
                Span(2,8,12,wood[3]);Span(2,12,12,wood[3]);Span(1,20,14,wood[1]);
                Stroke(8,19,7,6,wood[1],2);Stroke(7,19,6,7,wood[4]);
                Stroke(7,13,3,10,wood[4]);Stroke(7,9,12,7,wood[4]);
                for(int i=0;i<4;i++)
                {
                    int x=2+i*3,y=4+(i-1)*(i-1);
                    Rect(x-1,y+1,5,4,g[0]);Rect(x,y,3,3,g[3]);
                    Span(x,y,2,g[5]);Dot(x+2,y+3,g[2]);
                }
                DrawThroat();
                DrawYoke();
                DrawWeighingMat();
            }

            // The hood, not a second floor-standing object. Support the
            // rivets on its centre, leave most of each neighbouring
            // flagstone bare. A hidden flank can be clipped independently.
            void DrawThroat()
            {
                for(int pose=0;pose<4;pose++)
                {
                    Start(IHood+pose,9817);
                    Rect(3,3,10,24,ScaleIron(0));Rect(4,3,8,20,ScaleIron(3));
                    Rect(4,3,1,18,ScaleIron(5));Rect(9,3,2,16,ScaleIron(2));
                    for(int band=3;band<=11;band+=8)
                    {
                        Rect(2,band,12,4,ScaleIron(0));Span(3,band+1,10,ScaleIron(5));
                        Span(3,band+2,10,ScaleIron(2));Dot(4,band+2,Bronze);
                    }
                    for(int v=14;v<=23;v++)
                    {
                        int dx=v-14;
                        Span(3-dx,v,10+dx*2,ScaleIron(0));Span(4-dx,v,8+dx*2,ScaleIron(3));
                        Dot(4-dx,v,ScaleIron(6));Span(7,v,2,ScaleIron(2));
                        Dot(6-dx/2,v,Fired(4));Dot(10+dx/2,v,ScaleIron(2));
                    }
                    Span(0,21,16,ScaleIron(0));Span(0,22,16,Fired(5));
                    Span(0,23,16,Fired(2));
                    for(int x=2;x<=15;x+=5) Dot(x,22,Brass);
                    if(pose!=1)Dot(pose==3?11:4,pose==3?8:15,Fired(6));
                    Start(ISpark+pose,9751); SmithHearth(pose);
                }
                // Baked light reaches the legs of the hearth and a short
                // distance onto the flags. Solid wings never fill the cell.
                for(int i=0;i<9;i++)
                {
                    Start(IHearth+i,9763);
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        int u=x+(i%3-1)*16-8,v=y+(i/3-1)*24-12;
                        double r=Math.Sqrt(u*u+v*v*.76);
                        double a=Math.Max(0,1-r/26);
                        if(a>0)Dot(x,y,0xff7622,(byte)((dusk?184:151)*a));
                    }
                    if(i is not (0 or 2 or 3 or 5))continue;
                    int dir=i%3==0?-1:1, edge=dir<0?15:0;
                    for(int x=0;x<=6;x++)
                    {
                        int u=edge+dir*x;
                        if(i<3)
                        {
                            for(int y=18+x;y<24;y++)
                                Dot(u,y,y==18+x || y==21 || x==5?ScaleIron(0):y==22?Fired(5):ScaleIron(3));
                            if(x==3)Dot(u,22,Brass);
                            continue;
                        }
                        if(x<6)Dot(u,0,Ink);
                        if(x>2)continue;
                        for(int j=1;j<=17-x;j++)
                            Dot(u,j,x==2 || j==17-x?ScaleIron(0):x==1?Fired(2):Fired(4));
                        Dot(u,4,x==2?ScaleIron(1):Fired(5));
                        Dot(u,11,x==2?ScaleIron(1):Fired(6));
                    }
                }
            }

            void DrawYoke()
            {
                // This fixed iron head is the suspension for the pump's
                // piston. The oak handle below retains all three states.
                Start(IYoke,9813);
                for(int i=0;i<=1;i++)
                {
                    int x=i==0?0:13;
                    Rect(x,11,3,13,ScaleIron(0));Rect(x+1,13,1,10,ScaleIron(4));
                    Rect(x,19,3,3,ScaleIron(1));Span(x,19,3,Fired(4));
                    Dot(x+1,20,Fired(6));
                    Stroke(x+1,19,7+i,12,ScaleIron(1),2);
                    Stroke(x+1,19,7+i,12,ScaleIron(4));
                }
                Rect(0,8,16,6,ScaleIron(0));Rect(1,9,14,4,Fired(4));
                Span(1,9,14,Fired(6));Span(2,12,11,Fired(3));
                Rect(6,10,4,13,ScaleIron(0));Rect(7,11,2,12,ScaleIron(3));
                Rect(4,8,8,7,ScaleIron(0));Rect(5,9,6,5,ScaleIron(5));
                Rect(5,10,5,4,Fired(4));Span(6,10,4,Brass);
                Rect(7,11,2,2,ScaleIron(0));Rect(6,16,1,8,wood[4]);
                Rect(9,15,1,9,wood[3]);Dot(9,17,Fired(5));
            }

            void DrawWeighingMat()
            {
                // A low, lugged runner under visitors, frayed on the north
                // side. Its rubbed central lozenge is quiet behind boots.
                Start(IMat,9881,3,2);
                for(int y=10;y<42;y++)
                for(int x=1;x<47;x++)
                {
                    int h=Math.Min(x-1,46-x);
                    int v=Math.Min(y-10,41-y);
                    int n=Math.Min(h,v);
                    int d=Math.Abs(x-24)*2+Math.Abs(y-26)*3;
                    if(v<3 && (x%2==0 || N(5)==0))continue;
                    int tone=h<1 || v==3?1:h==2 || v==5?5:h==3 || v==6?2:3;
                    if(h>4 && v>7 && (d<=27 && d>=24 || d<8))tone=4;
                    if(n>4 && N(16)==0)tone--;
                    Dot(x,y,Fired(tone));
                }
            }
        }
    }
}
