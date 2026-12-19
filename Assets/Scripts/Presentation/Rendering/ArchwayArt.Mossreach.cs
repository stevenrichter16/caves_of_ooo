using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // The turf grows in mats. Exposed roots run down into the
            // undercut, with little violet brackets in the deeper folds.
            internal void DrawMossreach(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), rear=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot), side=stair && foot.y==y;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i,k=Fleck(u,y),d=Min(west ? i : W,east ? W-1-i : W);
                    int round=d switch {0=>8,1=>6,2=>4,3=>3,4 or 5=>2,6 or 7=>1,_=>0};
                    int rise=front && !stair ? round+(int)(1.1+Sin(.101*u)) : 0;
                    int cap=Lift+rise, back=Lift+24-(rear && !side ? round+Fleck(u/6,y)%2 : 0);
                    for(int j=cap;j<back;j++)
                    {
                        int v=24*(Zone.Height-y)+j, n=Fleck(u,v);
                        int mat=Fleck((u+v/3)/7,(v+u/6)/5);
                        int c=(mat%4) switch {0=>0x485724,1=>0x4e6023,2=>0x465520,_=>0x536326};
                        if(n%7==0) c=0x3b4e20;
                        if(n%13==0) c=0x637027;
                        if(n%41==0) c=0x8e8b33;
                        if(!side && d<2 || rear && j>=back-2) c=n%3==0 ? 0x727823 : 0x364716;
                        if(front && j==cap) c=k%3==0 ? 0x999135 : 0x768426;
                        if(stair && (side ? (foot.x<x ? i : 15-i)<6 : j<cap+5))
                            c=n%4==0 ? 0x83702d : 0x675627;
                        Dot(i,j,c);
                    }
                    if(rear && d>2 && k%11==0)
                    {
                        Fill(i,back-3,1,4,0x384c19);
                        Dot(i-1,back,0x79912b); Dot(i,back+1,0xb6ac46);
                    }
                    if(!front) continue;
                    if(stair && !side) { FlightColumn(i,0,Lift); continue; }
                    Fill(i,rise,1,4,0x0b1410,134);
                    int tail=Fleck(u/3,y)%5;
                    for(int j=3;j<Lift;j++)
                    {
                        int n=Fleck(u,j), root=(u+(j+tail)/6)%7;
                        int c=j<6 ? 0x1c1917 : j<11 ? 0x372321 : 0x503225;
                        if(root==0) c=0x231b19;
                        if(root==1 && j>5) c=j<10 ? 0x513322 : 0x72452a;
                        if(j>=Lift-3-tail) c=n%3==0 ? 0x374315 : 0x2c3715;
                        if(j>=Lift-2) c=n%3==0 ? 0x84902a : 0x536617;
                        Dot(i,rise+j,c);
                    }
                    if(k%9==1)
                    {
                        Fill(i,cap-6-tail,1,5+tail,0x334a15);
                        Dot(i,cap-5-tail,0x78912b); Dot(i-1,cap-3,0x869734);
                    }
                }
                if(front && !stair && Fleck(x,y)%3==0)
                {
                    int a=west ? 9 : 4;
                    Fill(a,8,5,2,0x27191e); Fill(a+1,10,3,1,0x713f3e);
                    Fill(a,9,4,1,0xb9715c); Dot(a+1,9,0xe5a178);
                    Fill(a-2,6,3,2,0x522c32); Dot(a-1,7,0xce8969);
                }
            }
        }
    }
}
