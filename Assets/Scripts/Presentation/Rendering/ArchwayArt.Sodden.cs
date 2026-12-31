using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Retain the approved native tileset's footprint, including its
            // inside corners and all contact shadows. Sweep the *material*
            // through it in world pixels. A one-cell neck never scales a bank.
            internal void MossShelf(UpperLevelLayout plan,int x,int y,bool knoll)
            {
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), back=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var to);
                bool flight=stair && to.y>y;
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i;
                    int side=Min(west ? i : 30,east ? 15-i : 30);
                    int edge=side<1 ? 3 : side<2 ? 1 : 0;
                    for(int j=0;j<height;j++)
                    {
                        var src=pixels[start+j*Stride+i];
                        if (src.a<222) continue;
                        int depth=Lift+4-j+(front ? edge : 0);
                        int v=(Zone.Height-y)*24+j;
                        int d=Min(side,Min(back ? Lift+23-j : 32,front ? j-Lift : 32));
                        int n=Fleck(u,v);
                        int c;
                        if(flight && j<=Lift+4) c=TreadFace(i,j);
                        else if(front && depth>=1)
                        {
                            c=SoddenPeat.Pixel(x*15+i+13*y,depth,false);
                            if(depth>=22) c=0x18191a;
                        }
                        else if(stair && to.y==y && j>Lift+4 && j<Lift+22 &&
                                (to.x<x ? i : 15-i)<5)
                        {
                            int q=to.x<x ? i : 15-i;
                            c=q==0 ? 0x503324 : q==1 ? 0xd69557 : 0xa97848;
                            if(q==2 && j%13==0) c=TarWood;
                        }
                        else
                        {
                            // Broad hummocks, old mowing lines and a torn crest.
                            // Treat a sight-sized patch as a unit of pigment.
                            int turf=MossAt(u,v,knoll);
                            c=d<=0 && !stair ? 0x1e251b :
                              d==1 && !stair ? 0x434222 : turf;
                            if (d>1 && d<5 && n%5<=1) c=knoll ? 0x859543 : 0xa79e48;
                            if (d>6 && d<11 && n%89==0) c=0xaca553;
                        }
                        Dot(i,j,c);
                    }
                }
            }

            static int MossAt(int x,int y,bool knoll)
            {
                int grain=Fleck(x,y);
                int band=Fleck(x/5,y/2);
                double drift=Sin(x*.054+y*.018)+Sin(y*.128+x*.013)+.56*Sin(x*.131-y*.073);
                int tone=(int)(14+drift*3+(band%7-3)+(grain%12==2 ? 5 : 0));
                return (tone/4) switch
                {
                    <=1=>knoll ? 0x354529 : 0x584429,
                    2=>knoll ? 0x414f2b : 0x5f542a,
                    3=>knoll ? 0x485e2e : 0x676431,
                    4=>knoll ? 0x536731 : 0x797135,
                    5=>knoll ? 0x5d7537 : 0x837d3b,
                    _=>knoll ? 0x798841 : 0x958945
                };
            }

            // Split slabs faced with wood, inset into the actual cut.
            // Their bright noses stop where the two mossy cheeks begin.
            static int TreadFace(int i,int j)
            {
                int h=Max(0,j-1), tread=Min(3,h/5), lane=h-tread*5;
                if(j==0 || i==0 || i==15) return TarWood;
                if(j>=21) return j==21 ? TarWood : 0x9d7245;
                if(lane==0) return 0x2c2221;
                if(i==2 || i==13)
                    return lane==4 ? Raffia : 0x684735;
                return lane switch
                {
                    1=>0x764533,
                    2=>0xa67349,
                    3=>i+tread*2==10 ? 0xa5794a : 0xddaa68,
                    _=>0xefd095
                };
            }

            internal void BogCheek(int side)
            {
                for(int j=0;j<Lift+4;j++)
                for(int i=0;i<4;i++)
                {
                    int x=side>0 ? i : 15-i;
                    if (pixels[start+j*Stride+x].a==0) continue;
                    int c=i==0 ? TreadFace(1,j) : i==1 ? TarWood :
                        i==2 ? (j%6==0 ? 0xb5723c : 0x724231) : 0x472726;
                    Dot(x,j,c);
                }
            }
        }
    }
}
