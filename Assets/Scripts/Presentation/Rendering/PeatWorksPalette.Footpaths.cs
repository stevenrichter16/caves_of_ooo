using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Footpath=RiverEnd,FieldSteps=Footpath+96,FarmLane=FieldSteps+1,FootpathEnd=FarmLane+64;

        private sealed partial class Painter
        {
            // Bend a continuous strip of worn grass around each corner.
            // All variants meet at the same half-edge in a 16 by 24 cell.
            void DrawFootpaths()
            {
                // Turf cut away around four worn steps. The yellow trail
                // cloth hangs from the left post, inside the stair tile.
                Start(FieldSteps,3466);
                Shadow();
                Rect(1,8,14,14,Ink);Span(3,7,10,Ink);
                Span(2,8,12,stone[5]);Span(3,9,10,stone[2]);
                Rect(2,10,2,10,stone[3]);Rect(12,10,2,10,stone[4]);
                Rect(4,10,8,10,0x101724);
                for(int i=0;i<4;i++)
                {
                    int y=20-3*i;
                    Span(2+i,y,12-2*i,stone[5-i]);
                    Span(3+i,y+1,10-2*i,stone[3-i]);
                }
                Span(11,8,3,0x84973f);Dot(14,9,0x59792c);Span(0,19,3,0x7f9337);
                Rect(1,2,3,13,Ink);Rect(2,3,1,11,0xa96e3b);
                Rect(2,3,6,5,Ink);Rect(2,4,5,3,0xd5892e);
                Span(2,4,5,0xffd868);Span(3,5,2,0xffb63b);
                Dot(7,6,0xeda739);
                for(int i=0;i<96;i++)
                {
                    Start(Footpath+i,3370+i);
                    Grassland(i%12);
                    FootWear(i&15,i>=48,(i/16)%3);
                }
                for(int i=0;i<64;i++)
                {
                    Start(FarmLane+i,3590+i);
                    Grassland(i%12);
                    CartRuts(i&15,(i&16)!=0,i>>5);
                }
            }

            // Twin ruts follow a single bend. The centre strip holds tufts
            // between the wheels. Turning grinds the straw into a wider fan.
            void CartRuts(int mask,bool yard,int variant)
            {
                int clay=dusk?0x515341:0x9b773e;
                int edge=dusk?0x2c493b:0x777c39;
                int earth=dusk?0x343e36:0x76542e;
                int chaff=dusk?0x747051:0xc49e54;
                int crown=dusk?0x3c543e:0x89813f;
                bool bend=mask is 3 or 6 or 9 or 12;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    double u=x-7.5,v=y-11.5;
                    double distance;
                    if(bend)
                    {
                        double dx=8-((mask&2)!=0?u:-u);
                        double dy=8-((mask&4)!=0?v:-v)*2/3;
                        distance=Math.Abs(Math.Sqrt(dx*dx+dy*dy)-8);
                    }
                    else
                    {
                        double offset=variant==0?-.55:.55;
                        if(mask==10)v-=offset*(1-u*u/64);
                        if(mask==5)u+=offset*(1-v*v/144);
                        double r=u*u+v*v;
                        if((mask&(u<0?8:2))!=0)r=Math.Min(r,v*v);
                        if((mask&(v<0?1:4))!=0)r=Math.Min(r,u*u);
                        distance=Math.Sqrt(r);
                    }
                    double fringe=yard?4.9+3.5*Math.Max(0,1-(u*u+v*v*.45)/95):4.8;
                    int scatter=N(32);
                    if(distance>fringe+1.45||scatter<(distance-fringe+1)*11)continue;
                    int color=distance>fringe-.4?edge
                        :Math.Abs(distance-3)<.78&&scatter>4?earth
                        :!yard&&distance<1.5&&scatter<23?crown
                        :scatter==26?chaff:clay;
                    Dot(x,y,color);
                }
                for(int i=0;i<(yard?6:2);i++)
                {
                    int x=3+N(9),y=6+N(12);
                    Span(x,y,2+N(2),i%2==0?chaff:edge);
                    if(yard)Dot(x+2,y-1,clay);
                }
            }

            void FootWear(int mask,bool croft,int phase)
            {
                int margin=dusk?0x375340:0x75843d;
                int soil=croft?(dusk?0x675442:0x9d7742):(dusk?0x556042:0x999249);
                int earth=croft?(dusk?0x514737:0x826636):(dusk?0x455431:0x898039);
                int light=croft?(dusk?0x938060:0xcda768):(dusk?0x82775a:0xc5af65);
                bool bend=mask is 3 or 6 or 9 or 12;
                bool finish=mask is 1 or 2 or 4 or 8;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    double u=x-7.5,v=y-11.5;
                    double distance;
                    if(bend)
                    {
                        // Quarter ellipse, tangent to each of the two exits.
                        double dx=8-((mask&2)!=0?u:-u);
                        double dy=8-((mask&4)!=0?v:-v)*2/3;
                        distance=Math.Abs(Math.Sqrt(dx*dx+dy*dy)-8);
                    }
                    else
                    {
                        double offset=phase-1;
                        if(mask==10)v-=offset*(1-u*u/64);
                        if(mask==5)u+=offset*(1-v*v/144);
                        double r=u*u+v*v;
                        if((mask&(u<0?8:2))!=0)r=Math.Min(r,v*v);
                        if((mask&(v<0?1:4))!=0)r=Math.Min(r,u*u);
                        distance=Math.Sqrt(r);
                    }
                    double width=(croft?3.4:2.8)+(finish?.9:0);
                    double edge=distance-width;
                    int noise=N(24);
                    if(edge>1.65||noise<4+8*edge)continue;
                    int color=edge>0?margin:noise<6?earth:noise==20?light:soil;
                    Dot(x,y,color);
                    if(noise==18&&edge<0)Dot(x+1,y,color);
                }
                // Short straw survives the cart wheels. The lighter path
                // carries crushed petals, with no extra harvestable plants.
                int a=5+N(6),b=9+N(7);
                if(croft)
                {
                    Span(a,b,3,earth);Span(a+2,b-1,2,light);
                    Dot(a-1,b+3,light);Dot(a,b+2,light);
                }
                else
                {
                    Dot(a,b,dusk?0x9f6172:0xe69574);
                    Dot(a+1,b-1,dusk?0xbd8790:0xf5c793);
                }
            }
        }
    }
}
