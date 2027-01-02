using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        internal readonly bool MarketBank;

        readonly partial struct Painter
        {
            // Narrow flights are sawn from disused carts. Continue the top
            // board under the first footfall. Split at the same height as
            // the moss atlas so a body at ground level stands on the steps.
            internal void TurfFlight(bool fromWest, bool head)
            {
                for (int i=0; i<W; i++)
                {
                    int x=fromWest?i:W-1-i;
                    int baseY=1+(i/4)*5;
                    for (int j=head?24:0; j<(head?Lift+24:24); j++)
                    {
                        int r=j-baseY;
                        if (r>23) continue;
                        int m=i%4;
                        int ink=m switch { 0=>0x46271c, 1=>0xa66135, 2=>0xebad62, _=>0xffdd8f };
                        if (r<0) ink=m==0?0x221819:m==1?0x72402a:0x412425;
                        if (r==0 || r==23 || j==0) ink=0x201619;
                        if (r==1 || r==22) ink=m==0?0x46271c:r<2?0x86502f:0xf3cd7f;
                        if (m==2 && (r==4 || r==19)) ink=0x412425;
                        if (m==3 && (r==5 || r==20)) ink=0xffecab;
                        if (m==3 && r>7+i/4 && r<13) ink=0xd99750;
                        Dot(x,j,ink);
                    }
                }
            }

            void MarketLanding(bool side,bool fromWest)
            {
                if (side)
                {
                    for(int i=0;i<9;i++)
                    for(int j=0;j<24;j++)
                    {
                        int u=fromWest?i:W-1-i;
                        if(i==8 && j%7<4) continue;
                        int c=(i%4) switch
                        {
                            1=>0xbb7741, 2=>0xf2bd71, 3=>0xe2a352, _=>0x46271c
                        };
                        if (j==0 || j==23) c=0x302020;
                        if (j==1 || j==22) c=0xb77943;
                        if ((j==3 || j==20) && i%4==2) c=0x4b2a1e;
                        if (i==8) c=0x574820;
                        Dot(u,Lift+j,c);
                    }
                    return;
                }
                for (int j=1; j<Lift+7; j++)
                for (int i=0; i<W; i++)
                {
                    int sideDistance=Min(i,15-i);
                    int ink=((j-1)%6) switch
                    {
                        0=>0x281817,1=>0x75412c,2=>0xa36238,
                        3=>0xffdb8d,4=>0xeeb368,_=>0xc88746
                    };
                    if (sideDistance==0) ink=0x41231b;
                    if (sideDistance==1) ink=j%6<3?0x714323:0xe3a451;
                    if (sideDistance==3 && j%6==5) ink=0x573021;
                    if (j==Lift+6 && (i<3 || i>10)) ink=0x58491c;
                    Dot(i,j,ink);
                }
            }

            // Turf shelves for a rolling market. Keep the spring bank's
            // exact silhouette, joins, cut cheeks and both stair directions.
            // Worn moss runs the length of a pitch. A few old cart boards
            // shore up the lowest course. No recess reads as a third way up.
            internal void KeepTurf(UpperLevelLayout plan, int x, int y)
            {
                bool back=!plan.TrySupport(x,y-1,out _);
                bool front=!plan.TrySupport(x,y+1,out _);
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool landing=plan.TryStair(x,y,out var foot);
                bool cheek=landing && foot.y==y;
                bool first=x<40;
                int aisle=first ? 247-x*3 : 544-x*3;
                for(int i=0; i<W; i++)
                {
                    int u=x*W+i;
                    int side=Min(west?i:W,east?W-1-i:W);
                    int seed=Fleck(u/3,y*5);
                    int thickness=2+seed%3+Fleck(u/8,y)%3;
                    for(int j=2; j<Lift+24; j++)
                    {
                        int k=start+Stride*j+i;
                        var old=pixels[k];
                        if(old.a<230 || side==0 || (landing && !cheek && j<Lift+6)) continue;
                        if(cheek && side<8 && old.r>=old.g) continue;
                        int v=y*24+Lift+23-j;
                        int fleck=Fleck(u,v);
                        int lump=Fleck((u+fleck%3)/6,(v+fleck%2)/4);
                        int c;
                        if (j<Lift)
                        {
                            if (!front) continue;
                            int r=Lift-j;
                            int t=(u+11*y)%49;
                            int peg=(u+19*y)%41;
                            bool brace=peg<5 || t<2;
                            int grade=(r+1)%6;
                            c=grade switch
                            {
                                0=>0x302020, 1=>0x935738, 2=>0x77412e,
                                3 or 4=>lump%4==0?0x603827:0x5e352c, _=>0x432627
                            };
                            if (grade>=2 && t>=9 && t<15 && lump%3==1) c=0x754231;
                            if (brace) c=peg switch
                            {
                                1=>0xb47a40, 2=>0x84502b, 3=>0x5c3324, _=>0x311924
                            };
                            if (r<6 || side<=1 || j<4) c=brace?0x503121:0x301e24;
                            if (r<thickness+2) c=0x202613;
                            if (r<thickness) c=r<3?0x58641e:0x394816;
                            if (r==1 && fleck%4!=0)c=0x80872c;
                            if (seed%13==1 && r<=thickness+5)
                                c=u%3==0?0x292a16:u%3==1?0x808631:0x555a19;
                            if (seed%13==1 && u%3==1 && r==thickness+5)c=0x9d9242;
                            // A slack line on a few longer boards.
                            int knot=(u+7*y)%83;
                            if (knot<=24 && (y==9 || y==21 || y==18))
                            {
                                int drop=13-(knot-12)*(knot-12)/16;
                                if (r==drop+1) c=0x231a19;
                                if (r==drop) c=fleck%3==0?0xb77e3c:0xe2af5b;
                            }
                        }
                        else
                        {
                            int edge=Min(side,Min(back?Lift+23-j:24,front?j-Lift:24));
                            int wear=Abs(v-aisle);
                            bool path=wear<16+lump%10;
                            c=(lump%6) switch
                            {
                                0=>0x414f1c,1=>0x465322,2=>0x4e5b25,_=>0x475723
                            };
                            if (path) c=lump%5==0?0x666126:0x5d6122;
                            // Tight, interrupted wheel wear on the route between
                            // pitches. Scuffs widen where the carts turn.
                            int rut=Abs(wear-10);
                            int skid=Fleck(u/14,(v+u*3/16)/4);
                            if(rut<3 && skid%7<5 && path)
                                c=rut==2?0x696525:skid%4==1?0x88712e:0x78682c;
                            if (path && fleck%65<=1) c=0x908339;
                            if (side<4 && !cheek) c=side==1?0x27341a:0x697f2d;
                            if (edge>0 && edge<6 && fleck%6==0) c=0x74832a;
                            if (edge==0) c=0x273622;
                            if (front && j-Lift<3 && side>0)
                                c=(fleck+seed)%3==0?0xa5a133:0x7f8f2b;
                            if (back && Lift+23-j<6 && side>0)
                                c=(Lift+23-j) switch
                                {
                                    0 or 1=>0x19231a, 2=>0x39431c,
                                    3=>seed%3==2?0x818c31:0xa29838,
                                    _=>lump%3==1?0x596b21:0x4f601e
                                };
                            // Groups of short splayed leaves. Anchor by
                            // world position and break the regular ledge lip.
                            int run=(u+9*y)/17;
                            int leaf=Fleck(run,y);
                            int sprig=(u+9*y)%17-5-leaf%6;
                            int curl=front?j-Lift:Lift+23-j-2;
                            if ((front||back) && side>1 && Abs(sprig)<=4 && curl>=0 &&
                                (leaf%9<3 || Fleck(run/3,7*y)%5==1))
                            {
                                int tip=6+leaf%4-Abs(sprig+(leaf%3-1))+(sprig%2)*2;
                                if(curl<=tip)
                                {
                                    int strand=(sprig+(curl<3?0:5))&1;
                                    c=strand==0?0x394717:0x798b2c;
                                    if (curl==tip)c=0xa2ac41;
                                    if (curl>=tip-1 && leaf%7==2 && Abs(sprig)<2)c=0xf2c162;
                                }
                            }
                            if (cheek && side<5 && old.r>old.b*1.4f)continue;
                        }
                        Dot(i,j,c,old.a);
                    }
                }
                if (landing) MarketLanding(cheek,foot.x<x);
            }
        }
    }
}
