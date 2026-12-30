using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // A few places where another piece of the wood shows through.
        // Keep traces against a shoulder, away from floors used for work.
        // The four entry groups use the same reach on either side of a seam.
        void TraceWood(GrovelandsCompositionPlan p)
        {
            uint previous = seed;
            seed ^= 0x85c921b3u;
            Shoulder(5,p.WestY,-1,0);
            Shoulder(Zone.Width-6,p.EastY,1,0);
            Shoulder(p.NorthX,3,0,-1);
            Shoulder(p.SouthX,Zone.Height-4,0,1);
            int groups=1+p.Emphasis;
            for (int i=0;i<groups;i++)
            {
                int x = 0,y = 0,score = int.MinValue;
                int target = 8+(2*i+1)*(Zone.Width-16)/(2*groups);
                for (int j=0;j<38;j++)
                {
                    int u=Clamp(target+N(19)-9,8,Zone.Width-9),v=4+N(Zone.Height-8);
                    if (p.IsApproach(u,v) || p.IsOpening(u,v)) continue;
                    double cover=p.Canopy(u,v);
                    int rank=N(9)-(int)(100*Abs(.58-cover));
                    if (rank<=score) continue;
                    score=rank; x=u; y=v;
                }
                if (score!=int.MinValue) Trace(p.Reach,x*W+N(W),y*H+N(H),p.Facing,1+p.Emphasis/2);
            }
            if (p.Elder is { } root)
            {
                // Root flare embedded in the old soil. Retains its print
                // after the player cuts the tree, like the other rootlets.
                int x=root.x*W+8,y=root.y*H+16;
                Patch(x,y,72,35,Mould,177);
                for (int n=-2;n<=2;n++)
                {
                    int u=x+42*n+N(18)-9,v=y+68-Abs(n)*24+N(14);
                    Rootlet(x+n*7,y-5,u,v,5-Abs(n));
                    Litter(u,v,6,Leaf);
                }
            }
            seed=previous;

            void Shoulder(int x,int y,int dx,int dy)
            {
                var reach=GroveSite.Reach(p.WorldX+Min(0,dx),p.WorldY+Min(0,dy));
                int side=p.Roll(dx>0 ? Zone.Width : 0,dy>0 ? Zone.Height : 0,415)<50 ? 1 : -1;
                if (dx!=0) y+=side*4; else x+=side*6;
                x=Clamp(x,3,Zone.Width-4);
                y=Clamp(y,2,Zone.Height-3);
                if (!p.IsApproach(x,y)) Trace(reach,x*W+8,y*H+12,side,1);
            }
        }

        void Trace(GroveReach reach,int x,int y,int side,int size)
        {
            int width=35+size*9;
            switch (reach)
            {
                case GroveReach.Seep:
                    // Thin strands of washed-up leaves at an older waterline.
                    Patch(x,y,width,23,Wet,151);
                    for (int j=0;j<3;j++)
                    {
                        int u=x+side*(j*23-24),v=y+j*9-8;
                        Arc(u,v,32+j*4,13,.42,2.7,0x88aa92,133);
                        Litter(u+side*21,v+9,4+j,Moss);
                    }
                    break;
                case GroveReach.Roots:
                    Patch(x,y,width,24,Mould,160);
                    Rootlet(x-side*width,y-12,x+side*width,y+18,4);
                    Rootlet(x-side*15,y-5,x+side*24,y-32,2);
                    Litter(x-side*19,y+11,9,Leaf);
                    break;
                case GroveReach.Choir:
                    // A pale buried braid, splayed at its worn end.
                    Patch(x,y,width,19,0x575e56,144);
                    for (int j=-1;j<=1;j++)
                    {
                        int u=x+side*(width-3*Abs(j)),v=y+j*25;
                        Rootlet(x-side*width,y+8*j,u,v,2,Silk);
                        Litter(u,v,4,Moss);
                    }
                    break;
                case GroveReach.Spores:
                    // Faint ochre gill impressions, already broken into leaf litter.
                    Patch(x,y,width,24,0x864c55,139);
                    for (int j=-3;j<=3;j++)
                        Rootlet(x+j*3,y+9,x+j*14,y-26+Abs(j)*7,1,0xd59467);
                    Arc(x,y+6,41,25,3.4,5.9,Root,145);
                    Litter(x-16*side,y+13,7,Leaf);
                    break;
                case GroveReach.Tilth:
                    // Two interrupted, dull furrows beneath the regrowth.
                    for (int j=0;j<2;j++)
                    {
                        int v=y+17*j;
                        Patch(x,v,width,8,Umber,103);
                        for (int u=x-width;u<x+width-10;u+=8+N(11))
                        {
                            int length=5+N(12),r=v+N(3);
                            Dash(u,r,length,Cut,150);
                            Dash(u,r+2,length-2,Root,125);
                        }
                        Litter(x+side*(23-41*j),v+5,7,Moss);
                    }
                    break;
            }
        }

        // Use the existing daylight and cloud response. The field is sampled
        // once per site, regardless of zoom, weather, visitors or visibility.
        // The inner openings follow the stand profile, not individual owners.
        void CanopyLight(GrovelandsCompositionPlan p)
        {
            Canopy = new byte[Zone.Width*Zone.Height];
            // Leaves break up a wide shaft before they block the slits
            // between branches. Keep the open water and elder gaps lighter.
            RayFilter=p.Character=="reclaiming thicket" ? 1f :
                p.Character=="mature sanctuary" ? .83f : .51f;
            if (p.Site.Layout==GroveLayout.Monument || p.Formation==Formation.TendrilFen) RayFilter*=.62f;
            for (int y=0;y<Zone.Height;y++)
            for (int x=0;x<Zone.Width;x++)
            {
                int i=(Zone.Height-y-1)*Zone.Width+x;
                double field=(p.Canopy(x,y)+p.Canopy(x+1,y)+p.Canopy(x,y+1)+p.Canopy(x+1,y+1))*.25;
                double weight=Clamp((field-.45)*1.9,0,1);
                double shade=(132+p.Emphasis*15)*weight*weight*(3-2*weight);
                double dx=x-p.FocalX,dy=(y-p.FocalY)*1.5;
                double distance=Sqrt(dx*dx+dy*dy);
                double core=Clamp((22-distance)/8,0,1);
                double side=dx*p.LongSide, depth=dy*p.Facing;
                double gap=p.Site.Layout switch
                {
                    GroveLayout.Cathedral => Abs(dy)-2,
                    GroveLayout.Corridor => Abs(dy-.12*dx)-1,
                    GroveLayout.Procession => depth+.14*side,
                    GroveLayout.Divide => Abs(dx-.35*depth)-2,
                    GroveLayout.Rupture => Abs(dx-1.4*depth)-2,
                    GroveLayout.Crescent => depth+.045*dx*dx-1,
                    GroveLayout.Monument or GroveLayout.Threshold => -side-2,
                    GroveLayout.Basin => distance-6,
                    _ => Abs(dy)+2*Sin(.41*dx)-2
                };
                double cover=Clamp(gap*.18,0,1);
                if (p.Formation==Formation.Grove)
                {
                    double age=p.Character=="young fringe" ? .6 : p.Character=="reclaiming thicket" ? 1 : .88;
                    shade+=core*(205*age*cover-shade);
                    double edge=Clamp((distance-2)*.4,0,1);
                    shade=shade*edge+48*(1-edge);
                }
                else shade=Max(shade,125*core*cover);
                Canopy[i]=(byte)shade;
            }
        }
    }
}
