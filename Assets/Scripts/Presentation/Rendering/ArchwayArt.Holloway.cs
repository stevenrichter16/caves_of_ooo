using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Use the same world pixel coordinates on either side of every
            // join. The cut and its shadow exist only on the exposed face.
            internal void DrawHolloway(UpperLevelLayout plan,int x,int y,int style)
            {
                bool left=!plan.TrySupport(x-1,y,out _), right=!plan.TrySupport(x+1,y,out _);
                bool rear=!plan.TrySupport(x,y-1,out _), front=!plan.TrySupport(x,y+1,out _);
                if(style==3)
                {
                    HollowaySpan(x,y,left,right,front,rear);
                    return;
                }
                bool stairs=plan.TryStair(x,y,out var foot);
                bool side=stairs && foot.y==y;
                bool orchard=style==2, grain=style==4;
                bool insetLeft=!left && !rear && !plan.TrySupport(x-1,y-1,out _);
                bool insetRight=!right && !rear && !plan.TrySupport(x+1,y-1,out _);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int edge=Min(left ? i : W,right ? W-1-i : W);
                    int curve=edge switch {0=>9,1=>6,2=>4,3=>3,4 or 5=>2,6 or 7=>1,_=>0};
                    int slope=front && !stairs ? curve : 0;
                    int cap=Lift+slope, end=Lift+24-(rear && !side ? curve : 0);
                    for(int j=cap;j<end;j++)
                    {
                        int v=(Zone.Height-y)*24+j, n=Fleck(u,v);
                        int margin=Min(side ? W : edge,Min(front ? j-cap : 24,rear ? end-1-j : 24));
                        // Round a re-entrant bend into a shallow shaded fold.
                        if(insetLeft || insetRight)
                        {
                            int corner=Min(insetLeft ? i : W,insetRight ? W-1-i : W);
                            margin=Min(margin,1+(corner+end-1-j)/2);
                        }
                        int patch=Fleck(u/7,v/5)%7+Fleck(u/4,v/3)%5;
                        int c=orchard ? (patch<3 ? 0x52752d : patch>7 ? 0x688b35 : 0x5c802f)
                            : grain ? (patch<3 ? 0x65762c : patch>7 ? 0x768634 : 0x6e7f2e)
                            : (patch<3 ? 0x62782b : patch>7 ? 0x7c902e : 0x718731);
                        // A trampling of chaff on the threshing floor, loose
                        // mulch at the berry beds and pale loam beside salt.
                        int t=Fleck(u/5,v/6)%4;
                        bool aisle=orchard && Abs(v-((Zone.Height-8)*24+Lift+12))<6+t;
                        bool exposed=margin>3+t && (orchard ? aisle || patch<3 : grain ? patch<6 : y<=15 || patch<4);
                        if(exposed)
                        {
                            c=orchard ? (aisle ? 0xa78048 : 0x866338)
                                : grain ? (patch<3 ? 0x967439 : 0x8c7434)
                                : (patch<5 ? 0xa87d3d : 0xb18b44);
                            if(n%13==1) c=grain ? 0xaf924f : 0x906831;
                            if(n%101==5)
                            {
                                Fill(i-2,j,3,1,grain || orchard ? 0xb5985f : 0xdec16b);
                                Dot(i-1,j-1,grain || orchard ? 0x8b673d : 0xcfa458);
                            }
                        }
                        else
                        {
                            if(n%19==1)c=orchard ? 0x43662a : 0x536622;
                            if(n%17==0)c=orchard ? 0x73933a : 0x889839;
                            if(margin>3 && n%149==3)
                            {
                                Dot(i-1,j-1,0x405823);
                                Dot(i-1,j,0x95a844);
                                Dot(i-2,j+1,0x7e9735);
                            }
                        }
                        if(margin==0)c=orchard ? 0x354e27 : 0x445424;
                        else if(margin==1)c=n%4==1 ? 0x728731 : orchard ? 0x849c43 : 0x98a142;
                        else if(margin==2 && n%5<2)c=orchard ? 0x6f893a : 0x859432;
                        Dot(i,j,c);
                    }
                    if(!front)continue;
                    Fill(i,slope,1,2,0x17160d,96);
                    Fill(i,slope+2,1,2,0x27180d,161);
                    // Orchard walls use smaller rubble. Short oak stakes bind
                    // the straw bank. Pale fieldstone shelves line the brine.
                    int fringe=2+Fleck(u/3,y)%3;
                    for(int j=4;j<Lift;j++)
                    {
                        int course=j<10 ? 0 : 1;
                        int shifted=u+course*5+y*7;
                        int size=orchard ? 7 : grain ? 11 : 14;
                        int seam=shifted%size, n=Fleck(shifted/size,course+y);
                        bool joint=seam==0 || j==4 || j==10;
                        int c=joint ? 0x493423 : j==9 || j==15 ? 0xb28954
                            : seam==1 ? 0x9c7849 : n%3==1 ? 0x745339 : 0x86633f;
                        if(grain && !joint)c+=0x171510;
                        if(orchard && !joint)c+=0x000707;
                        if(!orchard && !grain)
                        {
                            c=j%4==0 ? 0x513421 : j%4==3 ? 0xa4773e : 0x80582d;
                            c=((u+3)%13) switch {0 or 3=>0x482b1a,1=>0xbf8d51,2=>0x845329,_=>c};
                        }
                        if(j>=Lift-fringe)c=j==Lift-fringe ? 0x313f17 : orchard ? 0x496327 : 0x5e7025;
                        if(edge==0)c=0x403821;
                        Dot(i,j+slope,c);
                    }
                }
            }

            // Horizontal hurdles run over a hedge. The wider, longitudinal
            // grain bridge has rails at its two outside edges only.
            void HollowaySpan(int x,int y,bool left,bool right,bool front,bool rear)
            {
                bool across=front && rear;
                Fill(0,0,W,4,0x221713,58);
                for(int i=0;i<W;i++)
                for(int j=0;j<24;j++)
                {
                    int u=x*W+i, v=24*(Zone.Height-y)+j;
                    int along=across ? u : v, cross=across ? v : u;
                    int grain=Fleck(along/5,cross/10);
                    int c=(along%4) switch
                    {
                        0=>0x654028,1=>0xd49e5b,
                        _=>grain%3==0 ? 0xb67c40 : 0xac713c
                    };
                    if(Fleck(u,v)%17==2)c=along%4==0 ? 0x7f4c2a : 0x965a2f;
                    int rim=across ? Min(j,23-j) : Min(left ? i : W,right ? 15-i : W);
                    if(rim==3 && along%4==2)c=0x57331f;
                    if(rim<2)c=rim==0 ? 0x402619 : 0xe6b26b;
                    Dot(i,j+Lift,c);
                }
                if(across)
                {
                    // Leave daylight beneath the beam and at the two braces.
                    Fill(0,Lift-6,W,6,Pitch);
                    Fill(0,Lift-4,W,3,EndGrain);
                    Fill(0,Lift-2,W,1,Tie);
                    for(int i=0;i<W;i++)
                    {
                        int d=Min(i,W-1-i);
                        int rail=Lift+27-d/4;
                        Fill(i,rail,1,3,Pitch);
                        Dot(i,rail+1,Cord);
                    }
                    int pin=x%2==0 ? 1 : W-5;
                    int dir=pin==1 ? 1 : -1;
                    for(int k=0;k<8;k++)
                    {
                        Fill(pin+1+dir*k,4+k,1,4,Pitch);
                        Dot(pin+1+dir*k,6+k,Tie);
                    }
                    Fill(pin,1,4,Lift,Pitch);
                    Fill(pin+1,3,2,Lift-4,Tie);
                    Fill(pin+1,6,1,9,Hewn);
                    HollowayPeg(pin,Lift-4);
                    HollowayPeg(pin,Lift+20);
                }
                else
                {
                    for(int i=0;i<W;i++)
                    {
                        if(!(left && i==0 || right && i==W-4))continue;
                        Fill(i+1,Lift+1,2,22,Pitch);
                        Fill(i+1,Lift+2,1,20,Cord);
                        HollowayPeg(i,Lift-2);
                        HollowayPeg(i,Lift+17);
                    }
                }
            }

            void HollowayPeg(int x,int y)
            {
                Fill(x,y,4,9,Pitch);
                Fill(x+1,y+1,2,7,Tie);
                Fill(x+1,y+1,1,6,Hewn);
                Fill(x,y+3,4,1,Fibre);
                Fill(x,y+4,4,1,Cord);
                Fill(x+1,y+7,2,1,Cut);
            }

            internal void YardWell(bool dry)
            {
                // Elliptical courses, split cap stones and a rope on a spindle.
                Fill(2,0,12,3,0x182610,132);
                for(int j=1;j<=15;j++)
                {
                    int inset=j switch {1 or 15=>4,2 or 14=>2,3 or 13=>1,_=>0};
                    for(int i=inset;i<W-inset;i++)
                    {
                        int arc=Abs(2*i-15);
                        int h=j-arc*arc/72;
                        int c=h<2 || i==inset || i==15-inset ? 0x41301e :
                            h==5 || h==9 || (i+3*(h/5))%6==1 ? 0x715741 :
                            h==4 || h==8 ? 0xcfaf7c : i<9 ? 0xb69568 : 0x94724c;
                        if(h>=10)c=(i+j)%7==0 ? 0x94734a : 0xefd5a2;
                        if(j==15 || i==inset || i==15-inset)c=0x423221;
                        Dot(i,j,c);
                    }
                }
                Fill(4,10,8,4,0x372a20);
                Fill(2,11,12,2,0x372a20);
                if(!dry)
                {
                    Fill(4,10,8,2,0x32798c);
                    Fill(3,11,10,1,0x52bfc0);
                    Fill(4,11,3,1,0xb8ebdc);
                }
                for(int x=1;x<14;x+=11)
                {
                    Fill(x,12,3,10,Pitch);
                    Fill(x+1,13,1,8,Hewn);
                }
                Fill(1,19,14,4,Pitch);
                Fill(2,20,12,2,Tie);
                Fill(2,21,12,1,Cut);
                for(int i=6;i<=9;i++) Fill(i,19,1,4,i%2==0 ? Fibre : Cord);
                Fill(8,12,1,7,EndGrain);
                Fill(9,12,1,7,Cord);
            }

            internal void OrchardBush(bool picked)
            {
                Fill(1,0,14,3,0x18220d,125);
                Fill(6,2,4,9,0x402715);
                Fill(7,3,1,6,0x996433);
                for(int j=5;j<21;j++)
                for(int i=0;i<W;i++)
                {
                    int d=Min((i-4)*(i-4)+(j-10)*(j-10),Min(
                        (i-11)*(i-11)+(j-11)*(j-11),(i-7)*(i-7)+(j-15)*(j-15)));
                    int n=Fleck(i,j);
                    if(d>22+n%7)continue;
                    int c=d>19 || j<7 ? 0x20341b : n%5==0 ? 0x6c9029 :
                        n%3==2 ? 0x4b7a29 : 0x31581b;
                    if(d<16 && j>12 && n%3==1)c=0x9bb63f;
                    Dot(i,j,c);
                }
                if(!picked)
                {
                    OrchardFruit(3,11); OrchardFruit(8,16);
                    OrchardFruit(11,9); OrchardFruit(6,7);
                }
            }

            void OrchardFruit(int x,int y)
            {
                Fill(x-1,y-1,4,3,0x551c17);
                Fill(x,y,2,2,0xd13c1d);
                Dot(x,y+1,0xffbb65);
            }
        }
    }
}
