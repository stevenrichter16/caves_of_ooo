using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DrawStudios()
            {
                // Two three-piece inserts give all 3^6 arrangements in 54
                // cells of art. Never repaint or re-upload a composite sheet.
                for(int i=0;i<27;i++)
                {
                    Start(PSort+i,14318);
                    Shadow();
                    Rect(1,3,14,18,Ink); Rect(2,4,12,16,Amber(4));
                    Rect(3,2,10,4,Amber(0));Span(3,3,10,Amber(5));Span(4,3,7,Amber(7));
                    Rect(6,0,4,5,Amber(0));Rect(7,1,2,3,Amber(5));Dot(7,1,Amber(7));
                    Span(2,5,12,Amber(6));Span(2,19,12,Amber(6));
                    for(int x=2;x<=13;x+=11)
                    {
                        Rect(x,5,1,17,Amber(6));Rect(x,20,2,3,Amber(1));
                        Dot(x,20,Amber(4));Dot(x,7,Amber(7));
                    }
                    for(int slot=0,j=i;slot<3;slot++,j/=3)
                        PlacePiece(3,6+slot*4,slot,j%3);
                    // The three holes in the right column leave the second
                    // half of the selected frame visible on the lower layer.
                    for(int y=6;y<18;y++)
                        Span(8,y,5,Ink,0);
                    Start(PInserts+i,14319);
                    for(int slot=0,j=i;slot<3;slot++,j/=3)
                        PlacePiece(8,6+slot*4,3+slot,j%3);
                }
                Start(PGlaze,14320);
                Shadow();
                for(int x=1;x<16;x+=11)
                {
                    Rect(x,12,3,10,Amber(0));Rect(x+1,13,1,8,Amber(5));Dot(x+1,17,Amber(7));
                }
                Rect(0,11,16,6,Amber(1));Rect(1,12,14,3,Amber(5));
                Span(1,12,14,Amber(7));Span(1,15,14,Amber(4));
                Rect(5,13,5,6,Jewel(4,0));Rect(6,13,3,5,Jewel(4,2));Span(6,17,3,Jewel(4,4));
                Span(1,13,6,ScaleIron(1));Span(2,12,4,ScaleIron(4));
                Rect(1,8,6,4,Amber(0));Span(2,8,4,Amber(5));Span(2,9,4,Amber(2));
                Span(2,10,3,Jewel(0,1));Dot(3,10,Jewel(0,3));Span(3,7,2,Amber(3));
                for(int i=0;i<3;i++)
                {
                    int x=8+i*3,y=4-i%2*2;
                    Stroke(11,10,x,y,Ink,2);Stroke(11,10,x,y,Amber(6));
                    Dot(x,y-1,Jewel(i*2+1,3));Dot(x,y,Jewel(i*2+1,2));
                }
                Rect(9,9,6,4,Amber(0));Rect(10,9,4,3,Jewel(3,2));Span(10,9,4,Jewel(3,4));
                Start(PDry,14321);StoneRing(1,false);Rect(4,12,8,4,Ink);
                Start(PLower,14322);
                // Keep an actual stair mouth dark, with diminishing treads
                // disappearing at the foot of the throat.
                Rect(0,4,16,18,Ink); Rect(1,3,14,20,Ink);
                for(int i=0;i<4;i++)
                {
                    Span(2,5+i*4,12,Amber(5-i));Span(2,6+i*4,12,Amber(3-i));
                    int end=i==3?5:2;
                    for(int x=end;x<=15-end;x+=15-2*end)
                        Dot(x,5+i*4,Amber(6-i));
                }
                for(int x=0;x<=14;x+=14)
                {
                    Rect(x,5,2,17,Amber(2));Rect(x,5,1,16,Amber(4));
                    Span(x,4,2,Amber(6));Dot(x,16,Amber(6));
                }
                for(int i=0;i<=3;i++)
                {
                    Start(i<3?PWick+i:PComb,14323);
                    Shadow();
                    Rect(10,1,4,21,Amber(0));Rect(11,1,2,19,Amber(3));Rect(11,2,1,17,Amber(5));
                    Stroke(8,2,11,6,Amber(2),2);Rect(2,0,12,3,Amber(0));Span(3,1,9,Amber(5));
                    Dot(6,2,Amber(6));Rect(5,2,2,4,Amber(1));Rect(2,6,8,10,Ink);
                    Span(3,5,6,Amber(3));Rect(3,8,6,6,Amber(i==3?1:4));
                    Span(3,7,6,Amber(6));Span(3,14,6,Amber(4));Rect(5,16,2,2,Amber(4));
                    if(i<3)
                    {
                        Rect(4,8,4,6,0xef8c31);Rect(5,8+i%2,2,5,0xffd151);
                        Span(5,10+i%2,2,0xffffb6);Dot(3,10,Amber(7));
                    }
                    else Span(4,9,3,Jewel(4,1));
                    Rect(9,19,6,3,Amber(1));Span(10,19,4,Amber(4));
                }
            }

            void PlacePiece(int x,int y,int h,int power)
            {
                Rect(x,y,5,4,Amber(1));Rect(x,y,4,3,Jewel(h,0));
                Span(x,y,4,Jewel(h,1));Dot(x,y+1,Jewel(h,1));
                if(power<=0)return;
                Span(x+1,y+1,3,Jewel(h,power+1));Span(x+1,y+2,2,Jewel(h,2));
                Dot(x+2,y,Jewel(h,power+2));
                if(power>1)Dot(x+1,y+1,Jewel(h,4));
            }

            int Velvet(int i)=> dusk? i switch
            {
                0=>0x09141f,1=>0x0d1c29,2=>0x102530,3=>0x143040,
                4=>0x234857,5=>0x406274,_=>0x69989a
            }: i switch
            {
                0=>0x0c1e24,1=>0x092a2c,2=>0x0d3233,3=>0x12423d,
                4=>0x1c594f,5=>0x377064,_=>0x699883
            };

            void DrawRainbowReach()
            {
                for(int j=0;j<20;j++)
                for(int t=0;t<4;t++)
                {
                    int edges=j<16?j:0;
                    Start(PFlow+4*j+t,14501+j);
                    Rect(0,0,16,24,Velvet(2));
                    for(int n=0;n<14;n++)
                    {
                        int x=N(21)-5,y=N(24),w=3+N(8);
                        Span(x,y,w,Velvet(n%3==0?1:3));
                        if(n%2==0)Span(x+2,y+1,w,Velvet(2));
                        if(n%5==2)Span(x+(t==2?3:t==0?-2:0),y,2+t%3,Velvet(4));
                    }
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        int d=Math.Min((edges&1)!=0?y:24,(edges&4)!=0?23-y:24);
                        d=Math.Min(d,Math.Min((edges&2)!=0?15-x:24,(edges&8)!=0?x:24));
                        if(d>6)continue;
                        if(d<2)Dot(x,y,Velvet(0));
                        if(d==2 && N(5)!=0) Dot(x,y,Velvet(4));
                        if(d==4+t%2 && N(5)<2)Dot(x,y,Velvet(5));
                    }
                    if(j>=16 && j%2==0)
                    {
                        int y=j==16?7:18, x=(j==16?1:7)+(t==2?2:t==0?-1:0);
                        Span(x,y,4,Velvet(4));Span(x-1,y-2,6,Velvet(3));
                        if(t!=3)Span(x+2,y,1+(t&1),j==16?Velvet(5):Jewel(3,1));
                    }
                }
            }
        }
    }
}
