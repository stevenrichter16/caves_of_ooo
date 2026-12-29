using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // The three mouth floors share one footprint and an eastern exit.
        // All marks stop at the actual native material, including the stair.
        void DrawMouth(int site)
        {
            int x=(Zone.Width/2)*W+8,y=(Zone.Height/2)*H+12;
            const int rx=SinkholeMouthBuilder.RadiusX*W, ry=SinkholeMouthBuilder.RadiusY*H;
            for(int j=-ry;j<=ry;j++)
            for(int i=-rx;i<=rx;i++)
            {
                float r=i*i/(float)(rx*rx)+j*j/(float)(ry*ry);
                if(r<.41f || i>0 && Abs(j)<28) continue;
                Mark(x+i,y+j,0x464045,(int)(Min(.55f,r-.41f)*465)+N(15));
            }
            switch(site)
            {
                case 0: Vaults(x,y); break;
                case 1: Founders(x,y); break;
                case 2: Tide(x,y); break;
            }
        }

        void Vaults(int x,int y)
        {
            // Pairs of worn stone ribs meet at a point towards the descent.
            // A broad, uninterrupted aisle runs between the bases.
            for(int side=-1;side<=1;side+=2)
            {
                for(int span=0;span<5;span++)
                {
                    int foot=x-159+span*64;
                    int height=span==0 ? 74 : span==4 ? 92 : 128;
                    for(int j=height;j>=18;j--)
                    {
                        double t=j/(double)height;
                        int a=foot+(int)(81*Pow(1-t,2.25)),b=y+side*j;
                        Dash(a-8,b,16,0x704f39,136);
                        Dash(a-5,b,11,0x51434b,231);
                        Dash(a-3,b,7,0x9e8764,233);
                        Dash(a-2,b,2,0xcab588,201);
                        Dash(a+2,b,1,0x5f4943,214);
                        if(j%17==4) Dash(a-4,b,9,0x463239,161);
                        if(j%17==3) Dash(a-3,b,7,0xd4bf9b,112);
                    }
                }
                int line=y+side*17;
                for(int i=-164;i<=177;i++)
                {
                    Mark(x+i,line+1,Mould,222);
                    Mark(x+i,line,0x342934,196);
                    if(i%23!=1) Mark(x+i,line-1,Silk,154);
                    if(N(8)==0) Dash(x+i,line+side*(3+N(6)),2+N(3),Root,134);
                }
                for(int i=0;i<4;i++)
                {
                    int a=x-115+64*i,b=y+side*49;
                    // Repeated lozenges are part of the floor, never pickups.
                    for(int j=-8;j<=8;j++)
                    {
                        int r=6-Abs(j)*6/8;
                        Dash(a-r,b+j,r*2+1,Cut,178);
                        if(r>1) Dash(a-r+1,b+j,r*2-1,0xb08853,186);
                        if(r>3) Dash(a-r+2,b+j,r*2-3,Mould,154);
                    }
                }
            }
        }

        void Founders(int x,int y)
        {
            // Two opposed impressions left by a single rooting. Forks grow
            // towards one another, with a sliver of untouched rock between.
            for(int side=-1;side<=1;side+=2)
            {
                int a=x+side*154, b=y+side*52;
                Patch(a,b,78,49,Cut,113);
                Patch(a-side*44,b-side*16,65,25,Mould,98);
                Rootlet(a+side*30,b+side*21,x+side*41,y-side*16,11);
                Rootlet(a,b,x+side*106,y-side*89,7);
                Rootlet(a-side*43,b-side*20,x+side*32,y+side*88,8);
                Rootlet(x+side*133,y+side*39,x-side*36,y+side*48,5);
                for(int i=0;i<4;i++)
                {
                    int px=x+side*(68+i*8),py=y+side*(21-i*12);
                    int u=x+side*(6+i*i*2),v=y+side*(20-i*17);
                    Rootlet(px,py,u,v,5-i/2,i==0 ? Silk : Root);
                    Rootlet(u+side*7,v,x+side*(3+i*i*2),v-side*12,1,Silk);
                }
                Litter(a-side*48,b+12,13,Root);
                Litter(x+side*64,y-side*73,11,Moss);
            }
        }

        void Tide(int x,int y)
        {
            // A dry lake bed. Branching splits in the packed clay run
            // under flaking salt shelves. Keep a clear eastern approach.
            for(int n=0;n<39;n++)
            {
                int a=x-180+N(357), b=y-138+N(265);
                if (a>x+108 && Abs(b-y)<30) continue;
                for(int leg=0;leg<3;leg++)
                {
                    int u=a+3+N(9),v=b+N(14)-6;
                    Line(a,b+1,u,v+1,0xc8ad8e,112);
                    Line(a,b,u,v,0x403640,186);
                    if(leg==1) Line(a,b,a-3+N(8),b+6+N(10),0x49404b,165);
                    a=u; b=v;
                }
            }
            for(int i=-190;i<=198;i++)
            {
                int crest=(int)(24*Sin(i*.018)+6*Cos(i*.052)+3*Sin(i*.127));
                for(int band=0;band<4;band++)
                {
                    int a=x+i;
                    double fault=Sin(.036*i+band*2.4)+.66*Cos(.058*i+band*.73);
                    int reach=Min(12, (int)(16*(fault+.58))+N(3));
                    if (reach<1) continue;
                    int b=y-98+band*62+crest+(int)(11*Cos(i*.043+band*1.8)+5*fault);
                    int rise=1+(int)(Abs(Sin(.047*i+.9*band))*reach*.58)+N(2);
                    for(int d=-2;d<=rise+reach;d++)
                    {
                        int u=a+(d>rise ? (d-rise)/2 : 0);
                        if (d<0) Mark(u,b+d,0x49414a,reach*(9+N(5)));
                        else if(d<rise) Mark(u,b+d,0xe5c397,reach*(9+N(6)));
                        else Mark(u,b+d,0xb59781,(reach+1+rise-d)*(6+N(6)));
                    }
                    if(N(7)>0) Mark(a,b,0xffe2b1,reach*(15+N(6)));
                    if(fault>.9)
                    {
                        int crack=b+rise+5+(int)(fault*3);
                        Mark(a,crack,0xe2cea9,169);
                        Mark(a,crack+1,0x4a5059,125);
                    }
                    if(N(8)==0) Dash(a,b+rise+3+N(12),2+N(4),0xd2bc96,132);
                }
            }
        }
    }
}
