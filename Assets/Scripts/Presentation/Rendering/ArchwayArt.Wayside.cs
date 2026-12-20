using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // A thin mat of heath over fieldstone. The uneven lengths of
            // the courses are continuous through the joins between cells.
            internal void DrawWayside(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool face=!plan.TrySupport(x,y+1,out _),rear=!plan.TrySupport(x,y-1,out _);
                bool flight=plan.TryStair(x,y,out var foot),side=flight && foot.y==y;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int edge=Math.Min(west?i:W,east?W-1-i:W);
                    int corner=side ? 0 : edge switch {0=>9,1=>7,2=>5,3=>4,4=>3,5 or 6=>2,7 or 8=>1,_=>0};
                    int bend=face && !flight ? corner:0;
                    int back=Lift+24-(rear?corner:0);
                    int lip=Lift+bend;
                    for(int j=lip;j<back;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int c=Fleck(u/11,v/9)%3==0 ? 0x93994f : 0x8e9347;
                        if(n%39==0)c=0xb9af68;
                        if(n%47==0)c=0x746933;
                        if(n%71==0)c=0xa7a153;
                        if(rear && back-j<=3)c=back-j==1?0x6f623e:back-j==2?0x8b8246:0xb9aa66;
                        if(edge<3 && !side)c=edge==0?0x655735:edge==1?0x89773e:0xc1ab62;
                        if(face && j-lip<3)c=j==lip ? 0x695633 : j==lip+1 ? 0xd2c06c : 0xafa858;
                        Dot(i,j,c);
                    }
                    if(!face)continue;
                    // Just below the actual course of stone, never along
                    // the far edge or on a flat section of roadside.
                    Dot(i,bend,0x362530,104);
                    Dot(i,bend+1,0x362530,145);
                    for(int j=2;j<Lift;j++)
                    {
                        int row=j<6?0:j<12?1:2;
                        int width=row==0?14:row==1?9:12;
                        int a=u+row*5+y*3;
                        int joint=a%width,h=j%6;
                        int stone=Fleck(a/width,y*3+row);
                        bool chip=(joint==1 || joint==width-1) && (h==1 || h==5);
                        int c=joint==0 || h==0 || chip ? 0x493635 :
                            h==1 ? 0x665048 : h==5 ? 0xb6a080 :
                            stone%3==0 ? 0x967c67 : stone%3==1 ? 0x857064 : 0xa38d73;
                        if(j==2)c=0x433034;
                        if(j>12 && j>=Lift-1-Fleck(u/3,y)%4)
                            c=j<Lift-2 ? 0x535029 : 0x7a7736;
                        if(edge==0 && j>1)c=0x5b4937;
                        Dot(i,j+bend,c);
                    }
                }
                int seed=Fleck(x,y);
                if(flight || seed%3!=0)return;
                int sx=4+(seed/7)%8,sy=Lift+9+seed%5;
                // Tiny paired blossoms share the verge's yellow tips.
                Fill(sx-2,sy,5,1,0x71632f);
                Fill(sx,sy,1,4,0x566026);
                Fill(sx+2,sy+1,1,2,0x60672d);
                Dot(sx-1,sy+2,0xb1b24f);
                Dot(sx,sy+4,0xf3d678);
                Dot(sx+2,sy+3,0xefbd52);
            }

            internal void WaysideSteps(bool fromWest)
            {
                for(int i=0;i<W;i++)
                {
                    int x=fromWest?i:W-1-i;
                    int rise=2+(i/4)*5;
                    Fill(x,0,1,rise+2,0x362636,110);
                    Fill(x,3,1,rise,0x705347);
                    Fill(x,rise,1,23,0x433035);
                    Fill(x,rise+1,1,21,(i%4) switch {0=>0x71574b,1=>0xaa8d70,2=>0xd7bd93,_=>0xf3d7a9});
                    if(i%4==0)Fill(x,3,1,rise+1,0x523d3b);
                    Dot(x,rise+19,0xa88e73);
                }
            }
        }
    }
}
