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
            RayFilter = .78f;
            for (int y=0;y<Zone.Height;y++)
            for (int x=0;x<Zone.Width;x++)
            {
                double dx=x-38, dy=(y-11)*1.5;
                double rear=Clamp((-dy+.12*dx-2)*.19,0,1);
                double edge=Clamp((Sqrt(dx*dx+dy*dy)-11)*.061,0,1);
                double light=Clamp(1-Abs(dy-1)*.14,0,1)*Clamp((dx-15)*.08,0,1);
                double field=Clamp(p.Canopy(x,y)-.25,0,.6);
                double cover=Max(0,21+79*rear+edge*(27+71*field)-75*light);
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
                        Patch(u,v,r+4,r,0xc48450,wear+N(44));
                        if (N(4)!=0) Patch(u-1,v,r/2+5,r/2+2,0xd6936a,wear+N(48));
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
                Patch(u,v,w,h,0xa87350,127);
                Patch(u+1,v-3,w*4/5,h*3/5,0xc78956,166);
                Litter(u-11,v+5,7,0xb77e43);
            }
            Trail(10,155,(79,p.EastY),(78,13),(75,11),(66,11),(60,10),(56,10),
                (55,7),(50,6),(29,6),(21,7),(15,8),(13,12),(16,16),(22,19),(28,19));
            Trail(11,174,(p.SouthX,24),(38,23),(33,23),(32,21),(30,19),(29,16),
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

            // A few families of low paired leaves kept off the bare mat,
            // entrance centres and play area. This is pigment on the moss.
            foreach (var (x,y) in new[] {
                (11,8),(10,15),(19,7),(23,8),(26,4),(31,7),(42,5),(52,7),
                (56,5),(65,9),(69,9),(72,12),(61,14),(56,13),(54,16),
                (27,10),(22,14),(32,10),(32,14),(44,12),(49,13),(45,14),
                (35,17),(42,18),(25,20),(30,22),(40,22),(54,22),(57,21),
                (64,20),(5,17),(9,18),(13,20),(15,22),(4,6),(3,13),(72,19),
                (69,3),(12,2),(47,2),(6,21),(73,21),(77,8),(77,17),
                (25,5),(31,4),(39,5),(51,5),(54,6),(21,11),(24,15),(47,11),
                (11,14),(14,10),(46,17),(27,16),(41,15),(36,18),
                (8,12),(57,20),(51,22),(22,22),(17,18),(8,17),(5,20),(63,20)
            })
            {
                int u=x*W+6+N(6),v=y*H+11+N(10);
                Patch(u,v,16,9,Moss,132);
                for (int i=0;i<3;i++)
                {
                    int a=u+N(19)-9, b=v+N(9)-3;
                    Dash(a-4,b,10,0x373838,170);
                    for (int k=-1;k<=1;k++)
                    {
                        int end=a+k*(4+N(4)),top=b-4-N(7);
                        Line(a+k,b-1,end,top+1,0x333529,232);
                        Line(a+k,b-2,end,top,0x99ba51,245);
                        Dash(end-1,top,3,N(5)==1 ? 0xffaf55 : 0xc7dc62,249);
                        if(k<1)Dash(end-1,top-1,2,0xd8e654,247);
                    }
                }
            }
        }

        // The raised hands on either side of the opening are ambient tree
        // canopy, independent of visible actors and the state of the shelf.
        void FoldRoof()
        {
            Frond(36,0,281,184,-26,75,12,199);
            Frond(73,566,259,373,27,67,9,205);
            Frond(732,0,513,170,-30,67,13,188);
            Frond(853,582,698,411,32,68,13,199);
            Frond(1267,122,1009,155,-57,78,12,215);
            Frond(1256,599,1063,367,15,63,11,192);
            Sunbreak(589,269,62,6);
            Sunbreak(336,331,44,3);
            Sunbreak(998,278,58,5);
        }
    }
}
