using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Broad local flagstones with a rolled limestone curb. The stones
            // are staggered in world space, including the turn over the fork.
            internal void WaypostPaving(UpperLevelLayout plan,int x,int y,bool span)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool back=!plan.TrySupport(x,y-1,out _),front=!plan.TrySupport(x,y+1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                bool side=stair && foot.y==y;
                bool garden=!span && plan.TrySupport(x-1,y,out var join) && join==UpperSupport.Span;
                if(!garden && !span)
                {
                    int start=x;
                    while(plan.TrySupport(start-1,y,out var kind) && kind==UpperSupport.Solid)start--;
                    garden=plan.TrySupport(start-1,y,out var end) && end==UpperSupport.Span;
                }
                if(span) Fill(0,0,W,Lift,0x211a18,86);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int edge=Min(west ? i : W,east ? W-1-i : W);
                    int round=side || span ? 0 : Max(0,5-edge);
                    int lo=front ? round : 0,hi=24-(back ? round : 0);
                    for(int j=lo;j<hi;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int d=Min(side ? W : edge,Min(front ? j-lo : W,back ? hi-1-j : W));
                        int grain=Fleck(u,v),bed=Fleck(u/6,v/7);
                        int row=v/8,col=(u+row*7)/14;
                        int rim=(u+row*7)%14;
                        int c=(Fleck(col,row)%4) switch
                        {
                            0=>0xb99668,1=>0xbea479,2=>0xb59970,_=>0xc9aa7a
                        };
                        if(v%8==0 || rim==0)c=0x90774f;
                        else if(v%8==7 || rim==1)c=0xd3b786;
                        else if(grain%13==0)c=0xa18556;
                        // Soil and moss collect where the traffic dies away.
                        if(!span && (garden || d<3+bed%3) && d>1)
                        {
                            c=bed%3==0 ? 0x7a823d : 0x878b48;
                            if(grain%9==1)c=0x54612e;
                            if(grain%15==3)c=0xaba459;
                        }
                        if(d==2)c=0x826941;
                        if(d==1)c=0xe5c88e;
                        if(d==0)c=0x967948;
                        Dot(i,Lift+j,c);
                    }
                    if(!front || span)continue;
                    Fill(i,lo,1,2,0x201a0f,75);
                    Fill(i,lo+2,1,2,0x27180d,136);
                    for(int j=4;j<Lift;j++)
                    {
                        int joint=(u+(j>=11 ? 6 : 0))%13;
                        int c=j==4 ? 0x4a331e : joint==0 || j==11 ? 0x674e32 :
                            j==10 || j==17 ? 0xd2b379 : joint==1 ? 0xc29a64 :
                            j>11 ? 0xac8857 : 0x907047;
                        if(edge==0)c=0x78532d;
                        if(j>=14 && Fleck(u/5,y)%5==0)c=j==14 ? 0x535928 : 0x828339;
                        Dot(i,lo+j,c);
                    }
                }
                if(span && front)
                {
                    int first=x,last=x;
                    while(plan.TrySupport(first-1,y,out var a) && a==UpperSupport.Span)first--;
                    while(plan.TrySupport(last+1,y,out var b) && b==UpperSupport.Span)last++;
                    Arch(x-first,(last-first+1)*W);
                }
                if(!span || side)return;
                // Capped bridge edges run along the span, never across the path.
                if(back)
                {
                    Fill(0,Lift+20,W,6,0x725435);
                    Course(Lift+21,5,4,true);
                }
                if(west || east)
                {
                    int at=west ? 0 : W-4;
                    for(int j=0;j<24;j++)
                    {
                        Fill(at,Lift+j,4,1,0x6f5034);
                        if(j%8!=0)Fill(at+1,Lift+j,2,1,j%8==7 ? 0xf1d69a : 0xc3a16a);
                    }
                }
            }
        }
    }
}
