using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingImprint
    {
        // Only the authored freight bed and old approaches have continuous
        // shoulders. Replacement paving elsewhere keeps its local joins.
        readonly bool[] road = new bool[Zone.Width*Zone.Height];
        internal bool OnRoad(int x,int y) => Palette is 32 or 40 && road[y*Zone.Width+x];

        internal enum PassingPlace { Halt, Apron, Blown }

        internal static PassingPlace BayOf(int x,int y,int seed)
            => (PassingPlace)((x+y+(seed%3+3)%3)%3);

        // A wide shoulder where a second cart stopped, a loading apron of
        // dressed stone or an open turn whose return the wind has erased.
        // In all three, one uninterrupted pair carries the through traffic.
        void Cartway(BeatingCompositionPlan p)
        {
            var address=WorldMap.FromZoneID(p.ZoneID);
            var place=BayOf(address.x,address.y,p.Seed);
            bool across=p.RoadEastWest;
            int count=across?Zone.Width:Zone.Height, breadth=across?Zone.Height:Zone.Width;
            int stride=across?16:24, cross=across?24:16;
            int middle=(count-1)/2*stride+stride/2;
            int length=across?102:112;
            int start=N(70),side=wind,arrival=N(2)==0?1:-1;
            // Fill the whole mask before the first stroke. A trailing
            // fleck can straddle the next section regardless of paint order.
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
                road[y*Zone.Width+x]=p.IsRoad(x,y);
            System.Span<int> starts=stackalloc int[count],ends=stackalloc int[count];
            for(int j=0;j<count;j++)
            {
                int first=breadth*cross,last=0;
                for(int q=0;q<breadth;q++)
                {
                    int x=across?j:q,y=across?q:j;
                    if(!road[y*Zone.Width+x]) continue;
                    first=Min(first,q*cross);
                    last=Max(last,(q+1)*cross);
                }
                starts[j]=first;
                ends[j]=last;
            }
            double prior=p.RoadCentre(0);
            for(int j=0;j<count;j++)
            {
                int first=starts[j],last=ends[j];
                double here=p.RoadCentre(j),next=p.RoadCentre(Min(count-1,j+1));
                for(int k=0;k<stride;k++)
                {
                    int s=j*stride+k;
                    double t=(k+.5)/stride-.5;
                    double curvature=t<0 ? here-prior : next-here;
                    double slope=cross*curvature/stride;
                    double factor=Sqrt(1+slope*slope);
                    double turn=(s-middle)*arrival/(double)length;
                    double bay=Feather(Abs(turn));
                    double loose=Sin(.029*s+start)+.61*Sin(.075*s);
                    double axis=(here+.5+t*curvature)*cross;
                    double hub=axis+loose-side*bay*(place==PassingPlace.Apron?6:4);
                    double radius=Min(11*factor,Min(hub-first,last-hub)-3);
                    double gauge=Max(7,radius+.34*Sin(.057*s));
                    double verge=Min(1.42*cross,29*factor)+2.5*Sin(.052*s+start);
                    double near=verge+Feather(Abs(turn+.07)*.96)
                        *(place==PassingPlace.Apron?1.95:1.77)*cross;
                    double far=verge+Feather(Abs(turn-.18)*1.24)
                        *(place==PassingPlace.Halt?.54:1.08)*cross;
                    double gust=place==PassingPlace.Blown ?
                        Feather(Abs(turn+.17)*2) : 0;
                    // Feather the exposed ends as well as the sides of a
                    // shoulder. At a bend the next slice can be narrower.
                    Shoulder(across,s,hub,side,near,far,loose,gust,starts,ends,stride);
                    if(N(9)==0)
                    {
                        int flank=N(2)==0 ? 1 : -1;
                        int margin=(int)(hub+side*flank*((flank>0?near:far)-3+N(10)));
                        Scatter(across,s,margin,2+N(9),N(5)==0);
                    }
                    if(N(11)==0) Scatter(across,s,(int)hub+N(10)-5,2+N(5),false);
                    if (bay>.025)
                    {
                        if (place==PassingPlace.Apron)
                            Unloading(across,s,(s-middle)*arrival,hub,side,cross,bay,start);
                        else
                        {
                            bool stop=place==PassingPlace.Halt;
                            double bend=stop ? 1.33-.14*turn-.47*turn*turn
                                : 1.42+.29*turn-.42*turn*turn;
                            double pull=hub+side*cross*bend;
                            // Stagger the ends of the parked pair. In an
                            // open bay the outside wheel all but vanishes.
                            int inside=(int)((stop?21:16)*Feather(Abs(turn+.12)));
                            int outside=(int)((stop?22:13)*Feather(Abs(turn-.22)*(stop?1.14:1.43)));
                            Wheel(across,s,pull-side*gauge,inside,true);
                            Wheel(across,s,pull+side*gauge,outside,true);
                        }
                        // A loaded cart has scrubbed sideways before
                        // straightening out. Keep the two through lines
                        // intact over the older, broken arcs.
                        if(place!=PassingPlace.Blown && bay>.12)
                        {
                            double angle=turn+.22;
                            int shoulder=(int)Round(hub+side*(gauge+4+cross*(.45-angle*.29)));
                            int wear=(int)(bay*19);
                            if(Abs(angle)<.63 && (s+start)%41>5)
                            {
                                Mark(across,s,shoulder,0x705c61,wear);
                                Mark(across,s,shoulder+side,0x75626b,wear/2);
                                Mark(across,s,shoulder-2*side,0x989691,wear);
                            }
                        }
                    }
                    for(int i=-1;i<=1;i+=2)
                    {
                        double turnIn=place==PassingPlace.Blown ?
                            Feather(Abs(turn+.17+.08*i*side)*1.86) : 0;
                        double scrape=Sin(.088*s+start*i)*.24+Sin(.193*s+4*i)*.12;
                        int pressure=(int)((22+N(6))*(.91+.13*bay+scrape)*(1-.34*turnIn));
                        Wheel(across,s,hub+i*gauge,pressure,false);
                    }
                }
                prior=here;
            }
        }

        static double Feather(double u)
        {
            if(u>=1) return 0;
            return (1-u)*(1-u)*(1+2*u);
        }

        void Mark(bool across,int s,int q,int inkColor,int amount)
        {
            int x=across?s:q,y=across?q:s;
            if ((uint)x<W && (uint)y<H && road[y/24*Zone.Width+x/16])
                Dot(x,y,inkColor,amount,Paving);
        }

        // Long, soft scuffs meet a narrow, polished band. Leave windblown
        // edges uneven so the impression never outlines a square of paving.
        void Shoulder(bool across,int s,double hub,int side,double near,double far,double loose,
                      double gust,System.ReadOnlySpan<int> starts,System.ReadOnlySpan<int> ends,int stride)
        {
            int j=s/stride, k=s%stride;
            int first=starts[j],last=ends[j];
            for(int q=first;q<last;q++)
            {
                double off=(q-hub)*side;
                double edge=off>0?near:far;
                double d=Abs(off);
                int margin=Min(q-first,last-1-q);
                if(j>0 && k<13)
                    margin=Min(margin,k+Max(0,Min(q-starts[j-1],ends[j-1]-1-q)));
                if(j+1<starts.Length && stride-k<=13)
                    margin=Min(margin,stride-1-k+Max(0,Min(q-starts[j+1],ends[j+1]-1-q)));
                double wear=Min(edge-d,margin-5);
                if(wear<8)
                {
                    int drift=(int)((8-wear)*2.22)+N(5);
                    Mark(across,s,q,0x9a9991,Min(31,drift));
                }
                else if(gust>.12)
                    Mark(across,s,q,0x9b998d,(int)(gust*20)+N(3));
                else if(d<6+loose)
                    Mark(across,s,q,0x8d8a84,6+N(5));
                else if (N(d>14?116:390)==0)
                {
                    int n=1+N(4);
                    for(int i=0;i<n;i++) Mark(across,s+i,q,Red,15+N(5));
                    Mark(across,s+1,q-1,Glaze,19);
                }
            }
        }

        void Wheel(bool across,int s,double at,int wear,bool parked)
        {
            if(wear<2) return;
            int q=(int)Round(at);
            int width=parked?3:4;
            for(int i=-width;i<=width;i++)
            {
                int d=Abs(i);
                if (d>=width-1 && N(5)<2 || parked && N(6)==0) continue;
                int hue=i switch
                {
                    -1 => 0x796e76, 0 => 0x665b6a, 1 => 0x786a66,
                    2 => 0x988d83, _ => i<0?Red:0x888688
                };
                int force=d>2?wear/2:wear;
                if(i!=0 && N(4)==0) force/=2;
                if(i==1 && N(4)==0) hue=Honey;
                Mark(across,s,q+i,hue,force);
            }
            if(N(9)==0)
            {
                int r=q+(N(2)==0?3+N(4):-3-N(3));
                Scatter(across,s,r,3+N(8),false);
            }
        }

        // Small stones are displaced to the sides. Leave broad, irregular
        // gaps. Keep each scuff flatter and fainter than an actual print.
        void Scatter(bool across,int s,int q,int length,bool pebble)
        {
            int dark=N(4)==0 ? Wine : Red;
            int a=7+N(10);
            int split=3+N(5);
            int drift=N(2)==0 ? -1 : 1;
            for(int i=0;i<length;i++)
            {
                if(i==split) q+=drift;
                if(i*3<length || N(7)>0) Mark(across,s-i,q,dark,a);
                if(i*4<length*3 && N(4)>0) Mark(across,s-i,q-1,Honey,a-3);
            }
            if(!pebble) return;
            int u=s-3-N(3);
            for(int i=0;i<3;i++)
            {
                Mark(across,u+i,q-3,Wine,i==0?14:23);
                Mark(across,u+i,q-4,i==0?Bone:Glaze,22);
            }
        }

        void Unloading(bool across,int s,int along,double hub,int side,int cross,double bay,int variant)
        {
            if (bay<.16) return;
            // Worn floor blocks of unequal length. Let the road run over
            // their lower edge, and let the drifts mask the broken ends.
            int height=Min(13,cross/2);
            for(int i=0;i<3;i++)
            {
                int offset=i==0 ? -9 : i==1 ? 3 : 13;
                int u=along+108+offset;
                int block=u/33,edge=u%33;
                int reach=51-Abs(i-1)*11;
                int loss=reach-Abs(along+offset+i*6);
                if(loss<0 || i==2 && ((block+variant)&1)!=0) continue;
                int foot=(int)Round(hub+side*(11+i*height));
                for(int j=0;j<height;j++)
                {
                    int q=foot+side*j;
                    int pressure=Min(16,loss)+N(4);
                    if(i==2) pressure=Min(pressure,1+height-j);
                    if (j==0 && (edge<4 || edge>25) || j+edge<5) continue;
                    int hue=j==0 || edge==0 ? Shadow :
                        j==1 && edge>14 || edge==1 && j<7 ? Glaze :
                        (block+i+variant)%3==1 ? 0x938d85 : 0x898181;
                    if (N(25)==0) hue=0x997764;
                    Mark(across,s,q,hue,pressure);
                }
            }
        }
    }
}
