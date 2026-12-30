using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Soot=0x33212f, Rope=0x864643, Hide=0xb96a44, Tallow=0xe7a15b,
            Flax=0xffdb8e, Prune=0x272044, Navy=0x353060, Blue=0x464788, Iris=0x6766a4,
            Stitch=0xa194bd, Patch=0x36638a, Return=0x22203b;

        void Tie(int x,int y)
        {
            Rect(x-2,y-1,5,4,Soot);
            Row(x-1,y,3,Flax); Row(x-1,y+1,3,Tallow);
            P(x+2,y-1,Rope); P(x-2,y+1,Hide);
        }

        // Crooked poles, a doubled guy line and a tie four pixels down from
        // the wooden button. The actual tie never moves between frames.
        void Peg(int x,int y,int h,int toe)
        {
            int d=Math.Sign(toe-x);
            Line(x,y+4,toe,h-1,Soot);
            Line(x+d,y+4,toe+d,h-1,Rope);
            Line(x+d,y+4,x+2*d,y+10,Tallow);
            Rect(toe-1,h-3,3,5,Soot);
            Row(toe-1,h-2,3,Flax);
            Row(toe,h-1,1,Hide);
            Rect(x-1,y,3,h-y+1,Soot);
            Rect(x,y+1,1,h-y-1,Hide);
            Rect(x,y+3,1,10,Flax);
            Rect(x,y+14,1,10,Tallow);
            Row(x-2,y+1,5,Soot);
            Row(x-1,y+1,3,Flax);
            P(x+1,y+2,Rope);
            P(x+d,h-6,Tallow);
            Row(x-2,h+1,5,0x775058);
            Row(x-1,h,3,Soot);
            Row(x-1,h-4,3,Tallow);
            Tie(x,y+5);
        }

        // 48x72 across nine upper cells, north down. Portraits, the player
        // and equipment keep their own layer. The dyed hem sits well above
        // the ground contact. The loose corner can pull away from the tie.
        internal void Indigo(int damage,int tip=0,int belly=0)
        {
            Clear();
            Peg(7,12,51,1);
            Peg(37,7,48,45);
            for (int x=8;x<37;x++)
            {
                double f=(x-8)/28.0, load=4*f*(1-f);
                // A broken selvage changes the silhouette at the exposed
                // side of the hood. Keep the stitched crown under tension.
                int sag=(int)Math.Round(load*damage*1.6);
                int y=18+sag+(int)Math.Round(load*(4+belly*.45)-f*5);
                int end=29+sag+(int)Math.Round(load*(6+belly)-f*6);
                int straight=end;
                if (damage>0 && x>=10 && x<=18)
                {
                    int torn=x<=13 ? (x-10)*3 : 9-(x-13)*2;
                    end-=Math.Max(0,torn+damage-1);
                }
                if (damage==2)
                {
                    if (x>=24 && x<=31)
                        end=y+Math.Max(1,Math.Abs(x-28)*3);
                    if (x>=16 && x<=19) end-=x-15;
                    if (x==33 || x==34) end-=4;
                }
                for (int j=y;j<=end;j++)
                {
                    int v=j-y;
                    int h=straight-j;
                    int c=h switch
                    {
                        0 => Return, 1 => Prune, 2 => (x%4==0?Tallow:Navy), 3 => Iris, _ => Blue
                    };
                    if (h>3)
                    {
                        // Three long diagonal folds carry material to the
                        // far knot. Keep the ridge pale, the belly indigo.
                        int fold=x+v*2-h/3;
                        if (fold<20 || fold>=39 && x>20) c=Navy;
                        if (fold==22 || fold==23 || fold==35 && v<5) c=Iris;
                        if (v<2 || x<10 || x>34) c=Prune;
                        if (v==1 && x>10) c=Iris;
                        if (x==17+v/4) c=Navy;
                        if (x==18+v/4 && v%3==2) c=Stitch;
                        if (x>=26 && x<=32 && v>=3 && v<=8)
                        {
                            c=Patch;
                            if (v==8 || x==26) c=Navy;
                            if (v==3 && x%2==0 || x==32 && v%2==0) c=Stitch;
                        }
                        if (v==5 && (x==11 || x==12)) c=Stitch;
                    }
                    if (j==end && end<straight) c=Return;
                    if (j==end-1 && end<straight && x%3!=0) c=Stitch;
                    if (damage>1 && (x==27 || x==28) && v>0) c=0;
                    P(x,j,c);
                }
                if (x==9 || x==13 || x==32 || x==22 && damage==0)
                {
                    int d=2+(x%4);
                    Line(x,end+1,x+(x<14?0:1),end+d,Prune);
                    P(x+(x<14?0:1),end+d,Tallow);
                }
            }
            // The fray is cut away before the support is lost.
            if (damage<2)
            {
                int y=14-tip;
                Plane(Prune,38,12,42,y,46,y-1,44,y+2,47,y+3,42,y+6,38,19);
                Line(39,13,43,y+2,Blue);
                Line(39,14,44,y+2,Iris);
                Line(39,17,44,y+4,Navy);
                Line(42,y+5,46,y+4,Blue);
                if (damage==0) P(47,y+4,Iris);
                else { Row(44,y+3,4,0); P(44,y+1,Tallow); }
            }
            if (damage>0)
            {
                // Two unequal strips pull free of the torn panel. Keep the
                // remaining guy lines and the wooden button unmistakable.
                int pull=belly>0 ? 1 : 0;
                Line(10,29,9+pull,39,Prune);
                Line(11,29,10+pull,37,Blue);
                P(9+pull,40,Flax);
                Line(16,29,14+pull,35,Navy);
                P(14+pull,36,Stitch);
            }
            if (damage>1)
            {
                Line(23,27,25,37,Prune);
                P(25,38,Flax);
                Line(31,24,29,30,Blue);
                Line(38,13,42,22,Navy);
                P(42,23,Tallow);
            }
            Tie(7,17); Tie(37,12);
        }
    }
}
