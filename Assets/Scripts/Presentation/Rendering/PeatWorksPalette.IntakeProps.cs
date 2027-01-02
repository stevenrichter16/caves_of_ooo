using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DrawIntakeProps()
            {
                for(int i=0;i<2;i++)
                {
                    int Cord(int n)=>i==0?CopperOxide(n):Chert(n);
                    Start(MTray+i,17100);
                    // Flat, open-centred tray. The little notches also
                    // distinguish the cases without the dyed bindings.
                    Span(1,19,14,Brack(1));Rect(0,8,16,11,Brack(1));
                    Rect(1,8,14,9,Brack(6));Rect(2,9,12,7,Brack(2));
                    Span(2,10,12,Brack(4));Span(0,7,16,Brack(8));
                    Span(1,17,14,Brack(5));Span(3,15,10,Brack(3));
                    Rect(4,14,8,4,Cord(3));Span(5,15,6,Cord(5));Span(6,16,4,Brack(1));
                    for(int j=0;j<=i;j++)
                    {
                        int x=7+4*j-2*i;
                        Rect(x-1,7,4,5,Cord(2));
                        Span(x-1,7,4,Cord(6));Rect(x,8,2,3,Brack(8));
                        Dot(x,8,Brack(9));
                    }
                    Start(MBody+i,17101);
                    // The head leans away from the folded arms. A gap
                    // under the chin separates it from the high shoulder.
                    Span(1,20,12,Ink,100);Span(0,19,15,Ink,184);Span(3,21,8,Ink,65);
                    string[] winding={
                        ".####...........",
                        "#wiii#..###.....",
                        "#hmii###wi###...",
                        "#hh#mh#iwwwww#..",
                        "#ehsemwiivmiwi##",
                        ".#ssmwwhwmivvwi#",
                        "..##vmwimmvwmmm#",
                        "....#mvmwwvmiii#",
                        ".....#vmmvmmmm#.",
                        "......###vvv##..",
                        ".........###...."
                    };
                    for(int y=0;y<winding.Length;y++)
                    for(int x=0;x<16;x++)
                    {
                        char mark=winding[y][x];
                        if(mark=='.')continue;
                        Dot(x,y+8,mark switch
                        {
                            'w'=>Brack(9),'i'=>Brack(8),'m'=>Brack(7),'v'=>Brack(5),
                            'h'=>Chert(8),'s'=>Chert(6),'e'=>Chert(4),_=>Ink
                        });
                    }
                    for(int j=0;j<=i;j++)
                    {
                        int x=8+4*j;
                        Stroke(x,10+j*2,x-2,16,Cord(2),2);
                        Stroke(x,10+j*2,x-2,16,Cord(5));
                        Dot(x,11+j*2,Cord(7));Rect(x-2,17,2,2,Brack(8));
                        Dot(x-2,18,Cord(3));
                    }
                }
                Start(MCoffer,17108);Shadow();
                Rect(0,7,16,13,Brack(0));Rect(1,5,14,16,Brack(1));
                Rect(1,12,14,7,Brack(4));Rect(1,6,14,5,Brack(6));
                Span(2,6,12,Brack(8));Span(1,9,14,Brack(5));
                Span(0,11,16,Brack(7));Span(1,12,14,Brack(2));
                for(int x=2;x<15;x+=9)
                {
                    Rect(x,6,3,13,CopperOxide(1));Rect(x,7,2,11,CopperOxide(3));
                    Span(x,10,2,CopperOxide(5));Dot(x,11,Chert(8));Dot(x,16,CopperOxide(6));
                }
                Rect(6,10,4,6,Chert(2));Span(6,11,4,Chert(7));Span(7,13,2,Chert(6));
                Start(MRegister,17109);Ledger(false);
                Start(MCertified,17109);Ledger(true);
                Start(MBoard,17110);
                Shadow();Rect(6,7,4,14,Chert(1));Rect(7,9,1,11,Chert(6));
                Rect(0,4,16,11,Ink);Rect(1,5,14,9,Chert(4));
                Rect(3,5,10,8,Brack(7));Span(4,6,8,Brack(9));
                Span(5,8,6,Chert(3));Span(5,10,4,Chert(3));
                Rect(9,11,2,3,0xb44639);Dot(9,11,Chert(8));
                Start(MSlab,17111);
                Shadow();
                Rect(1,13,14,9,Ink);Rect(2,14,12,6,Brack(4));
                Rect(0,7,16,10,Ink);Rect(1,8,14,7,Brack(6));
                Span(2,8,12,Brack(8));Span(1,15,14,Brack(4));
                for(int y=10;y<=13;y+=3)
                {
                    Span(2,y,11,Brack(3));Span(3,y+1,8,Brack(7));
                }
                Rect(10,8,3,12,Chert(2));Rect(11,8,1,10,Chert(4));
                Rect(10,14,3,3,Chert(6));Dot(10,14,Chert(9));Dot(11,15,Ink);
                Rect(4,16,2,2,Brack(2));Span(5,17,2,0x58282c);Dot(6,18,0x582527);
                Start(MCage,17112);SaltBars(false,true,false);
                for(int open=0;open<3;open++)
                for(int along=0;along<2;along++)
                {
                    Start(MGate+open*2+along,17113+open);
                    SaltBars(open>0,along==1,open==2);
                }
                Start(MRack,17118);
                Shadow();
                for(int k=0;k<3;k++)
                {
                    Rect(0,7+4*k,16,5,Chert(1));
                    Rect(1,8+4*k,14,3,Chert(4));
                    Span(2,8+4*k,12,Chert(7));
                }
                for(int x=2;x<=13;x+=9)
                {
                    Rect(x,4,3,17,CopperOxide(1));Rect(x,4,2,14,CopperOxide(4));Dot(x,5,CopperOxide(6));
                }
                for(int c=0;c<4;c++)
                {
                    Start(MCabinet+c,17119+c);Shadow();
                    Rect(1,3,14,19,Ink);Rect(2,4,12,16,c==3?CopperOxide(2):Chert(2));
                    Rect(0,3,16,4,Chert(1));Span(1,4,14,Brack(7));Span(2,5,12,Brack(5));
                    for(int u=0;u<4;u++)
                    {
                        int x=3+(u%2)*5,y=7+u/2*6;
                        Rect(x,y,4,5,c==3?CopperOxide(4):Chert(4));
                        Span(x,y,4,c==3?CopperOxide(6):Chert(6));
                        Dot(x+1,y+2,Brack(8));Dot(x+2,y+2,Chert(2));
                    }
                    if(c<=1)
                    {
                        Span(0,11,16,CopperOxide(1));Span(1,12,14,CopperOxide(5));
                        Rect(6,10,4,5,Ink);Rect(6,11,4,3,Chert(c==0?7:4));
                        Dot(7,11,Chert(9));Dot(8,12,Chert(0));
                    }
                    if(c==3)
                    {
                        Stroke(3,17,12,7,CopperOxide(6));
                        Rect(9,7,3,2,Brack(8));Dot(5,18,CopperOxide(7));
                    }
                }
                Start(MTable,17124);
                Shadow();Rect(1,14,3,8,Chert(2));Rect(12,14,3,8,Chert(2));
                Rect(0,9,16,8,Chert(1));Rect(1,10,14,6,Chert(5));Span(0,14,16,Brack(7));
                Rect(2,8,8,5,CopperOxide(2));Span(2,8,8,CopperOxide(6));
                Span(3,7,6,Brack(8));Span(4,6,4,Brack(9));Dot(6,5,Brack(9));
                Rect(11,6,3,6,Chert(2));Span(11,6,3,Brack(8));Dot(12,10,Chert(8));
                Span(3,17,6,Brack(4));Dot(8,18,Brack(6));
                DrawChamberEdges();
            }
            void SaltBars(bool open,bool along,bool dropped)
            {
                int M(int i)=>dropped?Chert(i):Brack(i);
                if(along)
                {
                    Rect(4,0,9,4,Ink);Rect(4,19,9,5,Ink);
                    Rect(5,0,7,3,M(4));Rect(5,20,7,3,M(4));
                    Span(5,2,7,M(7));Span(5,20,7,M(7));
                    if(!open)
                    {
                        Rect(5,3,6,17,Ink);Rect(6,4,1,16,M(6));
                        Rect(9,4,1,16,M(4));
                        for(int y=4;y<20;y+=4)
                        {
                            Span(4,y,8,M(7));Span(4,y+1,8,M(4));
                        }
                        Rect(7,10,4,5,Ink);Span(7,10,4,Chert(7));Dot(9,12,Chert(5));
                    }
                    else
                    {
                        Span(5,4,11,M(5));Span(5,5,11,Ink);Span(10,3,4,M(7));
                    }
                }
                else
                {
                    for(int x=0;x<16;x+=13)
                    {
                        Rect(x,3,3,19,Ink);Rect(x,4,2,16,M(4));
                        Rect(x,4,1,14,M(6));Span(x,5,3,M(8));
                    }
                    if(!open)
                    {
                        Rect(2,6,12,14,M(1));
                        for(int x=3;x<=12;x+=3)
                        {
                            Rect(x,4,1,15,M(7));Rect(x+1,5,1,14,M(3));
                        }
                        Span(1,6,14,M(5));Span(1,16,14,M(5));
                        Rect(6,10,4,5,Ink);Span(6,10,4,Chert(7));Dot(7,12,Chert(5));
                    }
                    else if(dropped)
                    {
                        Stroke(2,4,5,16,Ink,2);Stroke(2,5,5,15,M(6));
                        Stroke(4,16,12,20,M(3));Stroke(6,16,10,18,M(6));
                    }
                }
            }

            void Ledger(bool seal)
            {
                Shadow();Rect(0,7,16,13,Ink);
                Rect(1,7,14,11,CopperOxide(3));Span(2,8,12,CopperOxide(5));Span(1,17,14,Chert(6));
                Rect(2,4,12,10,Chert(2));Rect(3,5,10,8,Brack(7));
                Rect(3,6,4,6,Brack(8));Span(3,5,4,Brack(9));
                Span(4,8,2,Chert(4));Span(9,7,4,Chert(4));Span(9,9,3,Chert(4));
                Rect(7,6,1,8,Brack(5));Rect(5,14,1,6,0xa53433);
                if(seal)
                {
                    Rect(9,10,5,4,0x6d2825);Rect(10,9,3,5,0xc55740);
                    Dot(10,9,Chert(9));Span(10,11,3,Chert(7));
                }
            }

            void DrawChamberEdges()
            {
                Start(MCrate,17128);
                Shadow();Rect(0,6,16,16,Ink);Rect(1,7,14,13,Chert(4));
                for(int u=3;u<14;u+=4)Rect(u,8,1,12,Chert(2));
                Stroke(2,19,12,11,Chert(2),2);Stroke(2,18,12,10,Chert(6),2);
                Span(1,7,14,Chert(6));Span(1,10,14,Chert(6));Span(1,19,14,Chert(6));
                Start(MBones,17129);Shadow();
                Stroke(3,14,13,20,Brack(4),2);Stroke(3,13,12,19,Brack(7),2);
                Stroke(11,13,5,19,Brack(6));Rect(2,11,7,6,Ink);
                Rect(3,11,5,6,Brack(7));Span(4,10,3,Brack(8));
                Dot(4,13,Brack(2));Dot(6,13,Brack(2));Dot(5,15,Brack(2));
                Start(MBrash,17130);
                for(int i=0;i<22;i++)
                {
                    int x=N(17)-3,y=8+N(14);
                    Rect(x,y,4,3,Chert(2));Span(x,y-1,4,Chert(5));Span(x,y,2,Chert(4));
                    if(i%4==1)Span(x,y-2,3,Brack(6));
                }
                for(int dry=0;dry<2;dry++)
                {
                    Start(MWell+dry,17131);Shadow();
                    Rect(0,11,16,9,Ink);Rect(2,9,12,13,Ink);
                    Rect(1,12,14,6,Chert(5));Rect(3,11,10,9,Chert(5));
                    Span(2,17,12,CopperOxide(1));Span(3,18,10,CopperOxide(5));
                    Rect(0,8,16,6,Ink);Rect(2,6,12,9,Ink);Rect(1,9,14,4,Brack(7));
                    Rect(2,7,12,7,Brack(6));Span(3,7,10,Brack(8));
                    Rect(3,8,10,5,Ink);Span(5,13,6,Brack(8));
                    Rect(6,2,4,8,Ink);Rect(7,2,2,7,CopperOxide(4));
                    Rect(5,1,6,5,CopperOxide(3));Span(5,1,6,Brack(7));Span(7,3,2,Chert(7));
                    if(dry==0)
                    {
                        Span(4,11,8,CopperOxide(4));Span(5,12,6,CopperOxide(3));Rect(7,8,1,4,CopperOxide(6));
                        Span(6,11,4,CopperOxide(7));
                    }
                }
                for(int n=0;n<=3;n++)
                {
                    Start(MFlame+n,17132);Shadow();Rect(5,4,6,18,Ink);
                    Rect(6,4,4,15,CopperOxide(3));Rect(7,5,1,13,CopperOxide(5));
                    Span(3,19,10,Chert(4));Span(4,20,8,Chert(2));
                    Rect(3,3,10,10,Ink);Rect(4,4,8,7,Chert(n==3?2:6));
                    if(n!=3)
                    {
                        Rect(5,6,6,5,Chert(8));Rect(6,5+n%2,3,4,0xffed9c);Dot(7,8,0xffffcf);
                    }
                    Span(3,3,10,CopperOxide(5));Span(4,2,8,CopperOxide(3));Span(6,1,4,Chert(7));
                    Span(4,11,8,Brack(6));Span(4,12,8,CopperOxide(3));
                }
                Start(MShrine,17133);Shadow();
                Rect(2,15,12,6,Ink);Rect(3,14,10,5,Brack(4));Span(3,14,10,Brack(7));
                Rect(4,6,8,8,CopperOxide(1));Rect(5,5,6,8,CopperOxide(3));Rect(6,4,4,4,CopperOxide(5));
                Span(6,9,4,CopperOxide(7));Dot(7,10,CopperOxide(6));Dot(7,12,Brack(9));
                Start(MInk,17134);Ledger(false);
                Stroke(9,11,14,1,Brack(4),2);Stroke(9,11,14,1,Brack(8));
                Rect(1,8,6,7,Ink);Span(2,7,4,Brack(3));Span(2,9,4,CopperOxide(4));
                Span(2,12,3,CopperOxide(5));
                Start(MShelf,17135);Shadow();
                Rect(0,3,16,19,Ink);Rect(1,4,14,17,Chert(2));
                for(int k=0;k<6;k++)
                {
                    int x=2+4*(k%3),y=6+7*(k/3);
                    Rect(x+1,y-1,1,2,Brack(7));Rect(x,y+1,3,4,CopperOxide(3+k%3));
                    Dot(x,y+1,Brack(8));Span(x,y+5,4,Chert(6));
                }
                Start(MDown,17134);
                Rect(0,3,16,19,Ink);Rect(2,2,12,21,Ink);
                for(int y=0;y<5;y++)
                {
                    int a=2+y/2;
                    Span(a,4+y*3,16-a*2,Brack(7-y));
                    Span(a,5+y*3,16-a*2,Brack(5-y));
                }
                Rect(0,4,2,17,Chert(5));Rect(14,4,2,17,Chert(5));
                Span(1,4,1,Brack(7));Span(14,4,1,Brack(7));
                Span(3,21,10,Brack(3));
            }
        }
    }
}
