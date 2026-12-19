using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Bands run along the fossil grain in world pixels. The open
            // socket remains below the live ore sprite after a mining turn.
            internal void DrawHeartwood(UpperLevelLayout plan,int x,int y,bool deposit,bool root)
            {
                bool left=!plan.TrySupport(x-1,y,out _),right=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i, edge=Math.Min(left?i:W,right?15-i:W);
                    int trim=stair?0:edge switch {0=>7,1=>4,2=>3,3 or 4=>2,5 or 6=>1,_=>0};
                    int lip=Lift+(front && !stair ? trim+u/53%2:0);
                    int line=Lift+24-(back && !stair ? trim+u/37%2:0);
                    for(int j=lip;j<line;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int across=root?u:v,along=root?v:u;
                        int phase=across+Math.Abs(along%113-56)/14;
                        int wave=(phase+Math.Abs(along%29-14)/11)%13;
                        int n=Fleck(u,v);
                        int c=root ? 0xb9866c : 0xd49d74;
                        if(wave==0 && n%4!=0)c=root?0xa67462:0xc18a67;
                        if(wave==1 && n%6!=0)c=root?0xcc9874:0xe3ad7a;
                        if(n%37==0)c=0xe6b283;
                        if(n%49==0)c=0xaf7659;
                        if(deposit)
                        {
                            int a=j-Lift-7,b=i-8;
                            int d=3*a*a+b*b;
                            if(d<51)c=d<22?0x6b4343:0xa77161;
                            if(d>=40 && d<65 && n%4!=0)c=n%3==0?0xffe4ad:0xe2bea3;
                        }
                        if(edge==0 || back && j==line-1)c=root?0x804e42:0x935741;
                        else if(edge==1 || back && j==line-2)c=0xe7ae7c;
                        Dot(i,j,c);
                    }
                    if(!front)continue;
                    if(stair && foot.y>y){CutStone(i,0);continue;}
                    int baseY=lip-Lift;
                    Fill(i,baseY,1,3,0x291622,100);
                    for(int j=baseY+3;j<=lip;j++)
                    {
                        int h=lip-j;
                        int split=(u+h/6+u/27)%19;
                        int band=(h+u/13%2)%5;
                        int c=h==0?0xffce92:h==1?0xa96647:h>=Lift-4 || edge==0?0x47252b:
                            band==0?0x64313a:band==1?0xac6348:0x874039;
                        if(root && h>1 && h<Lift-4)c=split<4 ? 0x613239 : 0x82463e;
                        if(h>2 && split==0)c=0x542730;
                        if(h>=2 && h<10 && split==1)c=0xbd7653;
                        if(h<5 && Fleck(u/7,y)%9==1)c=h==0?0xd5aa4e:h<3?0x817331:0x51402a;
                        Dot(i,j,c);
                    }
                }
            }
        }
    }
}
