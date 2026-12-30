using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int Peach=0xd69368, Loam=0xbc7058;

        // The joining segment is common to a whole run of 24 cells. Keep
        // untouched areas between little fans of grit in the lee of a ripple.
        void SlipSand(int k)
        {
            const double tau=2*Math.PI;
            for (int y=0;y<H;y++)
            for (int x=0;x<W;x++)
            {
                int u=k%Run*W+x,v=k/Run*H+y;
                double a=u*tau/(Run*W), b=(v+u*(3d*H/(W*Run)))*tau/(Rows*H);
                double sweep=3*b-a+.46*Math.Sin(3*a+b);
                double fold=Math.Cos(sweep)+.54*Math.Cos(2*sweep+a);
                int q=(int)Math.Round(2.1*fold)+N(3)-1;
                Dot(x,y,Tone(Peach,q));
            }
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
                    int row=y/12, joint=(x+row*8)%16;
                    c=row==v?0xc28a67:0xbe8567;
                    if (y%12==0 || joint==0) c=0x996054;
                    else if (y%12==1 || joint==1) c=0xd59c76;
                    if (joint>=12 && y%12<3 && v==1) c=0xb4785e;
                    if (dust==0 && x+y<9) c=Mix(c,Peach,33);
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
            for (int x=0;x<W;x++)
            {
                double a=(v*W+x)*Math.PI*2/(DuneSpan*W);
                int lift=Math.Clamp((int)(50+135*Math.Sin(2*a)+50*Math.Cos(3*a)),0,100);
                int lee=(int)(1.8*Math.Sin(a*3)+.7*Math.Cos(9*a));
                int rake=(int)(4*Math.Sin(a)+2*Math.Sin(3*a));
                int side=Math.Min((mask&8)==0?x:32,(mask&2)==0?15-x:32);
                for (int y=0;y<H;y++)
                {
                    int up=(mask&4)!=0?32:12-y;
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
                    else
                    {
                        int grain=(y+rake+24)%24;
                        if (grain==5 && lee<0 && N(4)>0) c=0xf9c584;
                        if (grain==4 && lee<0) c=0xe8a772;
                        if (grain==13 && rake>1 && N(4)>0) c=0xfdc98c;
                        if (up<=5) c=Mix(c,lip,40);
                    }
                    if (north<9) c=Mix(c,Peach,(9-north)*10);
                    if (side<5) c=Mix(c,x<6?0xd67f5b:0xaf5d54,(5-side)*13);
                    if (side<2) c=Mix(c,Peach,30);
                    Dot(x,y,Tone(c,N(5)-2));
                }
            }
        }
    }
}
