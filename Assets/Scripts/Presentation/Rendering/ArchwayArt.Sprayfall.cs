using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            internal void DrawGorgeRock(UpperLevelLayout plan,int x,int y,bool span)
            {
                bool left=!plan.TrySupport(x-1,y,out _), right=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), back=!plan.TrySupport(x,y-1,out _);
                bool stairs=plan.TryStair(x,y,out _);
                if(span)
                {
                    // Two long halves, stripped bark outwards, lashed at each end.
                    for(int i=0;i<W;i++)
                    {
                        int u=left ? i : 15-i;
                        for(int j=0;j<24;j++)
                        {
                            int v=y*24+23-j,n=Fleck(u,v/8);
                            int bark=2+(v/7)%2;
                            int c=u==0 || u==15 ? 0x3d2527 : u==1 ? 0x603226 :
                                u<bark ? 0x865137 : u==bark ? 0xf4c27c :
                                n%7==0 ? 0x9c5b32 : n%5==0 ? 0xdd9b4b : 0xbe7b40;
                            if(u>4 && u<14 && Fleck(i,v)%46==0)c=0xf2bb72;
                            if((j is 4 or 8 && plan.TrySupport(x,y+1,out var below) && below==UpperSupport.Solid) ||
                               (j is 16 or 20 && plan.TrySupport(x,y-1,out var above) && above==UpperSupport.Solid))
                            {
                                Dot(i,Lift+j-1,0x42251e);
                                c=u%3==1 ? 0xb77945 : 0xf4ca7f;
                            }
                            Dot(i,Lift+j,c);
                        }
                    }
                    return;
                }
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i,edge=Math.Min(left?i:16,right?15-i:16);
                    int bend=stairs ? 0 : edge switch {0=>5,1=>3,2 or 3=>2,4 or 5=>1,_=>0};
                    int lip=Lift+(front ? bend+(u/11)%2 : 0);
                    int rear=Lift+24-(back ? bend+(u/17)%2 : 0);
                    for(int j=lip;j<rear;j++)
                    {
                        int v=(Zone.Height-y)*24+j,n=Fleck(u,v);
                        int shade=(Fleck(u/13,v/8)%3) switch { 0=>0xc18e75,1=>0xc09076,_=>0xc49178 };
                        // Follow short faults in the stone. Stop and branch
                        // inside a plate instead of drawing across the shelf.
                        int a=u/41,b=v/31,seed=Fleck(a,b),dx=u%41,dy=v%31;
                        int seam=dy-(8+seed%9+(seed%2==0?dx:40-dx)/5+Fleck(u/4,b)%3);
                        if(seed%3==0 && dx>4 && dx<36 && seam==0 && n%5!=0) shade=0xe8b786;
                        else if(seed%3==0 && dx>12 && dx<23 && seam==(23-dx)/2) shade=0xd9a87e;
                        else if(n%31==0)shade=0xb38269;
                        else if(n%43==0)shade=0xd7a27a;
                        if(edge==0 || back && j==rear-1)shade=0x855143;
                        else if(edge==1 || back && j==rear-2)shade=0xe1ab7a;
                        Dot(i,j,shade);
                    }
                    if(!front)continue;
                    int depth=lip-Lift;
                    Fill(i,depth,1,3,0x2e1822,95);
                    for(int j=depth+3;j<=lip;j++)
                    {
                        int h=lip-j;
                        int drift=(u/8+u/19)%3;
                        int line=(h+drift)%5;
                        int c=h==0 ? 0xf2bf87 : h==1 ? 0x995c42 :
                            h>=Lift-4 || edge==0 ? 0x45292b :
                            line==0 ? 0x593032 : line==1 ? 0xa36147 : 0x824636;
                        if(h>2 && (u+h/6)%19==2)c=0x532d2c;
                        if(h<4 && Fleck(u/5,y)%9==0)c=h==0 ? 0xc3ad46 : 0x626529;
                        Dot(i,j,c);
                    }
                }
                if(stairs)return;
                int speck=Fleck(x,y);
                if(back && speck%3!=0)
                {
                    int root=5+speck%6;
                    Fill(root-3,Lift+17,7,1,0x865237);
                    for(int blade=-2;blade<=2;blade++)
                    {
                        int h=3+Fleck(root+blade,y)%4;
                        for(int j=0;j<h;j++)
                        {
                            int px=root+blade*(j+1)/3;
                            Dot(px+1,Lift+17+j,0x5f5429);
                            Dot(px,Lift+17+j,j==h-1?0xf0cf64:j>1?0xbbab4a:0x898238);
                        }
                    }
                }
                else if(!front && speck%5==2)
                {
                    for(int j=0;j<4;j++)
                    {
                        int u=3+Fleck(x+j,y)%9,v=Lift+7+Fleck(x,y+j)%9;
                        Fill(u,v,2+j%2,1,0x976450);
                        Fill(u,v+1,1+j%2,1,0xe2b48b);
                    }
                }
            }
        }
    }
}
