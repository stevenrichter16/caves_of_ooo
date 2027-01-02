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
                // cells of art, plus a crest when all six are striking.
                for(int i=0;i<=27;i++)
                {
                    bool whole=i==27;
                    Start(whole?PWhole:PSort+i,14318);
                    Shadow();
                    // A fruit-shaped brass crown with six recessed sockets.
                    Rect(0,5,16,15,Ink);Rect(1,4,14,17,Amber(1));
                    Rect(3,2,10,4,Amber(1));Rect(5,1,6,5,Amber(1));
                    Rect(6,0,4,5,Jewel(5,0));Span(7,1,2,Jewel(5,4));
                    Span(6,2,4,Jewel(5,2));Span(7,3,2,Jewel(5,1));
                    for(int side=0;side<2;side++)
                    {
                        int x=side==0?1:13;
                        Rect(x,4,2,16,Amber(5));Span(x,4,2,Amber(7));
                        Rect(x,20,2,3,Amber(1));Span(x,20,2,Amber(4));
                        Dot(x,21,Amber(6));
                        int u=side==0?3:11;
                        Span(u,3,2,Amber(7));Dot(u+1,2,Amber(6));
                    }
                    Span(3,4,10,Amber(5));Span(2,20,12,Amber(5));
                    for(int slot=0,j=whole?26:i;slot<3;slot++,j/=3)
                        PlacePiece(2,5+slot*5,slot,j%3);
                    for(int y=5;y<20;y++)Span(8,y,6,Ink,0);
                    if(whole)
                    {
                        // A fan, like the two sides of the profile. Keep the
                        // six openings clear. A dim piece leaves this closed.
                        for(int k=0;k<2;k++)
                        {
                            int h=k==0?0:3;
                            int tip=k==0?0:15,dir=k==0?1:-1;
                            for(int n=0;n<3;n++)
                            {
                                int u=tip+dir*(4-n*2),v=n==0?0:n==1?1:4;
                                Stroke(tip+dir*6,4,u,v,Jewel(h+n,2),2);
                                Stroke(tip+dir*6,4,u,v,Jewel(h+n,3));
                                Dot(u,v,Jewel(h+n,4));
                            }
                            Span(k==0?0:12,20,4,Amber(7));
                            Dot(tip,18,Jewel(h,4));Dot(tip,11,Jewel(h+1,4));
                            Dot(tip,7,Jewel(h+2,4));
                        }
                        Rect(6,0,4,4,Amber(5));Rect(7,0,2,5,Amber(7));
                        Span(4,20,8,Amber(6));Span(6,21,4,Amber(5));
                        continue;
                    }
                    Start(PInserts+i,14319);
                    for(int slot=0,j=i;slot<3;slot++,j/=3)
                        PlacePiece(8,5+slot*5,3+slot,j%3);
                }
                Start(PGlaze,14320);
                Shadow();
                for(int x=1;x<16;x+=11)
                {
                    Rect(x,12,3,11,Amber(0));Rect(x+1,13,1,8,Amber(5));Dot(x+1,17,Amber(7));
                }
                Rect(0,10,16,8,Amber(1));Rect(1,11,14,5,Amber(5));
                Span(1,11,14,Amber(7));Span(1,16,14,Amber(4));
                Rect(5,14,6,6,Jewel(4,0));Rect(6,14,4,5,Jewel(4,2));Span(6,18,4,Jewel(4,4));
                Span(1,14,6,ScaleIron(1));Span(2,13,4,ScaleIron(4));
                Rect(0,7,8,6,Amber(0));Rect(1,6,6,7,Amber(1));Span(1,6,6,Amber(6));
                Span(1,7,6,Amber(4));Rect(1,8,6,4,Jewel(0,1));Span(1,8,6,Jewel(0,3));
                Span(2,9,2,Jewel(0,4));Span(2,5,4,Amber(2));Dot(2,4,Amber(6));
                for(int i=0;i<3;i++)
                {
                    int x=8+i*3,y=4-i%2*2;
                    Stroke(11,10,x,y,Ink,2);Stroke(11,10,x,y,Amber(6));
                    Dot(x,y-1,Jewel(i*2+1,3));Dot(x,y,Jewel(i*2+1,2));
                }
                Rect(9,9,6,5,Amber(0));Rect(10,9,4,4,Jewel(3,2));Span(10,9,4,Jewel(3,4));
                for(int dry=0;dry<=1;dry++)
                {
                    Start(dry==1?PDry:PWell,14321);
                    Shadow();
                    for(int i=0;i<2;i++)
                    {
                        int x=i==0?1:12;
                        Rect(x,4,3,14,Amber(0));Rect(x+1,4,1,13,Amber(5));
                        Rect(x,6,3,2,Amber(3));
                    }
                    Rect(1,3,14,3,Ink);Rect(3,2,10,3,Amber(2));Span(3,3,10,Amber(6));
                    Rect(5,1,6,4,Jewel(3,0));Span(6,2,4,Jewel(3,3));Span(7,1,2,Amber(7));
                    Rect(7,4,2,6,Amber(2));Rect(7,5,1,6,Amber(6));
                    Rect(0,12,16,8,Ink);Rect(1,11,14,10,Amber(1));Rect(3,10,10,12,Amber(1));
                    Rect(2,16,12,3,Amber(3));Span(4,19,8,Amber(4));
                    Span(3,10,10,Amber(5));Span(1,11,14,Amber(4));
                    Rect(1,12,14,5,Amber(5));Rect(2,12,12,4,Ink);
                    Span(3,15,10,Amber(0));Span(3,16,10,Amber(6));
                    for(int n=0;n<3;n++)Dot(4+4*n,18,Jewel(3,3));
                    if(dry==0)
                    {
                        Span(3,13,10,Velvet(4));Span(4,14,8,Jewel(3,2));Span(5,14,3,Jewel(3,4));
                    }
                }
                Start(PKiln,14328);Shadow();
                Rect(10,2,4,13,Ink);Rect(11,3,2,12,Amber(4));Span(10,2,4,Amber(5));
                for(int i=0;i<14;i++)
                {
                    int x=i>=4?0:4-i;
                    Span(x,8+i,16-2*x,Amber(i<2?4:i<7?2:1));
                    if(x<3)Span(x+1,8+i,3,Amber(i<7?5:3));
                }
                Rect(4,14,9,7,Ink);Span(5,13,7,Ink);Span(6,12,5,Amber(6));
                Span(5,18,6,Amber(4));Span(6,17,3,Amber(6));Span(1,21,14,Ink);
                Start(PStep,14322);
                // Shallow occlusion on the inlay follows the presentation
                // offset of the owner through a walk or a melee step.
                for(int y=3;y<23;y++)
                for(int x=0;x<16;x++)
                {
                    int d=(x-8)*(x-8)+(y-14)*(y-14)/2;
                    int a=Math.Min(128,(100-d)*2);
                    if(a>0)Dot(x,y,0x100e1a,(byte)a);
                }
                Shadow();
                Start(PLower,14322);
                Rect(0,4,16,17,Ink);Rect(1,3,14,19,Ink);Rect(3,2,10,21,Amber(0));
                for(int i=0;i<5;i++)
                {
                    int u=2+i/2;
                    Span(u,4+i*3,16-2*u,Amber(6-i));Span(u,5+i*3,16-2*u,Amber(4-i));
                    Dot(u+1,4+i*3,Amber(7-i));
                }
                for(int x=0;x<=14;x+=14)
                {
                    Rect(x,5,2,14,Amber(2));Rect(x,5,1,12,Amber(5));
                    Span(x,4,2,Amber(6));Dot(x,16,Amber(6));
                }
                Span(3,21,10,Amber(2));Span(6,21,4,Amber(4));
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
                Rect(x,y,6,5,Amber(1));Rect(x,y,5,4,Jewel(h,0));
                Span(x+1,y,3,Jewel(h,1));Dot(x+1,y+1,Jewel(h,1));
                Span(x+1,y+4,3,Amber(4));
                if(power<=0)return;
                Rect(x+1,y+1,3,2,Jewel(h,power+1));Span(x+1,y+3,3,Jewel(h,1));
                Dot(x+2,y,Jewel(h,power+2));Dot(x+4,y+1,Jewel(h,2));
                if(power>1){Dot(x+1,y+1,Jewel(h,4));Dot(x+2,y+1,Jewel(h,4));}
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
                        if(d<=1)Dot(x,y,Velvet(0));
                        if(d==2 && N(5)<2)Dot(x,y,Velvet(1));
                        if(d==4+t%2 && N(8)<2)Dot(x,y,Velvet(4));
                    }
                    if((edges&1)!=0 || (edges&4)!=0)
                    {
                        int k=(edges&1)!=0?0:23,f=k==0?1:-1;
                        Span(4,k,9,Thyme(2));Span(5,k+f,5,Thyme(1));
                        Span(7,k+f*2,3,Thyme(0));Dot(9,k,Thyme(5));
                        Span(11,k+f*3,4,Velvet(3));Span(12+(t&1),k+f*4,2,Velvet(5));
                    }
                    if(j>=16 && j%2==0)
                    {
                        int y=j==16?7:18, x=(j==16?1:7)+(t==2?2:t==0?-1:0);
                        Span(x,y,4,Velvet(4));Span(x-1,y-2,6,Velvet(3));
                        if(t!=3)Span(x+2,y,1+(t&1),j==16?Velvet(5):Jewel(3,1));
                        if(j==18)
                        {
                            Span(x,y-4,3,Velvet(1));Span(x+1,y-5,2,Jewel(5,1));
                            Dot(x+2,y-6,Jewel(5,2));
                        }
                    }
                }
            }
        }
    }
}
