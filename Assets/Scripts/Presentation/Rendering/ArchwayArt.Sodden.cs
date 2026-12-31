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
            internal void MossShelf(UpperLevelLayout plan,int x,int y,bool knoll,(int x,int y) rack)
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
                            c=SoddenPeat.Pixel(u+13*y,depth,false);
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
                            if (!stair && d>4 && rack.x>=0)
                                turf=RackLitter((x-rack.x)*16+i-8,(rack.y-y)*24+j-Lift-21,turf,n);
                            c=d<=0 && !stair ? 0x1e251b :
                              d==1 && !stair ? 0x434222 : turf;
                            if (d>1 && d<5 && n%5<=1 && Fleck(u/9,v/3)%5!=1)
                                c=knoll ? 0x859543 : 0xa79e48;
                            if (d>6 && d<11 && n%89==0) c=0xaca553;
                        }
                        Dot(i,j,c);
                    }
                }
                if (!stair && (rack.x<0 || Abs(x-rack.x)>2 || Abs(y-rack.y)>1))
                    BogGrass(x,y,front,back,west||east,knoll);
            }

            // A trampled crescent runs round the drying place. Its worn
            // centre, two skids and loose straw remain after the basket goes.
            static int RackLitter(int a,int b,int color,int n)
            {
                if (Abs(a)>81 || Abs(b)>54) return color;
                int ring=Max(0,Abs(a)-22);
                int radius=ring*ring+b*b;
                int cut=180+Fleck((a+85)/5,(b+70)/3)%320;
                if (radius>1420+cut) return color;
                int clod=Fleck((a+180)/4,(b+150)/2);
                if (radius<640+cut) color=(clod%5) switch
                {
                    0=>0x725135,1=>0x674932,2=>0x7f5b37,_=>0x765536
                };
                else if (clod%4==0 || n%4==0) color=0x807037;
                if (radius>380 && radius<1200 && (clod%13==0 || clod%17==5))
                    color=n%3==1 ? 0x82603d : 0xba8d4d;
                if (radius<1240 && b<0 && b>-24 &&
                    ((a+b/6+49)%27==4 || (a+b/6+49)%27==5)) color=0x56372d;
                return color;
            }

            // Clustered at a surviving rim, never on a tread or the mat.
            void BogGrass(int x,int y,bool front,bool back,bool side,bool knoll)
            {
                int group=Fleck(x/3,y);
                if (!front && !back && !side || group%8<3 || Fleck(x,y)%5==2) return;
                int size=back ? 4 : side ? 3 : 2;
                for(int r=0;r<size;r++)
                {
                    int s=Fleck(x*5+r,y);
                    int root=back ? Lift+13+s%6 : Lift+6+s%4;
                    int stem=back ? 5+(s>>4)%7 : 3+(s>>4)%6;
                    int i=3+s%10;
                    Sedge(i,root,stem,s,knoll && back && s%8==2);
                    if (!knoll && s%3==1)
                    {
                        int lean=i<8 ? 1 : -1;
                        for(int k=1;k<=stem;k++)
                        {
                            int a=i+lean*(k*k/(stem*3));
                            Dot(a,root+k,k<4 ? 0x62412b : 0xc18d43);
                            if(k==stem) Dot(a+lean,root+k,0xe9b45f);
                        }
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
                    <=1=>knoll ? 0x304329 : 0x473a28,
                    2=>knoll ? 0x354d31 : 0x474c27,
                    3=>knoll ? 0x465f38 : 0x575e32,
                    4=>knoll ? 0x506535 : 0x666a36,
                    5=>knoll ? 0x61783a : 0x80763e,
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
