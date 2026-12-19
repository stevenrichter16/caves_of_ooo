using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            internal void DrawSkycup(UpperLevelLayout plan,int x,int y,bool forest)
            {
                bool left=!plan.TrySupport(x-1,y,out _),right=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i,edge=Math.Min(left?i:W,right?15-i:W);
                    int round=stair?0:edge switch{0=>7,1=>5,2=>3,3 or 4=>2,5 or 6=>1,_=>0};
                    int lip=Lift+(front && !stair?round+u/37%2:0);
                    int line=Lift+24-(back && !stair?round+u/43%2:0);
                    for(int j=lip;j<line;j++)
                    {
                        int v=(Zone.Height-y)*24+j,n=Fleck(u,v);
                        int d=Math.Min(edge,back?line-1-j:24);
                        int c=forest?0xb38568:0xcd9984;
                        if(n%29==0)c=forest?0x9a725d:0xb78373;
                        if(n%57==0)c=forest?0xcb987a:0xe3ae8a;
                        if((v+u/5+u/27)%53==0 && n%3>0)c=forest?0xc4906c:0xdca88d;
                        if(d==0)c=forest?0x785552:0x976759;
                        else if(d==1)c=forest?0xd7a475:0xf4c39b;
                        if(d<4 && n%4!=0 && Fleck(u/7,v/8)%(forest?3:11)==0)
                            c=d==0?0x626132:d==1?0xc5ba59:0x8c8639;
                        Dot(i,j,c);
                    }
                    if(!front)continue;
                    if(stair && foot.y>y){CutStone(i,0);continue;}
                    int b=lip-Lift;
                    Fill(i,b,1,4,0x291626,103);
                    for(int k=0;k<Lift-3;k++)
                    {
                        int split=(u+k/4+u/27)%23;
                        int seam=(k+u/19%2)%8;
                        int c=k==0?0xf6c595:k==1?0xd89973:edge==0 || k>=13?0x502e36:
                            seam==0 || split==0?0x683842:seam==1 || split==1?0xb67258:
                            k>=9?0x794248:0x99504b;
                        if(k<7 && Fleck(u/5,y)%(forest?3:10)==1)
                            c=k==0?0xe0d36b:k<=2?0x9b9c49:k<=4?0x777235:0x5a462f;
                        Dot(i,lip-k,c);
                    }
                }
            }

        }
    }
}
