using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int Peach=0xd69368, Loam=0xbc7058;

        // Separate grains and occasional grit on a level bed.
        void SlipSand()
        {
            for (int y=0;y<H;y++)
            for (int x=0;x<W;x++) Dot(x,y,Tone(Peach,N(3)-1));
            if (N(4)!=0) return;
            int cx=4+N(7), cy=5+N(10);
            for (int j=0;j<2+N(3);j++)
            {
                int x=cx-3+N(7),y=cy+N(7);
                int width=1+N(3);
                Bar(x,y,width,0xbc7758);
                Bar(x+1,y-1,width,0xf3b87d);
            }
            if (N(3)==0) Bar(cx-4,cy+3,6,0xe6a975);
        }

        // A loose bank falls away in small angular bites. Shared edges are
        // left full width. An isolated cell keeps a plate, not a vertical bar.
        static int CutBank(int mask,int x,int y,int variant)
        {
            int west=(mask&8)==0?x:24, east=(mask&2)==0?15-x:24;
            int north=(mask&1)==0?y:24, south=(mask&4)==0?23-y:24;
            int edge=Math.Min(Math.Min(west,east),Math.Min(north,south));
            int i=variant%4;
            edge=Math.Min(edge,Math.Min(west+north-3-i,east+south-6+i));
            edge=Math.Min(edge,Math.Min(east+north-2-i,west+south-4+i/2));
            return edge;
        }

        // Sand streams across the gravel. A joint keeps its center solid
        // and one loose side runs out in low shelves. Avoid a dark, square
        // cut at the line between the two materials.
        static int LooseBank(int mask,int x,int y,int v)
        {
            int w=(mask&8)==0 ? x : 60,e=(mask&2)==0 ? 15-x : 60;
            int n=(mask&1)==0 ? y : 60,s=(mask&4)==0 ? 23-y : 60;
            int corner=Math.Min(Math.Min(w+n-9,e+s-11),Math.Min(e+n-6,w+s-8));
            int bevel=Math.Min(Math.Min(w*2+n-11,e*2+s-14),Math.Min(e*2+n-10,w*2+s-11));
            int drift=(v*3+2*y+x/2)/9%3-1;
            int cutX=1+Math.Min(y,23-y)*(1+v%4)/10+drift;
            int cutY=1+Math.Min(x,15-x)*(3-v%3)/6-drift;
            int d=Math.Min(Math.Min(w,e)-cutX,Math.Min(n,s)-cutY);
            return Math.Min(d,Math.Min(corner,bevel));
        }

        void Deposit(int kind,int mask,int v,sbyte[] fractures)
        {
            if (kind==ChalkBed) { SaltShelf(mask,v,fractures); return; }
            int material=kind switch { Track=>0xdd9e6e, Gravel=>0xb97661, Clay=>0xc77f60, _=>0xe9c7a6 };
            for (int y=0;y<H;y++)
            for (int x=0;x<W;x++)
            {
                int d=kind==Track?CutBank(mask,x,y,v):LooseBank(mask,x,y,v);
                int grit=N(5);
                int depth=d+(grit==0?1:0);
                int density=kind==Track?Math.Clamp(43+d*12,18,100):
                    Math.Clamp(22+depth*13,0,100);
                int grain=0;
                if (fractures!=null)
                {
                    int k=fractures[(v/SheetCols*H+y)*W*SheetCols+v%SheetCols*W+x];
                    grain=k*density/(kind==Clay?190:320);
                }
                int c=Mix(Peach,material,density);
                Dot(x,y,Tone(c,grain+N(5)-2));
            }
            if (kind==Track)
            {
                // Packed sand has a broken polished grain even where the
                // overhead trail has disappeared. Never pairs of claw marks.
                bool across=(mask&10)==10 || (mask&5)!=5;
                int x=2+N(8), y=3+N(16), n=3+N(4);
                if (across)
                {
                    Bar(x,y,n,0xd09065);
                    Bar(x+1,y+1,n-1,0xe7ac74);
                }
                else
                {
                    Box(x,y,1,n,0xd19166);
                    Box(x+1,y+1,1,n-2,0xe6a875);
                }
            }
            if (kind!=Gravel) return;
            int cx=3+N(9),cy=4+N(14);
            for (int n=0;n<3+N(4);n++)
            {
                int x=cx+N(8)-4,y=cy+N(7)-3;
                if (LooseBank(mask,x,y,v)<-1 || n>1 && v==2) continue;
                int w=1+N(3);
                Bar(x,y,w,0x94575b);
                Bar(x,y-1,w-1,0xd88c69);
                if (n==1 && v!=1) Dot(x,y-2,0xf3b47b);
            }
        }

        void WornStone(int mask,int v,bool court)
        {
            int chip=N(7);
            for (int y=0;y<H;y++)
            for (int x=0;x<W;x++)
            {
                int edge=CutBank(mask,x,y,v);
                int dust=(y/4+x/3+chip)%6;
                int c=0xb47d5d;
                if (court)
                {
                    // The surviving joints span the lot, never the grid.
                    // When undisclosed, coated or away from an old court the
                    // local slab still has its color, grain and eroded margin.
                    c=0xba8265;
                    if (dust==0 && x+y<9) c=Mix(c,Peach,16);
                }
                if (edge<4)
                {
                    int blend=Math.Clamp(60-edge*17+(dust-3)*12+N(9),0,100);
                    c=Mix(c,Peach,blend);
                    if (edge==1 && dust<=1 && v!=3) c=0x9d6454;
                }
                Dot(x,y,Tone(c,N(6)-3));
            }
            if (v!=0)
            {
                int x=2+N(9), y=2+N(18);
                Bar(x,y,3,0xa26d56);
                Bar(x+1,y-1,2,0xd69768);
            }
        }

        // True horizontal one-block edge. The darkest face, the rim and the
        // thin aprons keep their heights on short, long and internal runs.
        void Scarp(int mask,int v)
        {
            if ((mask&10)==0) { WindCut(mask,v);return; }
            for (int x=0;x<W;x++)
            {
                double a=(v*W+x)*Math.PI*2/(DuneSpan*W);
                int lift=Math.Clamp((int)(50+135*Math.Sin(2*a)+50*Math.Cos(3*a)),0,100);
                int lee=(int)(1.8*Math.Sin(a*3)+.7*Math.Cos(9*a));
                int side=Math.Min((mask&8)==0?x:32,(mask&2)==0?15-x:32);
                // A worn end exposes a small wedge of the substrate. Keep
                // joined lips level. An isolated stump still has a crown,
                // a cut face and a contact edge wide enough to read as solid.
                int taper=Math.Max(0,4-side);
                for (int y=0;y<H;y++)
                {
                    int up=(mask&4)!=0?32:12-y+taper/2;
                    int north=(mask&1)!=0?32:y;
                    const int rim=0xfddfa1, lip=0xfdce8d;
                    int c=0xf2b47b;
                    if (up<0)
                    {
                        c=Mix(0xc27158,0xa24f50,(-up-1)*10);
                        if (up==-6+lee && lee<1 && N(7)!=0) c=Mix(c,Loam,63);
                        if (up<=-9) c=Mix(c,Peach,27*(-up-8));
                    }
                    else if (up==0) c=Mix(rim,0xaf5f53,lift);
                    else if (up==1) c=rim;
                    else if (up==2) c=Mix(lip,rim,lift);
                    else if (up<=3) c=lip;
                    else if (up<=5) c=Mix(c,lip,40);
                    if (north<9) c=Mix(c,Peach,(9-north)*10);
                    if (side<5) c=Mix(c,x<6?0xd67f5b:0xaf5d54,(5-side)*12);
                    if (side<2) c=Mix(c,Peach,25);
                    if ((mask&4)==0)
                    {
                        int toe=21-y-taper/2;
                        if (toe==1 && lee>=0) c=0x954c49;
                        if (toe<=0) c=Mix(Loam,Peach,Math.Min(98,51-24*toe));
                        if (toe<=1 && v%5==2 && x>=8 && x<11) c=toe<0?0xdea071:0xc07857;
                    }
                    int corner=Math.Min(north,(mask&4)==0?24-y:32);
                    int alpha=Math.Clamp(255-52*Math.Max(0,2*taper-corner-side),0,255);
                    Dot(x,y,Tone(c,N(5)-2),alpha);
                }
            }
        }

        // A narrow remnant has lost its level top. Expose a windward
        // shoulder and a longer, broken slope on the lee. Keep its foot
        // on the same row as the rest of the bank.
        void WindCut(int mask,int v)
        {
            bool n=(mask&1)!=0,s=(mask&4)!=0;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int back=n ? 32 : y;
                int rise=back-(x<9 ? 11-x : x-7);
                int run=s ? 32 : 21-y;
                int cheek=Math.Min(x*2,15-x);
                int depth=Math.Min(cheek,Math.Min(rise,run));
                if(depth<0 || x+run<4 || run+2*(15-x)<5)continue;
                // The upper and lower halves of a column meet on the
                // same facet. A narrowing shoulder can lean into it.
                int seam=6+(v%3)+(n ? 0 : Math.Max(0,17-y)/4)-(s ? 0 : y/6);
                int face=x-seam;
                int edge=run-6+Math.Clamp((x-5)/3,-1,2);
                int color=face>0 ? 0xca7852 : 0xe7a463;
                if(face>0)color=Mix(0xca7852,0xad5750,Math.Min(82,face*12));
                if(face==0 || face==-1)color=0xf6be7c;
                if(face<=-3)color=Mix(color,Peach,32);
                if(edge<0)color=edge<=-4 ? 0xa45249:0xbc6850;
                if(edge==0 && face<2)color=0xf9cc85;
                if(edge==-2 && x>=5 && x<=11)color=0xb5554d;
                if(rise<=4)color=Mix(color,Peach,(5-rise)*14);
                if(cheek<=3)color=Mix(color,Peach,(4-cheek)*13);
                if(run<=1)color=Mix(color,Peach,run==0?61:25);
                Dot(x,y,Tone(color,N(5)-2),Math.Min(255,78+depth*91));
            }
            if(!s)
            {
                Bar(3,20,6,0xaa604b);Bar(6,21,7,0xb66d55,170);
                Bar(10,19,4,0xd59262);Bar(2,21,3,0xebac72);
            }
        }
    }
}
