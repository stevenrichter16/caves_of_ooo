using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // The old soil outlasts its occupants. This first layer takes its
        // contours from the planting plan, independent of what still lives
        // here and what the visitor has seen. Worn paths weather it away.
        void Subsoil(GrovelandsCompositionPlan p)
        {
            uint previous=seed;
            seed^=0xb46d823du;
            switch (p.Formation)
            {
                case Formation.CompostingField: Plough(p); break;
                case Formation.FruitingWall: SporeFall(p); break;
                case Formation.Grove: OldRoots(p); break;
                case Formation.TendrilFen: HighWater(p); break;
            }
            seed=previous;
        }

        void Plough(GrovelandsCompositionPlan p)
        {
            // Follow each unbroken course from heel to head, including
            // the short abandoned ones across the clearing. Sow appends in
            // planting order and splits the course around a real passage.
            var rows=p.Field.Rows;
            for (int i=0;i<rows.Count;i++)
            {
                var first=rows[i];
                while (i+1<rows.Count && rows[i+1].y==first.y && rows[i+1].x==rows[i].x+1) i++;
                int left=first.x*W,right=(rows[i].x+1)*W,y=first.y*H+17;
                int stage=p.GetBed(0).Contains(first.x,first.y) ? 0 :
                    p.GetBed(1).Contains(first.x,first.y) ? 1 : 2;
                int earth=stage==0 ? 0xbd8155 : stage==1 ? 0xa26056 : 0x6b554d;
                int crest=stage==0 ? 0xdd9f60 : stage==1 ? 0xbf8361 : 0x88874c;
                int width=(right-left)/2,mid=left+width;
                // Strokes follow the surviving course. Keep ploughed soil
                // off a path that cut the original plot in two.
                for(int j=-2;j<=2;j++)
                {
                    int drift=N(9)-4;
                    int edge=width+10+N(7)-Abs(j)*5;
                    for(int x=mid+drift-edge;x<mid+drift+edge;)
                    {
                        int span=Min(26+N(33),mid+drift+edge-x);
                        Patch(x+span/2,y-3+j*11+N(5),span/2+5,13+N(3),earth,
                            157-Abs(j)*31+N(18));
                        x+=span;
                    }
                }
                Patch(mid,y+2,width+7,16+N(5),0x5b4239,193);
                for (int side=-1;side<=1;side+=2)
                {
                    int at=y+(side<0 ? -17 : 11);
                    for (int x=left-7;x<right;x+=8+N(9))
                    {
                        if (N(6)<stage) continue;
                        int v=at+N(6)-3, span=10+N(13);
                        Patch(x+span/2,v,span,6+N(4),earth,166);
                        Dash(x,v+3,span,Cut,158);
                        Dash(x+2,v,span-4,crest,158);
                        Dash(x+N(5),v-1,3+N(6),crest,183);
                        if (N(7)==0) Litter(x,v,3,stage==0 ? Leaf : Moss);
                    }
                }
                int head=stage==0 ? right : left;
                Patch(head,y,24,22,earth,142);
                Litter(head,y+12,8,stage==2 ? Moss : Root);
            }
        }

        void SporeFall(GrovelandsCompositionPlan p)
        {
            var shelves=p.Wall.Shelves;
            if (shelves.Count==0) return;
            var seat=p.Wall.LeadingFan();
            int side=seat.y<p.FocalY ? 1 : -1;
            for (int i=0;i<shelves.Count;i++)
            {
                var a=shelves[i];
                int x=a.x*W+8,y=a.y*H+18;
                // Wind-blown spores collect on the lee side of a return.
                int down=a.y<p.FocalY ? 1 : -1;
                Patch(x+p.Facing*11,y+down*14,31+N(17),22+N(16),0x984d5a,148);
                Patch(x,y,20,14,0x5d384b,160);
            }
            int u=seat.x*W+8,v=seat.y*H+18;
            for (int j=-5;j<=5;j++)
            {
                if (N(8)==0) continue;
                int x=u+j*19+N(8)+p.Facing*15,y=v+side*(73+N(13)-j*j*2);
                Patch(x,y,19,11,0xb07155,117);
                Rootlet(u+j*4,v,x,y,j%3==0 ? 2 : 1,0xe9a461);
                if (j%2==0) Litter(x,y,5,0xe59768);
            }
        }

        void OldRoots(GrovelandsCompositionPlan p)
        {
            int x=p.FocalX*W+8,y=p.FocalY*H+15;
            Patch(x,y,116,69,0x549483,149);
            for (int i=0;i<7;i++)
            {
                double t=i*.9;
                int u=x+(int)(Cos(t)*76),v=y+(int)(Sin(t)*46);
                Patch(u,v,36+N(20),19+N(15),0x73a764,122);
                Arc(x,y,77+N(17),43+N(9),t,t+.16+N(5)*.09,0xacce97,145);
            }
            foreach (var post in p.Spring.Columns)
            {
                int u=post.x*W+8,v=post.y*H+19;
                Patch(u,v,30+N(14),19+N(6),0x426060,174);
                if (N(4)==0) continue;
                int a=u+(x-u)/4+N(28)-14,b=v+(y-v)/4+N(18)-9;
                Rootlet(u,v,a,b,2,Silk);
                Litter(a,b,4,0xacb37a);
            }
        }

        void HighWater(GrovelandsCompositionPlan p)
        {
            for (int y=2;y<Zone.Height-2;y++)
            for (int x=2;x<Zone.Width-2;x++)
            {
                if (p.Fen.Distance(x,y)!=2 || p.IsApproach(x,y)) continue;
                int u=x*W+N(W),v=y*H+N(H);
                Patch(u,v,30+N(15),19+N(12),0x536451,148);
                if (N(3)!=0) continue;
                bool along=p.Fen.Distance(x+1,y)==2;
                for (int j=0;j<6;j++)
                {
                    int a=u+N(11), b=v+N(10);
                    Line(a,b,a+(along ? 10 : 3),b+(along ? 1 : 8),0xc7af61,160);
                }
                Litter(u,v+6,5,Moss);
            }
        }
    }
}
