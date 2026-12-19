using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Pale threads wind through the rotting heart of the bank. The
            // small brackets grow on the vertical face, below the walk.
            internal void DrawSporewalk(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), back=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=W*x+i, d=Min(west ? i : W,east ? W-1-i : W);
                    int round=d switch {0=>8,1=>6,2=>4,3=>3,4 or 5=>2,6 or 7=>1,_=>0};
                    int bevel=front && !stair ? round+(int)(1.5+1.3*Sin(u*.095)) : 0;
                    int lip=Lift+bevel,edge=Lift+24-(back ? round+Fleck(u/6,y)%2 : 0);
                    for(int j=lip;j<edge;j++)
                    {
                        int v=24*(Zone.Height-y)+j,n=Fleck(u,v);
                        int fold=Fleck((u+v/2)/7,v/4);
                        int c=(fold%4) switch {0=>0x566722,1=>0x526020,2=>0x606e25,_=>0x526923};
                        if(n%7==1) c=0x455421;
                        if(n%11==0) c=0x82892b;
                        if(n%67==0) c=0xc39951;
                        if(d<2 || back && j>=edge-2) c=n%3==0 ? 0x9a9c39 : 0x36451b;
                        if(front && j==lip) c=n%3==0 ? 0xb3aa41 : 0x858d32;
                        if(stair && (foot.y!=y ? j<lip+9 : (foot.x<x ? i : 15-i)<6))
                            c=n%4==0 ? 0x9b8035 : 0x806629;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    Fill(i,bevel,1,4,0x160d14,138);
                    int drop=Fleck(u/3,y)%4;
                    for(int j=3;j<Lift;j++)
                    {
                        int line=(u+(j+drop)/4)%9;
                        int c=j<6 ? 0x24181a : j<12 ? 0x42242c : 0x603640;
                        if(line==0 || (u+2*j)%19==0) c=0x311c23;
                        if(line==1 && j>6) c=j>10 ? 0xa36b52 : 0x684045;
                        if(j>=Lift-3-drop) c=(u+j)%3==0 ? 0x5c6225 : 0x39441a;
                        if(j>=Lift-1-drop/2) c=0x727c2a;
                        Dot(i,j+bevel,c);
                    }
                }
                if(front && !stair)
                {
                    int a=west ? 8 : 3, b=Fleck(x,y)%4;
                    Fill(a,7+b,5,2,0x271520);
                    Fill(a-1,9+b,7,1,0x663044); Fill(a,10+b,5,1,0xaf5361);
                    Fill(a,9+b,5,1,0xd48979); Dot(a+1,10+b,0xefba7d);
                    if(b>0)
                    {
                        Fill(a-2,5+b,4,2,0x341c25); Fill(a-2,7+b,4,1,0xb95861);
                        Dot(a-1,7+b,0xfab77f);
                    }
                }
            }
        }
    }
}
