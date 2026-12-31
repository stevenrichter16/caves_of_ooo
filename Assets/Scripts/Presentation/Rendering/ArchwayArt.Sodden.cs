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
                    int column=u+13*y;
                    int fold=knoll || !front ? 0 :
                        Clamp((int)Round(Sin(column*.071)+Sin(column*.173)+1.5),0,3);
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
                        if(flight && j<=Lift+4)
                            c=TreadFace(i,j,!knoll && i>2 && i<13);
                        else if(front && depth>=1)
                        {
                            c=knoll ? SoddenPeat.Pixel(column,depth,false)
                                    : SoddenPeat.Bluff(column,depth,fold);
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

            // Leave an open dark mouth in an empty basket. A full one
            // shows a tied cover, even after the player changes its cargo.
            internal void MatBasket(bool filled)
            {
                Fill(1,9,14,5,0x281715);
                Fill(2,13,12,2,0x342119);
                Fill(3,13,10,1,0xd2a55a);
                Fill(3,11,10,2,0x251d1b);
                Fill(2,9,12,2,0xb8752a);
                Fill(2,10,12,1,0xf0c977);
                Dot(3,7,0xc39144);
                Dot(12,7,0x7b421a);
                if (!filled) return;

                Fill(3,11,10,8,0x241d1b);
                Fill(4,12,8,6,0x6e3422);
                Fill(4,15,8,3,0xa86334);
                Fill(4,17,7,1,0xc98b4e);
                Fill(6,11,3,8,0x392115);
                Fill(7,12,1,4,0xd2a565);
                Fill(7,16,1,3,0xf2d69b);
                Dot(8,18,0x9a6434);
                Dot(8,19,0x4a2b1a);
                Dot(9,19,0xcba15b);
                Dot(6,17,0xefe1a3);
                Dot(4,11,0x915327);
            }

            // Weave across the entire marked floor. Dark rectangles are
            // stains from lifting peat. Only the real basket holds a brick.
            // A torn corner is re-laced with fresher, broader strands.
            internal void DryingPlace(int piece)
            {
                int col=(piece-1)%5, row=(piece-1)/5;
                for(int i=0;i<16;i++)
                for(int j=0;j<24;j++)
                {
                    int x=16*col+i, y=(1-row)*24+j;
                    int n=Fleck(x+90,y), s=Fleck(x,80);
                    int side=Min(x,79-x);
                    int edge=Min(y,47-y);
                    int u=x-9, v=y-9;
                    if (side<4 || edge<1) continue;
                    int c=0;
                    int bottom=8-(s%6==0 ? 2 : s%2);
                    int top=37+(x<27 ? s%2 : x<53 ? s%4 : s%6);
                    if (side>=11 && y>=bottom-2 && y<=top)
                    {
                        // Broken contact and flattened earth at the foot.
                        c=0x45311f;
                        if (y>=bottom)
                        {
                            // Wide strips cross in an over-two, under-two
                            // pattern. A narrow split runs along one side.
                            int reed=(u+v/2)%5;
                            c=reed switch
                            {
                                0=>0x544027, 1 or 2=>0x876537, 3=>0xa98f51, _=>0x74502e
                            };
                            if (v%2==0 && reed>0) c=reed==3 ? 0x8a733f : 0x65502d;
                            if (n%17==0) c=0x794a22;
                            // A few rectangular stains, aligned with the
                            // hand that turned the bricks. No visible stock.
                            if ((x>=16 && x<36 && y>=16 && y<31 || x>=40 && x<54 && y>=15 && y<21)
                                && (x-6)%10<8 && (y-1)%8<6 && n%6!=0)
                                c=reed==3 ? 0x835728 : v%2==0 ? 0x583a23 : 0x593e27;
                            if (x>=49 && x<66 && y>=24+(x-49)/5 && y<=35 && n%8!=0)
                            {
                                int bind=(x*2-y+75)%7;
                                c=bind==0 ? 0x814f24 : bind<4 ? 0xc7aa62 : 0x96763b;
                            }
                            if (y<11 || y>34)
                            {
                                c=x%3==0 ? 0x654020 : x%3==1 ? 0xc58738 : 0x95642c;
                                if(s%5==0 && y>36)c=0x715830;
                                if(s%7==0 && y>36)c=0;
                            }
                            if (y==12 || y==34) c=0x432417;
                            if (y==13 || y==35) c=0xd59f50;
                            if (side is >=17 and <=18 or 30 or 31)
                                c=(v+2)%5==0 ? 0x714523 : x%2==1 ? 0x5c3219 : 0xd39a49;
                        }
                    }
                    // Split poles extend a little past each tied corner.
                    if (y>=6 && y<=40 && side>=8 && side<=12)
                    {
                        int k=side-8;
                        c=k switch {1=>0xbb783a,2=>0x8f5326,3=>0x61341c,_=>0x361e14};
                        if(y==40 || y==6)c=0x321e13;
                        if(y==39 && k>0 && k<4)c=k==1 ? 0xf0be70 : 0xaa692c;
                        if(y==37 && k==2)c=0x452516;
                    }
                    if (side>=6 && side<=15 && (Abs(y-34)<=2 || Abs(y-12)<=2))
                    {
                        int band=(side+y)%3;
                        if (side>=8 && side<=12)
                            c=band==0 ? 0x533019 : band==1 ? 0xab7433 : 0xe7c072;
                        else if (side<8)c=band==0 ? 0x442d1c : 0xb7803f;
                    }
                    // The near fringe has worn away in the middle.
                    // Even with the basket lifted, a low stain remains.
                    int a=Abs(x-40);
                    if (a<13 && y<13 && y>1 && (a<10 || y<10 || n%5==1))
                    {
                        if (y<5 && a>6+(y+1)*2) continue;
                        c=a>9 ? (n%4==0 ? 0x6a482d : 0x593c25)
                          : y>9 && s%4==0 ? 0x745135 : 0x433122;
                    }
                    if(c!=0)Dot(i,Lift+j,c);
                }
            }

            // A trampled crescent runs round the drying place. Its worn
            // centre, two skids and loose straw remain after the basket goes.
            static int RackLitter(int a,int b,int color,int n)
            {
                // The far hem lies against living moss. Short cut reeds
                // and trampled peat fan out at the side used for lifting.
                if (a<-74 || a>51 || b<-45 || b>38) return color;
                int chip=Fleck((a+90)/4,(b+60)/2);
                int torn=Fleck((a+104)/9,(b+51)/4)%9;
                int under=Max(Abs(a)-28,Abs(b-2)-14);
                int heel=Max(Abs(a+12)-24,Abs(b+15)-3);
                int drag=Max(Abs(a+40)-12,Abs(b+12-(a+45)/5)-3);
                int pressure=Min(under,Min(heel,drag+2));
                if (a>19 && b>4) pressure+=3;
                int wear=pressure-torn+3;
                if (wear>13) return color;
                if (wear<1 || wear<6 && chip%4!=1 || wear<10 && chip%6==0)
                {
                    int peat=(chip%5) switch
                    {
                        0=>0x644f32, 1=>0x63482e, 2=>0x705335, _=>0x705835
                    };
                    if (wear>2) return n%5<2 ? color : 0x706339;
                    if (b< -13 && a<15 && (a+b/5+86)%23 is 1 or 2) return 0x56372d;
                    return peat;
                }
                if (b<0 && wear<9 && chip%11==0)
                    return n%3==0 ? 0x876239 : 0xb78f55;
                if (a< -36 && b< -4 && (chip%6==0 || n%17==0)) return 0x7c783f;
                return color;
            }

            // Clustered at a surviving rim, never on a tread or the mat.
            void BogGrass(int x,int y,bool front,bool back,bool side,bool knoll)
            {
                int group=Fleck(x/3,y);
                if (!front && !back && !side || group%8<3 || Fleck(x,y)%5==2) return;
                if(!knoll && (back || side) && Fleck(x/2+3,y)%3==1)
                {
                    WindTuft(Fleck(x,y),back);
                    return;
                }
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

            // The wind combs a few of the back and side tussocks over.
            // Close the toes with dull blades before laying in the cotton.
            void WindTuft(int seed,bool back)
            {
                int x=7+seed%4;
                int y=Lift+(back ? 13 : 8)+seed%3;
                Fill(x-6,y,11,1,0x343f1c);
                Fill(x-4,y+1,8,2,0x495422);
                int blades=5+seed%5;
                for(int i=0;i<blades;i++)
                {
                    int n=Fleck(seed,i), a=x+n%8-4;
                    int dir=i%3==1 ? 1 : -1;
                    int h=3+(n>>4)%5;
                    for(int j=1;j<=h;j++)
                    {
                        int q=a+dir*(j*j/(2*h));
                        Dot(q,y+j,j==h ? 0xbfb052 : j<3 ? 0x334221 : 0x87913e);
                        if(j<h-2) Dot(q+dir,y+j,0x5d6e29);
                    }
                }
                int count=back ? 2+seed%2 : 1+seed%2;
                for(int i=0;i<count;i++)
                {
                    int h=(back ? 11 : 7)+Fleck(seed,11+i)%4-i*2;
                    int a=x-2+i*4;
                    for(int j=1;j<h;j++)
                    {
                        int q=a-j/4-(j>=h-2 ? 1 : 0);
                        Dot(q,y+j,0x32341b);
                        Dot(q+1,y+j,j==h-1 ? 0x75562b : 0xad893f);
                    }
                    int end=a-(h-1)/4-1;
                    Fill(end-1,y+h,3,2,0xb8a668);
                    Fill(end-1,y+h+1,2,2,0xe3d69f);
                    Dot(end-1,y+h+2,0xf1e6b9);
                    if(i==0) Dot(end-2,y+h+1,0xb7ad73);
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
            static int TreadFace(int i,int j,bool worn=false)
            {
                int h=Max(0,j-1), tread=Min(3,h/5), lane=h-tread*5;
                if(j==0 || i==0 || i==15) return TarWood;
                if(j>=21) return j==21 ? TarWood : 0x9d7245;
                if(lane==0) return 0x2c2221;
                if(i==2 || i==13)
                    return lane==4 ? Raffia : 0x684735;
                if(worn) return lane switch
                {
                    1=>0x3e2927,2=>0x553731,
                    3=>i+tread*2==10 ? 0x674235 : 0x9a704a,
                    // A wet bevel catches light even after the moss and
                    // the flats of the steps have sunk into shadow.
                    _=>i==5+tread || i==11-tread ? 0xb98f66 :
                       i>3 && i<12 ? 0xf3dcae : 0xd4b480
                };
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
