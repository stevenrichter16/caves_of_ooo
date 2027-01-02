using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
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
                            if (path && fleck%65<=1) c=0x908339;
                            if (edge>0 && edge<6 && fleck%6==0) c=0x74832a;
                            if (edge==0) c=0x273622;
                            if (front && j-Lift<3 && side>0)
                                c=(fleck+seed)%3==0?0xa5a133:0x7f8f2b;
                            if (back && Lift+23-j<4 && side>0)
                                c=Lift+23-j==0?0x26311b:lump%3==1?0x596b21:0x4f601e;
                            // Groups of short splayed leaves. Anchor by
                            // world position and break the regular ledge lip.
                            int sprig=(u+9*y)%13-6;
                            int curl=front?j-Lift:Lift+23-j;
                            if ((front||back) && side>1 && Abs(sprig)<=3 &&
                                Fleck((u+9*y)/13,y)%7<4 && curl<6-Abs(sprig))
                            {
                                int strand=(sprig+(curl<3?0:5))&1;
                                c=strand==0?0x394717:0x798b2c;
                                if (curl==5-Abs(sprig))c=0x9aaf38;
                                if (curl==4 && seed%9<2)c=0xf5c663;
                            }
                            if (cheek && side<5 && old.r>old.b*1.4f)continue;
                        }
                        Dot(i,j,c,old.a);
                    }
                }
            }
        }
    }
}
