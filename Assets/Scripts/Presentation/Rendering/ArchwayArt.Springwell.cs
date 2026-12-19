using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Moss grows over the shoulders in clumps. A few long root
            // strands pick up the violet of the living columns below.
            internal void DrawSpringwell(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool stairs=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=W*x+i;
                    int side=Min(west?i:W,east?W-1-i:W);
                    int taper=side switch {0=>9,1=>7,2=>5,3=>4,4=>3,5=>2,6 or 7=>1,_=>0};
                    int curve=front && !stairs ? taper+(int)(1.6+1.5*Sin(u*.128)) : 0;
                    int lip=Lift+curve;
                    int far=Lift+24-(back ? taper+Fleck(u/7,y)%2 : 0);
                    for(int j=lip;j<far;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int mat=Fleck((u+v/3)/6,v/5);
                        int color=(mat%5) switch {0=>0x435c25,1=>0x4c6226,2=>0x4e672b,_=>0x465f2a};
                        if(n%9==1) color=0x344f24;
                        if(n%13==0) color=0x687b30;
                        if(n%71==0) color=0xad994c;
                        if(side<2 || back && j>=far-2) color=n%3==0 ? 0x7f903a : 0x30431f;
                        if(front && j<lip+2) color=n%3==0 ? 0xafad4c : 0x788932;
                        if(stairs && (foot.y!=y ? j<lip+8 : (foot.x<x ? i : 15-i)<5))
                            color=n%4==0 ? 0xa38c46 : 0x877240;
                        Dot(i,j,color);
                    }
                    if(!front) continue;
                    Fill(i,curve,1,4,0x101414,140);
                    int moss=Fleck(u/2,y)%5;
                    for(int j=3;j<Lift;j++)
                    {
                        int k=(u+Fleck(u/9,y)%3+(j+u/9)/5)%9;
                        int color=j<6 ? 0x211d20 : j<11 ? 0x34262d : 0x51383a;
                        if(k==0) color=0x211b24;
                        if(k==1 && j>=6) color=j>10 ? 0x8a665c : 0x594247;
                        if(k==2 && j>=10) color=0x695058;
                        if((u+j*3)%23==0 && j>6) color=0x846477;
                        if(j>=Lift-3-moss) color=(u+j)%4==0 ? 0x53652a : 0x303e22;
                        if(j>=Lift-1-moss/2) color=0x677e34;
                        Dot(i,j+curve,color);
                    }
                    if(stairs || side<3) continue;
                    int drop=Fleck(u/3,y)%8;
                    if(u%11==3 || u%11==4)
                    {
                        for(int j=1;j<=5+drop;j++)
                        {
                            int c=j>4+drop ? 0x36532a : j<4 ? 0x849b41 : 0x5c772f;
                            Dot(i,lip-j,u%11==3 ? 0x273523 : c);
                        }
                    }
                    if(u%17==3 && i>0 && i<W-2)
                    {
                        Dot(i,lip+1,0xf7d888);
                        Dot(i,lip,0xd5805c);
                        Dot(i-1,lip,0xe9ad6e);
                    }
                }
            }
        }
    }
}
