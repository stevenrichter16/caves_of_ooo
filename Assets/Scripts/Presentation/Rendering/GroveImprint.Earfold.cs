using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // The wear is in the moss. No people, vessels, liquid, shadows or
        // sections of the living wall are baked into the floor. The four
        // mouths follow the forest's existing shared edge rule.
        void DrawEarfold(GrovelandsCompositionPlan p)
        {
            GreatFan = default;
            if (shelves != null) System.Array.Clear(shelves,0,shelves.Length);
            // The light over the stage comes through a gap in the same
            // pleated canopy as the other fruiting walls. Leave the east
            // threshold open, the back of the house in shade.
            // The third shelf layout is the occupied spiral. Its lights
            // use the column mask, with warm roots and cool stage buds.
            Clearing = new Vector4(610,273,3,3);
            Canopy = new byte[Zone.Width*Zone.Height];
            RayFilter = .49f;
            for (int y=0;y<Zone.Height;y++)
            for (int x=0;x<Zone.Width;x++)
            {
                double dx=x-38, dy=(y-11)*1.5;
                double rear=Clamp((-dy+.12*dx-2)*.19,0,1);
                double edge=Clamp((Sqrt(dx*dx+dy*dy)-11)*.061,0,1);
                double light=Clamp(1-Abs(dy-1)*.14,0,1)*Clamp((dx-15)*.08,0,1);
                double field=Clamp(p.Canopy(x,y)-.25,0,.6);
                double spring=Clamp(1-Abs(x-8.5-.67*(y-19))*.22,0,1)*Clamp(1-Abs(y-19)*.21,0,1);
                double cover=Max(0,21+79*rear+edge*(27+71*field)-75*light-63*spring);
                Canopy[(Zone.Height-y-1)*Zone.Width+x]=(byte)Min(199,cover);
            }
            DrawRoof(p, fold:true);

            void Trail(int radius, int wear, params (int x,int y)[] line)
            {
                var last=line[0];
                for (int j=1;j<line.Length;j++)
                {
                    var at=line[j];
                    int x=W*last.x+8, y=H*last.y+14;
                    int dx=W*(at.x-last.x), dy=H*(at.y-last.y);
                    int n=Max(1, Max(Abs(dx),Abs(dy))/6);
                    for (int i=0;i<=n;i++)
                    {
                        int u=x+dx*i/n+N(7)-3, v=y+dy*i/n+N(5)-2;
                        int r=radius+N(4);
                        Patch(u,v,r+4,r,0xd69864,wear+N(44));
                        if (N(4)!=0) Patch(u-1,v,r/2+5,r/2+2,0xecaf74,wear+N(48));
                        if (N(4)==0) continue;
                        int k=u+N(r)-r/2, h=v+N(r)-r/2;
                        Dash(k,h+1,3+N(6),0x624539,125);
                        Dash(k-2,h,3+N(6),0xdfad76,wear+27);
                        if (N(6)==0) Litter(k,h,3,Leaf);
                    }
                    last=at;
                }
            }

            // Shallow ruts and scuffing accumulate near the work sites.
            // Do not draw a straight shortcut through the living wall.
            foreach (var (x,y,w,h) in new[] {
                (22,5,61,19), (37,11,76,28), (10,12,31,48), (46,5,47,20),
                (61,8,42,19), (60,20,57,30), (11,21,41,19), (26,15,28,42),
                (44,4,38,13), (63,7,33,11), (38,14,51,15), (57,6,29,12),
                (20,13,21,15), (26,13,22,13), (27,17,24,14), (48,14,21,11)
            })
            {
                int u=x*W+8,v=y*H+19;
                Patch(u,v,w,h,0xc18861,166);
                Patch(u+1,v-3,w*4/5,h*3/5,0xecab68,204);
                Litter(u-11,v+5,7,0xb77e43);
            }
            Trail(10,175,(79,p.EastY),(78,13),(75,11),(66,11),(60,10),(56,10),
                (55,7),(50,6),(29,6),(21,7),(15,8),(13,12),(16,16),(22,19),(28,19));
            Trail(11,193,(p.SouthX,24),(38,23),(33,23),(32,21),(30,19),(29,16),
                (30,14),(34,12),(40,12));
            Trail(6,87,(31,13),(24,12),(22,12));
            Trail(7,128,(35,12),(38,13),(41,13),(46,14));
            Trail(6,119,(25,19),(26,18),(29,18));
            Trail(7,132,(13,12),(10,12),(10,11));
            Trail(6,85,(61,9),(59,7),(58,7));
            Trail(5,69,(20,7),(22,6),(26,5),(28,5));
            Trail(6,72,(0,p.WestY),(1,12),(2,18),(8,20),(9,22),(14,22),(25,23),(32,22));
            Trail(6,92,(34,23),(47,23),(56,22),(61,21),(69,18),(72,17),(77,13));
            Trail(5,69,(p.NorthX,0),(p.NorthX,1),(59,1),(50,1),(36,1));
            Trail(4,53,(20,2),(13,3),(9,4),(2,8));
            // Worn stops in front of the fittings are broader than the
            // long walk. Keep true openings free of marks running across.
            Trail(7,167,(6,20),(9,20),(9,21),(11,22),(13,22));
            Trail(8,159,(45,5),(49,5),(53,6),(55,6));
            Trail(8,148,(18,6),(22,6),(28,5));
            Trail(8,184,(57,21),(60,21),(62,21),(65,20));
            Trail(6,122,(57,8),(59,9),(62,9));
            Trail(7,179,(35,12),(38,12),(42,12));
            // Short broken scuffs left by turning around furniture. Draw
            // them after the broad paths so the last coat cannot erase them.
            foreach (var (x,y,w) in new[] {
                (10,11,32),(22,6,51),(28,5,31),(45,5,37),(58,7,19),(62,9,46),
                (60,21,41),(11,22,22),(20,13,17),(29,17,15),(37,12,62),
                (37,14,47),(37,22,23),(13,18,24),(66,11,30)
            })
            {
                int u=x*W+7,v=y*H+8;
                for(int i=0; i<13; i++)
                {
                    int a=u+N(w*2)-w,b=v+N(18)-9;
                    int length=3+N(6);
                    Dash(a-1,b+1,length,0x694036,151);
                    Dash(a,b,length,0xd4a664,106+N(102));
                    if(N(3)==0) Dash(a-3,b-3,4,0x795836,109);
                }
            }
            // The bank of the seep is fixed. Only the live GroveSeep draws
            // water, so taking the last dram can never leave a painted pool.
            int bank=8*W+8, lip=19*H+14;
            Patch(bank,lip,29,19,Wet,157);
            Rootlet(bank+22,lip-39,bank+11,lip+17,4);
            Rootlet(bank+30,lip-23,bank-25,lip-9,3);
            Rootlet(bank-29,lip-18,bank-9,lip+10,3);

            // Short buttresses pressed into the ground, worn away at the
            // two mouths. These are pigment, never pieces of a standing wall.
            foreach (var (x,y,side) in new[] {
                (16,7,-1),(31,4,1),(40,4,-1),(50,4,1),(66,7,-1),
                (11,16,1),(11,9,-1),(17,14,-1),(21,11,1),(30,9,1),
                (47,10,-1),(51,12,-1),(54,14,1),(45,17,1),(33,16,-1),
                (23,18,-1),(21,22,-1),(44,22,1),(57,20,-1),(70,16,1)
            })
            {
                int u=x*W+7,v=y*H;
                Patch(u,v,21,11,0x555848,129);
                Rootlet(u-3,v-5,u+side*(15+N(24)),v+9+N(9),2+N(2),0xca9852);
                Rootlet(u,v-3,u-side*(9+N(20)),v+4+N(6),2);
            }

            // Keep clusters low and irregular. Pairs of broad round
            // leaflets in the damp shade, yellow tips at the warm edges.
            foreach (var (x,y) in new[] {
                (11,8),(10,15),(19,7),(26,4),(31,7),(42,5),(52,7),
                (56,5),(66,9),(69,9),(72,12),(61,14),(56,13),(54,16),
                (27,10),(22,14),(33,10),(44,12),(49,13),
                (35,17),(42,18),(25,20),(28,22),(40,22),(54,22),
                (64,20),(5,17),(9,19),(13,20),(15,22),(4,6),(3,13),(72,19),
                (69,3),(12,2),(47,2),(6,21),(73,21),(77,8),(77,17),
                (25,5),(31,4),(39,5),(51,5),(54,6),(21,11),(24,15),(47,11),
                (11,14),(14,10),(46,17),(41,15),(36,18),
                (8,12),(57,20),(51,22),(22,22),(17,18),(7,17),(5,20)
            })
            {
                int u=x*W+6+N(6),v=y*H+11+N(10);
                int height=5+N(8), count=2+N(4);
                bool tips=N(3)==0;
                bool damp=x<15 && y>=9;
                Patch(u,v,19,11,damp ? 0x558e7a : 0x82a357,173);
                for (int i=0;i<count;i++)
                {
                    int a=u+N(27)-13,b=v+N(11)-4, side=N(2)==0 ? -1:1;
                    int h=(i==0 ? height+1 : 4+N(height));
                    int reach=3+N(6);
                    if (tips && i>0) h=3+i;
                    Dash(a-4,b+1,11,0x333037,180);
                    Dash(a-2,b,7,0x3c4033,232);
                    // Drooping tips, low paired blades and one unfurling
                    // stem. The brightest edge faces the opening overhead.
                    for (int j=-1; j<=1; j++)
                    {
                        int scale=j==0 ? h : j==side ? h*3/4 : h/2;
                        int lean=j==0 ? side*(reach/2) : j*reach;
                        for (int t=0; t<=8; t++)
                        {
                            int r=a+lean*t/8, s=b-scale*t*(13-t)/42;
                            int k=t is 0 or 8 ? 1 : damp ? 4 : t<3 || t>6 || tips ? 2 : 3;
                            Dash(r-k/2,s+1,k+1,0x222336,253);
                            Dash(r-k/2,s,k,damp ? 0x509b81 : 0x729338,249);
                            if (t>1) Dash(r-k/2,s-1,k,t<4 ? 0x8eb842 : damp ? 0xacf0ac : 0xdcf757,249);
                        }
                        if (j==0 && i<2 && tips)
                        {
                            int k=a+lean, c=b-h-5+i;
                            Line(a,b-2,k,c,0xc4d859,245);
                            Dash(k-1,c-1,2,0xffdd84,255);
                            Dash(k,c-2,2,0xfffbac,255);
                        }
                    }
                    if (i==0) Litter(a+6,b,4,Leaf);
                }
            }
            // Keep the soil and foliage draws stable when changing
            // the finishing marks at the foot of a different fitting.
            WorkWear();
        }

        void WorkWear()
        {
            // A shallow ellipse laid north down. Break its ends into
            // loose peat. Leave the empty mat in clean moss.
            foreach (var (x,y,w,h) in new[] {
                (316,153,14,5),(335,150,9,3),(369,159,7,3),
                (608,299,33,7),(473,400,17,6),(983,530,14,4),(157,269,13,5)
            })
            {
                for (int i=-w;i<=w;i++)
                {
                    int a=(int)Round(h*Sqrt(1-(double)(i*i)/(w*w)));
                    int t=x+i, b=y+a;
                    if (i>w*2/3 || i<-w/2 && N(3)>0) continue;
                    Dash(t,b+1,2,0x4f3f46,157);
                    Mark(t,b,0xffc785,156+N(60));
                    if (N(5)==0) Dash(t+1,b+3+N(4),N(3)+2,0xe99d62,138);
                }
            }
            // Dragging a stool against the pile, a pole put down by
            // the porter, feet beside the dry shaded beds.
            foreach (var (x,y,w) in new[] {
                (421,341,13),(719,369,18),(736,140,28),(938,194,24),
                (980,228,39),(1022,223,21),(181,535,15),(958,526,21)
            })
            {
                for (int i=0;i<w;i++)
                {
                    int v=y+i/6;
                    if (N(5)==0) continue;
                    Mark(x+i,v,0x4c4440,174);
                    Mark(x+i,v-1,0xffc16c,193);
                    Mark(x+i,v+4,0xb58575,127);
                }
            }
        }

        // The raised hands on either side of the opening are ambient tree
        // canopy, independent of visible actors and the state of the shelf.
        void FoldRoof()
        {
            Frond(36,0,305,221,-34,99,12,224);
            Frond(33,548,286,352,-16,83,11,207);
            Frond(722,0,494,192,-38,94,13,202);
            Frond(853,612,672,382,26,86,13,202);
            Frond(1267,122,996,137,-57,101,12,226);
            Frond(1256,599,1033,345,15,89,11,203);
            Frond(68,600,83,475,-6,41,8,183);
            Frond(817,-11,833,173,-21,62,8,198);
            Frond(1190,610,1260,354,-22,70,9,216);
            Sunbreak(589,269,62,6);
            Sunbreak(336,331,44,3);
            Sunbreak(998,278,58,5);
        }
    }
}
