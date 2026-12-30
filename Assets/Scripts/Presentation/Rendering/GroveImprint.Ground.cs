using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        void WeatheredGround(GrovelandsCompositionPlan p)
        {
            bool old=p.Character=="reclaiming thicket";
            // Preserve old saves' broad scuffs. In the new wood the grass
            // grows over unused approaches just as it does elsewhere.
            for(int row=1;row<Zone.Height-1;row++)
            for(int col=1;col<Zone.Width-1;col++)
            {
                int x=col*W+N(W), y=row*H+N(H);
                if(!p.Site.Current && p.IsApproach(col,row))
                {
                    if(N(6)!=0) continue;
                    bool across=p.IsApproach(col+1,row) && p.IsApproach(col-1,row);
                    Patch(x,y,across?18:9,across?7:16,0xad996d,86);
                    for(int step=0;step<4;step++)
                    {
                        int a=x+(across?step*7:step%2*6), b=y+(across?step%2*4:step*7);
                        Dash(a,b,5,0x624f48,109); Dash(a+1,b+1,3,Root,92);
                    }
                }
                else if((p.IsOpening(col,row) && N(15)==0) || N(44)==0)
                {
                    bool wet=p.Moisture(col,row)>.56;
                    Patch(x,y,25+N(28),12+N(15),wet ? Wet : Mould,101);
                    if (N(3)!=0) Litter(x,y,3+N(5),wet ? Moss : Leaf);
                }
            }

            // Exposed roots advance from the forest side. The gaps in this
            // belt correspond to the mouths of the paths, not the trees that
            // happen to be present on this visit.
            for(int k=0;k<(old?23:12);k++)
            {
                double angle=(k+N(8)/8.0)*2.4;
                double dx=Cos(angle)*p.RadiusX, dy=Sin(angle)*p.RadiusY;
                int col=p.FocalX+(int)Round(dx*1.14), row=p.FocalY+(int)Round(dy*1.27);
                if(p.IsApproach(col,row) || row<1 || row>=Zone.Height-1) continue;
                int x=col*W+N(W), y=row*H+N(H);
                Patch(x,y,28+N(23),18+N(17),Mould,138);
                if(old || k%2==0)
                    Rootlet(x,y,x-(int)(dx*(old?6:4)),y-(int)(dy*9),old?4:2);
                Litter(x+N(20),y+8,5+N(5),Leaf);
            }
        }

        // Broken concentric lines, flattened vertically by the perspective.
        void Arc(int x,int y,int rx,int ry,double start,double end,int color,int opacity)
        {
            int phase=N(20);
            for(double t=start;t<end;t+=.75/Max(rx,ry))
            {
                double ripple=1+.045*Sin(t*6+phase)+.021*Sin(t*15+phase);
                int px=x+(int)(rx*ripple*Cos(t)),py=y+(int)(ry*ripple*Sin(t));
                Mark(px,py+1,Mould,opacity/2);
                if(N(8)>0) Mark(px,py,color,opacity);
            }
        }

        void DrawSpring(GrovelandsCompositionPlan p)
        {
            int x=p.FocalX*W+8,y=p.FocalY*H+15;
            Patch(x-7,y+5,57,30,Wet,149);
            Patch(x,y,31,20,0x375d72,196);
            Arc(x,y,26,15,.4,3.9,0x9ecdc7,182);
            Arc(x,y,33,19,3.5,6.8,0x83c4c2,150);
            Arc(x,y,51,31,1.6,3.4,Moss,156);
            bool young=p.Character=="young fringe";
            bool old=p.Character=="reclaiming thicket";
            for(int i=0;i<(young?5:9);i++)
            {
                double angle=(i+.13*N(6))*(young?1.26:.7);
                int dx=(int)(Cos(angle)*p.RadiusX*W), dy=(int)(Sin(angle)*p.RadiusY*H);
                int a=x+dx,b=y+dy;
                if(p.IsApproach(a/W,b/H)) continue;
                Patch(a,b,32,16,old ? Wet : Moss,135);
                Rootlet(a,b,a-dx/3,b-dy/3,old ? 3 : 1,Silk);
                if(i%3!=0) Arc(x,y,p.RadiusX*W-14,p.RadiusY*H-4,angle-.22,angle+.20,Silk,125);
            }
            // The broad eastern entrance is scuffed by the readers of the sign.
            int gate=x+(p.RadiusX+2)*W;
            Patch(gate,y,41,21,0x9e8161,126);
            Litter(gate+9,y-14,8,Leaf);
            Litter(gate-18,y+19,4,Moss);
        }

        void DrawFen(GrovelandsCompositionPlan p)
        {
            for(int row=1;row<Zone.Height-1;row++)
            for(int col=1;col<Zone.Width-1;col++)
            {
                if(p.WaterDistance(col,row)!=1.5) continue;
                int x=col*W+8,y=row*H+12;
                int dx=p.WaterDistance(col+1,row)==0 ? 1 : p.WaterDistance(col-1,row)==0 ? -1:0;
                int dy=p.WaterDistance(col,row+1)==0 ? 1 : p.WaterDistance(col,row-1)==0 ? -1:0;
                x+=dx*6; y+=dy*10;
                Patch(x,y,23+N(12),16+N(8),0x375c69,161);
                if(dx*dy!=0 || N(6)==0)
                {
                    // Keep the wet edge dull, with only a few broken points
                    // of reflected sky at the inside of a bend.
                    for(int j=0;j<5;j++)
                        Dash(x-6+N(10),y-3+N(7),2+N(5),0x92c5ba,145);
                    Litter(x-dx*10,y-dy*11,4,Moss);
                }
            }
        }

        void DrawWall(GrovelandsCompositionPlan p)
        {
            // A buried fan breaks the open ground opposite the standing
            // fruit. Only the impressions of the gills survive in the duff.
            int sideOfPath=p.Roll(0,0,152)<50 ? 1 : -1;
            int cx=(p.FocalX+sideOfPath*6)*W, cy=p.FocalY*H+12;
            double lean=(p.WorldX+p.WorldY)%2==0 ? -1.4 : 1.6;
            Patch(cx,cy,67,40,0x70464e,98);
            for(int j=0;j<15;j++)
            {
                double angle=lean-1.22+j*.174;
                int u=(int)(Cos(angle)*(53+N(11))), v=(int)(Sin(angle)*(38+N(7)));
                if(j==3 || j==10) continue;
                Rootlet(cx+u,cy+v,cx+u/4+N(9),cy+v/4+N(7),1,j%4==0 ? Silk : Root);
                if(j%3==0) Litter(cx+u,cy+v,4,0xcd835a);
            }
            Arc(cx,cy,71,48,lean-1.34,lean-.58,Root,162);
            Arc(cx,cy,69,50,lean-.4,lean+1.2,Root,159);
            Arc(cx,cy,74,52,lean+.2,lean+1.13,Silk,121);

            // Old bloom scars sometimes remain after a wall has broken.
            // Use the same broad run as the formation. A mark is never a
            // silhouette or an intact strand between two real owners.
            foreach(var spot in p.Wall.Shelves)
            {
                if(N(3)==0) continue;
                int x=spot.x*W+7,y=spot.y*H+20;
                Patch(x,y,19+N(15),10+N(9),0x7f454d,136);
                if(N(3)!=0) continue;
                int side=N(2)==0?1:-1;
                Litter(x+side*10,y+4,6,0xc88165);
                Arc(x,y,16+N(9),10,side==1?-.2:1.8,side==1?1.5:3.6,Root,158);
                Rootlet(x,y,x+side*(15+N(17)),y+13+N(15),1,Silk);
            }
        }

        void DrawField(GrovelandsCompositionPlan p)
        {
            // Two interrupted wheel ruts along the aisle. Leave gaps in
            // the track and avoid any straight, full-length painted borders.
            int track=p.FocalX*W+8;
            for(int dy=-143;dy<140;dy++)
            {
                int v=p.FocalY*H+12+dy;
                int u=(int)(track+12*Sin(dy*.016+p.WorldX)+4*Sin(dy*.048));
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int edge=u+sign*(19+(int)(1.3*Cos(dy*.068)));
                    if(PeatWorksRelief.Pattern(edge/8,v/13)<8 || N(13)==0) continue;
                    Dash(edge-3,v,6,0xaa9061,106);
                    Dash(edge,v,2+N(2),0x4f3931,121);
                    if(N(3)==0) Mark(edge-1,v,0xcda365,123);
                }
            }
            for(int i=0;i<p.BedCount;i++)
            {
                var bed=p.GetBed(i);
                int x=bed.X*W,y=bed.Y*H;
                for(int j=0;j<bed.Width*2;j++)
                {
                    int a=x+N(bed.Width*W), b=y+N(bed.Height*H);
                    if(p.IsApproach(a/W,b/H)) continue;
                    Patch(a,b,26+N(23),9+N(13),bed.Stage==2?Cut:Umber,104+N(55));
                    if(j%5==0) Litter(a,b,4+N(6),bed.Stage==0 ? Leaf : Moss);
                    if(j%7==1) Rootlet(a-16,b-6,a+29,b+N(13),1,bed.Stage==1 ? Silk : Root);
                }
            }
        }
    }
}
