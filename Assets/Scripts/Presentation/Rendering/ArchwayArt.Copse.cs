using CavesOfOoo.Core;
using static System.Math;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly Tile splitWood, workingAxe;

        readonly partial struct Painter
        {
            // A short drag in from the actual stair opens into a left and
            // right swing. Scoring follows the timber grain. It belongs to
            // the floor even if both loose loads have already been taken.
            static int SawFloor(int u,int v,int axis,bool stage,bool along,int distance)
            {
                int x=u-axis*16-8;
                int y=v-(Zone.Height-6)*24-12;
                int n=Fleck(u,v);
                // Riven stock of three widths, scarfed rather than tiled.
                int s=along ? u : v, run=along ? v : u;
                int t=s%31;
                int off=t<8 ? t : t<13 ? t-8 : t<19 ? t-13 : t<26 ? t-19 : t-26;
                int origin=s-off;
                int start=Fleck(origin,16)%53;
                int end=(run+start)%63;
                int plank=Fleck(origin,(run+start)/63);
                int streak=Fleck(s,run/8);
                int bend=Max(0,Min(35,y+56));
                int approach=Abs(x+bend*bend/49)+Max(0,y+20);
                int departure=Abs(y+25-Min(10,x/5))+Max(0,-x)/2;
                int polished=stage ? Min(approach,departure) : Min(Abs(x),Abs(y));
                bool rub=polished+(streak%9)+(n%5)<18 && y<12;
                int col=(plank%6) switch
                {
                    0=>rub ? 0xb88c60 : 0x886049,
                    1=>rub ? 0xcb955a : 0x9c6640,
                    2=>rub ? 0xb4784c : 0x80513a,
                    3=>rub ? 0xc68a53 : 0x9d6343,
                    4=>rub ? 0xb37d52 : 0x885139,
                    _=>rub ? 0xbc936b : 0x946b53
                };
                if(streak%11==0 || n%141==0) col=rub ? 0xa76f4a : 0x6e4232;
                if(off==0) col=rub && streak%5>1 ? 0x965934 : 0x4a3029;
                if(off==1 && n%7!=0) col=rub ? 0xe1b471 : 0xbb854e;
                if(off==1 && rub && (plank&1)!=0 && end>11 && end<49 && (run+plank%7)%15<7) col=0xf7d49d;
                if(end==0) col=off==1 ? BarkLip : 0x513426;
                if((end==2 || end==60) && off==2) col=0x352526;
                if(distance<4 && off!=1) col=distance==2 ? Adze : 0x654437;
                // Old adze bites on the east side, splinters swept into the
                // back corner on the west side. Neither produces loose loot.
                if(stage && x>=14 && x<=52 && y>=-22 && y<15)
                {
                    int k=(x+40+y/2)%19;
                    int a=(y+38+x/3)%17;
                    if(k<7 && a==2) col=0x5c3c2a;
                    if(k<5 && a==3) col=0xd5a767;
                }
                if(stage && x<0 && x>=-47 && y>6 && y<29)
                {
                    int k=Fleck(u/4,v/3);
                    if (k%5==1 && v%3==(u/2)%2) col=u%4==2 ? 0xe1bd82 : 0xa57446;
                }
                return col;
            }

            // Saw cuts run across the narrow walk. Wider working boards
            // carry their grain past tile boundaries and meet at a rim joist.
            internal void CopseBoards(UpperLevelLayout plan,int x,int y,int ramp=-1)
            {
                bool left=!plan.TrySupport(x-1,y,out _),right=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),rear=!plan.TrySupport(x,y-1,out _);
                bool step=plan.TryStair(x,y,out var foot);
                bool flight=step && foot.y>y;
                bool along=front && rear && !step;
                bool fen=ramp>=0;
                bool stage=fen && plan.TrySupport(ramp-2,6,out var beam) && beam==UpperSupport.Span;
                const int edge=0x35201a, fresh=0xcf9557, grain=0x71402a;
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i;
                    for(int j=0;j<24;j++)
                    {
                        int v=24*(Zone.Height-y)+j;
                        if (fen)
                        {
                            int side=Min(left ? i : 32,right ? 15-i : 32);
                            int rim=step ? 32 : Min(side,Min(rear ? 23-j : 32,front ? j : 32));
                            int color=SawFloor(u,v,ramp,stage,along,rim);
                            if(!step && side<2) color=side==0 ? TarWood : Flax;
                            Dot(i,Lift+j,color);
                            continue;
                        }
                        int row=along ? u : v, run=along ? v : u;
                        int slat=row/(along ? 4 : 6), band=row%(along ? 4 : 6);
                        int joint=(run+slat*11)%39;
                        int n=Fleck(u,v);
                        int wood=Fleck(slat,(run+slat*11)/39)%5;
                        int c=wood switch { 0=>0x995936, 1=>0xa3673e, 2=>0xb27a47, 3=>0x945332, _=>0x9c6039 };
                        if (band==0) c=n%4==0 ? grain : 0x522d22;
                        else if (band==1) c=n%5==0 ? 0xb77642 : fresh;
                        else if (Fleck(row,run/6)%5==0 || n%23==0) c=0x81482d;
                        if(joint==0 && !along && !(left && right)) c=0x583122;
                        if((along ? j==3 || j==20 : joint==2 || joint==37) && band==2) c=edge;
                        if(!step && (left && i<2 || right && i>=14))
                            c=i==0 || i==15 ? edge : fresh;
                        Dot(i,Lift+j,c);
                    }
                    if(rear)
                    {
                        Fill(i,Lift+21,1,4,edge);
                        Dot(i,Lift+22,Tie);
                        Dot(i,Lift+23,i%6==2 ? Tie : Cut);
                    }
                    if(!front) continue;
                    if(flight) { FlightColumn(i,0,Lift); continue; }
                    // The shadow is broken by reflected sky between the legs.
                    Fill(i,6,1,6,0x0d171c,94);
                    Fill(i,11,1,10,Pitch);
                    Fill(i,13,1,4,EndGrain);
                    Dot(i,16,i%5==2 ? EndGrain : Tie);
                    Dot(i,18,Hewn);
                    Dot(i,19,i%8==4 ? Tie : Cut);
                    if(step)
                    {
                        Fill(i,1,1,10,Pitch);
                        Fill(i,2,1,8,i%4==0 ? EndGrain : Tie);
                        Dot(i,4,EndGrain);
                    }
                }
                if(!fen && !front && !rear && !step && Fleck(x,y)%3==1)
                {
                    // Loose curls of pale wood on the cutting floor.
                    for(int q=0;q<4;q++)
                    {
                        int n=Fleck(q+x*4,y), a=1+n%11, b=Lift+4+(n/11)%14;
                        Fill(a,b,3,1,EndGrain); Dot(a,b+1,0xe5ae68);
                        Dot(a+1,b+1,0xd29657); Dot(a+2,b+2,0xf1ca8c);
                    }
                }
                if(rear && (left || right || x%3==0)) Capstan(right ? 9 : 1,Lift+21);
                if(front && !step && (left || right || x%3==1))
                {
                    int pin=right ? 10 : 1;
                    for(int k=0;k<8;k++)
                    {
                        int at=pin+2+(right ? -k : k);
                        Fill(at,4+k,2,3,Pitch); Dot(at,5+k,Tie);
                    }
                    Fill(pin-2,0,10,3,0x091116,119);
                    Fill(pin,1,5,16,Pitch);
                    Fill(pin+1,2,3,12,EndGrain);
                    Fill(pin+1,5,1,10,0xa97043);
                    Fill(pin+2,4,1,10,Tie);
                    Fill(pin-1,2,5,1,0x40747a); Fill(pin+3,1,5,1,0x275761);
                    Capstan(pin,Lift-4);
                }
            }

            internal void Axe()
            {
                Fill(2,4,11,3,0x241512,130);
                for(int k=0;k<13;k++)
                {
                    int x=2+k/2;
                    Fill(x-1,5+k,4,2,0x1c1715);
                    Dot(x,6+k,0xffca75);
                    Dot(x+1,6+k,0x98492b);
                }
                Fill(4,16,9,6,0x1c1920);
                Fill(5,17,7,4,0x81919b);
                Fill(6,19,7,2,0xc6d7d0);
                Fill(8,20,3,3,Pitch); Fill(9,20,1,2,Cut);
                for(int j=0;j<7;j++)
                {
                    int x=j==0 || j==6 ? 12 : 13;
                    if(j==0) Fill(11,14,4,1,0x161721);
                    Fill(11,15+j,5,1,0x161721);
                    Fill(11,15+j,x-9,1,0x758490);
                    Dot(x+1,15+j,0xfff6c6);
                }
                Fill(12,20,3,1,0xd1e5dd);
                Fill(11,21,3,1,0x171d1c);
            }

            internal void Salvage()
            {
                // Three billets bound together. This tile is assigned to
                // the actual loose load and disappears when it is picked up.
                Fill(1,4,14,4,0x130e0d,116);
                for(int i=0;i<3;i++)
                {
                    int x=i==1 ? 3 : 1, y=6+i*3;
                    Fill(x,y,12,5,Pitch); Fill(x+1,y+1,10,3,0x935331);
                    Fill(x+2,y+3,9,1,0xffcd79);
                    Fill(x,y+1,3,3,0xe49b52); Dot(x+1,y+2,0xa56634);
                    Dot(x+8,y+2,0xd29253);
                }
                for(int i=0;i<2;i++)
                {
                    int x=5+i*5;
                    Fill(x,6,2,11,0x37241b); Fill(x,7,1,9,0xffebaf);
                    Dot(x+1,11,0xf7cd7d);
                }
            }
        }
    }
}
