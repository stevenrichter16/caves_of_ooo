using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // The bedding planes run across tiles. Dark splits widen at the
            // foot and disappear into the upper surface, leaving a clear walk.
            internal void DrawIronstone(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),rear=!plan.TrySupport(x,y-1,out _);
                bool stairs=plan.TryStair(x,y,out var foot);
                bool side=stairs && foot.y==y;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i,edge=Math.Min(west ? i : W,east ? W-1-i : W);
                    int round=edge switch {0=>8,1=>6,2=>5,3=>4,4=>3,5 or 6=>2,7=>1,_=>0};
                    int drift=(u/53+y)&1;
                    int high=42-(rear && !side ? round+drift : 0);
                    int baseY=front && !stairs ? round+drift : 0;
                    for(int j=Lift+baseY;j<high;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int plane=(v+u/6+(int)(2*Math.Sin(u*.061)))%37;
                        int seam=(u+v/3+v/9*2)%41;
                        int c=plane<12 ? 0xd67543 : plane<23 ? 0xe7874b : 0xe4814b;
                        if(n%23==0) c=0xf29e60;
                        if(n%49==0) c=0xd87c49;
                        if(seam==0 && plane<16 || plane==0 && seam<15) c=0xad5130;
                        if(seam==1 && plane<16) c=0xf2a35e;
                        if(edge==1) c=west ? 0xffba6c : 0xbc653d;
                        if(front && j==Lift+baseY) c=0xffb76b;
                        if(front && j==Lift+baseY+1) c=0xf49f5e;
                        if(rear && j>=high-3) c=j==high-3 ? 0xffbd76 : j==high-2 ? 0xe59b61 : 0x894932;
                        if(edge==0 && !side) c=0x8e4830;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    if(stairs && !side) { DuneTreads(i,0);continue; }
                    if(edge>0) Fill(i,0,1,baseY+3,0x481d19,133);
                    for(int j=2;j<Lift;j++)
                    {
                        int cut=(u+Fleck(u/48,y)%7+j/7)%17;
                        int n=Fleck(u,j+y*24);
                        int c=j switch {
                            2=>0x542624,3=>0x6e3327,<7=>0x90412d,7=>0x783928,
                            8=>0xb96038,<14=>0xaa4e32,14=>0x964129,_=>0xd46b3a
                        };
                        if(n%11==0 && j>3) c=j>9 ? 0xc05b37 : 0xa75334;
                        if(edge==0 || cut==0) c=j<10 ? 0x642d24 : 0x8a3926;
                        else if(cut==1) c=j<10 ? 0xb45530 : 0xea8544;
                        Dot(i,j+baseY,c);
                    }
                }
                if(!stairs && rear && (east || west || Fleck(x,y)%3==0))
                {
                    Stone(6,Lift+13,3,3);
                    Stone(11,Lift+12,2,1);
                }
                else if(!stairs && front && Fleck(x,y)%3==1)
                {
                    Stone(7,Lift+6,3,2);
                    Stone(3,Lift+5,1,1);
                }
            }
        }
    }
}
