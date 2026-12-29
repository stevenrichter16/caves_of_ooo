namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Pasture=LeavesEnd, Headland=Pasture+36, Furrow=Headland+48, Stubble=Furrow+48,
            Heads=Stubble+8, Grazer=Heads+3, FieldStride=4, FieldSalt=Heads+3*FieldStride, FieldBog=FieldSalt+64, FieldEnd=FieldBog+64;

        internal const int FieldLane=CourtEnd, FieldFence=FieldLane+128, FieldShrub=FieldFence+48,
            FieldOrchard=FieldShrub+4, Woven=FieldOrchard+4, HarvestEnd=Woven+48;

        private sealed partial class Painter
        {
            // Only full pools reach the rim. Keep the receding puddle,
            // damp ground and cracked bed on the existing supply frames.
            private void FieldBasin(int mask,int band,bool salt)
            {
                if(band!=2){Basin(mask,band,salt);return;}
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int edge=salt ? (dusk?0x6c6878:0x857663) : (dusk?0x3f392c:0x615334);
                int glint=salt ? (dusk?0xa5a9be:0xeee1b4) : (dusk?0x808055:0x9a9b54);
                int shoal=salt ? (dusk?0x496c83:0x64969c) : (dusk?0x365454:0x526d5d);
                int water=salt ? (dusk?0x2b4767:0x345f80) : (dusk?0x162c36:0x203c40);
                int light=salt ? (dusk?0x678bab:0x8ec2c7) : (dusk?0x506d71:0x75998b);
                for(int y=0;y<24;y++)
                {
                    int dy=System.Math.Min(n?24:y,s?24:23-y);
                    int round=dy==0?4:dy==1?2:dy<4?1:0;
                    // Keep the same depth across joined cell edges. A
                    // short inward bend interrupts long straight banks.
                    int left=w?0:round+(y>=9 && y<=13 ? 1 : 0);
                    int right=e?15:15-round-(y>=5 && y<=7 ? 1 : 0);
                    for(int x=left;x<=right;x++)
                    {
                        int depth=System.Math.Min(dy,System.Math.Min(w?16:x-left,e?16:right-x));
                        int tone=depth==0 ? (N(6)==0?glint:edge) :
                            depth==1 || depth==2 && N(3)==0 ? shoal : water;
                        Dot(x,y,tone);
                    }
                }
                // Small, staggered reflections. Never stripe the full tile.
                int u=3+N(5),v=4+N(7);
                Span(u,v,2+N(3),shoal);
                Span(u+1,v,2,light);
                Span(9-N(5),14+N(6),2+N(3),shoal);
                if(salt)Dot(u+4,v-1,light);
            }

            private void DrawFields()
            {
                for(int i=0;i<64;i++)
                {
                    if(i<48)
                    {
                        Start(FieldFence+i,i+1311);
                        FieldShelter(i%16,false);
                        Start(Woven+i,i+2012);
                        WovenThorn(i%16,i/16);
                    }
                    if(i<4)
                    {
                        Start(FieldShrub+i,i+344);
                        FieldShelter(0,true);
                        Start(FieldOrchard+i,i+94);
                        FieldTree(i);
                    }
                    Start(FieldSalt+i,i+118);
                    Grassland(i%12);
                    FieldBasin(i%16,i/16,true);
                    Start(FieldBog+i,i+218);
                    Grassland(i%12);
                    FieldBasin(i%16,i/16,false);
                }
                for(int i=0;i<128;i++)
                {
                    Start(FieldLane+i,i+1718);
                    Grassland(i%12);
                    int kind=i%64/16;
                    if(kind>=2)TurnSoil(kind==3?15:i%16);
                    if(kind!=2)WheelWear(i%16,kind==1,kind==3);
                }
                for(int i=0;i<36;i++)
                {
                    Start(Pasture+i,i+340);
                    Grassland(i);
                }
                for(int i=0;i<48;i++)
                {
                    Start(Headland+i,i+611);
                    Grassland(i%12);
                    WornGrass(i%16);
                    Start(Furrow+i,i+411);
                    Grassland(i);
                    Ploughed(i%16);
                }
                for(int i=0;i<8;i++)
                {
                    Start(Stubble+i,93+i);
                    // Broken stems, with occasional husks lying across the drill.
                    for(int j=0;j<3+i%3;j++)
                    {
                        int x=3+8*(j%2)+N(2), y=4+N(16),h=1+N(3);
                        Span(x-1,y+1,3,soil[2],145);
                        Rect(x,y-h,1,h,wood[3]);Dot(x,y-h,wood[5]);
                        Dot(x-1,y-1,wood[4]);Dot(x-2,y-2,wood[3]);
                        if(N(3)==0){Dot(x+1,y-2,wood[4]);Dot(x+1,y-3,wood[5]);}
                    }
                    if(i%2==0)
                    {
                        int x=4+N(6),y=5+N(14);
                        Span(x,y,3,wood[4]);Span(x+3,y-1,2,wood[3]);
                    }
                }
                for(int pose=0;pose<3;pose++)
                {
                    for(int i=0;i<3;i++)
                    {
                        Start(Heads+i+pose*FieldStride,i+57);
                        RipeHeads(i,pose);
                    }
                    Start(Grazer+pose*FieldStride,410);
                    ReedBack(pose);
                }
            }

            // Wind-pruned orchard trees. Keep the entire crown within
            // its cell so an enemy behind the trunk is still readable.
            private void FieldTree(int variant)
            {
                int bark=wood[1],deep=dusk?0x10292b:0x1d3526,leaf=dusk?0x1c4840:0x426b32;
                int light=dusk?0x305b50:0x859c34,top=dusk?0x526d5a:0xc3b84d;
                int root=6+variant%3,lean=variant==1?-1:1;
                Span(root-5,22,10,deep,120);
                Span(root-4,21,11,deep,155);
                for(int y=11;y<22;y++)
                {
                    int x=root+(21-y)/5*lean;
                    Span(x-2,y,5,Ink);Span(x-1,y,3,bark);
                    Dot(x-1,y,y<15?wood[2]:wood[4]);
                    if(y%3!=0)Dot(x,y,wood[2]);
                }
                Span(root-3,21,7,Ink);Span(root-2,20,3,wood[3]);Dot(root+2,20,wood[2]);
                for(int i=0;i<5;i++)
                {
                    int y=16-i;
                    Span(root+lean+i-1,y,3,bark);Dot(root+lean+i-1,y-1,wood[3]);
                    Span(root+lean-i-1,y-2,3,bark);Dot(root+lean-i,y-3,wood[3]);
                }
                void Crown(int x,int y)
                {
                    for(int j=-3;j<=4;j++)
                    {
                        int w=5-(System.Math.Abs(j)*System.Math.Abs(j)+2)/5;
                        Span(x-w,y+j,2*w+1,deep);
                        if(j<3)Span(x-w+1,y+j-1,w*2-1,j<0?light:leaf);
                    }
                    Span(x-2,y-4,4,top);
                    for(int i=0;i<9;i++)
                    {
                        int u=x-4+N(8),v=y-2+N(6);
                        Span(u,v,N(2)+1,v>y?deep:leaf);
                        if(N(3)==0)Dot(u,v-1,v<y?top:light);
                    }
                }
                Crown(4,8+variant%2);Crown(11,variant==3?8:10);
                Crown(root+lean*2,5+variant%2);
            }

            private void FieldShelter(int mask,bool shrub)
            {
                int shade=dusk?0x0d2326:0x213529;
                int dark=dusk?0x103333:0x284827;
                int leaf=dusk?0x1e4a42:0x457132;
                int sun=dusk?0x326056:0x82a13c;
                int tips=dusk?0x617d67:0xc1bd55;
                // Join the dark core first. Leaf silhouettes spill out of
                // it in clumps, leaving a band of tangled stems underneath.
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int dx=x-8,dy=y-(shrub?15:11);
                    int distance=dx*dx+dy*dy;
                    if((mask&(dx<0?8:2))!=0)distance=System.Math.Min(distance,dy*dy);
                    if((mask&(dy<0?1:4))!=0)distance=System.Math.Min(distance,dx*dx);
                    if(distance<=32+N(9))
                    {
                        Dot(x,y+4,shade,110);Dot(x,y+2,shade);
                        Dot(x,y,distance<24?dark:shade);
                    }
                }
                int lo=(mask&8)==0?2:0,hi=(mask&2)==0?13:15;
                if((mask&4)==0)
                    for(int x=lo+1;x<hi;x+=3+N(3))
                    {
                        Rect(x,shrub?16:12,1,5,wood[2]);
                        Dot(x+1,shrub?18:14,wood[3]);Dot(x-1,shrub?17:13,wood[4]);
                    }
                int top=(mask&1)!=0?0:shrub?10:5,bottom=(mask&4)!=0?24:shrub?16:13;
                for(int y=bottom;y>=top;y-=3)
                for(int x=lo;x<=hi;x+=3+N(2))
                {
                    int a=x+N(3)-1,b=y+N(3)-1;
                    if((mask&1)==0 && y==top && (x<2 || x>13) && N(2)==0)continue;
                    Span(a-1,b-1,3,dark);Span(a-2,b,5,dark);Span(a-1,b+1,4,dark);
                    int tone=y<top+4||N(4)==0?sun:leaf;
                    Span(a-1,b-2,3,tone);Span(a-2,b-1,3,leaf);Span(a-1,b,2,leaf);
                    Dot(a+2,b-1,tone);
                    if(y<top+4 && N(2)==0)Dot(a-1,b-3,tips);
                    if(N(3)==0)Dot(a,b+2,leaf);
                }
            }

            // Laid hawthorn. A high crown on the light side, a line of
            // bent stems below it and occasional rusty clusters of haws.
            private void WovenThorn(int mask,int variant)
            {
                int lo=(mask&8)==0?2:0, hi=(mask&2)==0?13:15;
                int dark=dusk?0x102d32:0x263f29;
                int mid=dusk?0x1d4744:0x45662d;
                int sun=dusk?0x456650:0x9bab43;
                int berry=dusk?0x86534c:0xc6542f;
                for(int x=lo;x<=hi;x++)
                {
                    int y=3+N(3);
                    Rect(x,y,1,14,dark);
                    Rect(x,y,1,6,mid);
                    Dot(x,y,sun);
                }
                FieldShelter(mask,false);
                if((mask&4)==0)
                    for(int x=lo;x<=hi;x++)
                    {
                        int y=16+(x+variant)%4/2;
                        Dot(x,y+1,dark);
                        Dot(x,y,wood[2]);
                        if(x%4==2)Rect(x,y-2,1,4,wood[3]);
                    }
                for(int n=0;n<variant;n++)
                {
                    int x=3+N(10),y=6+N(6);
                    Span(x,y,2,berry);Dot(x+1,y+1,berry);
                    Dot(x,y-1,dusk?0xc0805e:0xf7ae56);
                }
            }

            private void TurnSoil(int mask)
            {
                int brown=dusk?0x384745:0x927042;
                int gold=dusk?0x435349:0x9f8049;
                int worn=dusk?0x2a443c:0x7e7941;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int edge=16;
                    if((mask&1)==0)edge=System.Math.Min(edge,y);
                    if((mask&2)==0)edge=System.Math.Min(edge,15-x);
                    if((mask&4)==0)edge=System.Math.Min(edge,23-y);
                    if((mask&8)==0)edge=System.Math.Min(edge,x);
                    if(edge<N(4))continue;
                    Dot(x,y,edge<4? worn : N(5)==0?gold:brown);
                }
                for(int j=0;j<6;j++)
                {
                    int x=3+N(10),y=4+N(16);
                    Span(x,y,2+N(3),j%2==0?gold:worn);
                    if(j%3==0)Dot(x+1,y-1,wood[5]);
                }
            }

            // Paired wheel prints on the main haul, one narrow trail to
            // the stacks. Fade into grass at dead ends and broken margins.
            private void WheelWear(int mask,bool foot,bool turn)
            {
                int dirt=dusk?0x374944:0x987441;
                int grass=dusk?0x2b4840:0x7a7840;
                int straw=dusk?0x55645a:0xc59d59;
                int rut=dusk?0x253b3a:0x715432;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int dx=x-8,dy=y-12;
                    int d=dx*dx+dy*dy;
                    if((mask&(dx<0?8:2))!=0)d=System.Math.Min(d,dy*dy);
                    if((mask&(dy<0?1:4))!=0)d=System.Math.Min(d,dx*dx);
                    if(d>(foot?8:38)+N(25))continue;
                    int color=turn?dirt:grass;
                    if(foot)
                    {
                        if(d<5 && N(6)!=0)color=dirt;
                    }
                    else if(d==9 || d==16 && N(4)==0)color=N(4)==0?dirt:rut;
                    else if(d<26 && N(9)!=0)color=N(11)==0?straw:dirt;
                    if(d>20 && N(3)==0)continue;
                    Dot(x,y,color);
                }
                for(int i=0;i<2;i++)
                {
                    int x=2+N(11),y=5+N(15);
                    Span(x,y,2,N(3)==0?straw:grass);
                }
            }

            private void Grassland(int i)
            {
                int bed=dusk ? 0x1a413b : 0x597340;
                int moss=dusk ? 0x204b42 : 0x647e45;
                int shade=dusk ? 0x163938 : 0x4e693b;
                Rect(0,0,W,H,bed);
                for(int j=0;j<11;j++)
                {
                    int x=N(16),y=N(24),c=N(4)<1+i/12 ? moss : shade;
                    Span(x-2,y,3+N(5),c);
                    Span(x,y-1,1+N(4),c);
                    if(N(2)==0)Span(x-1,y+1,1+N(3),c);
                }
                for(int j=0;j<7;j++) Dot(N(16),N(24),N(2)==0?g[3]:shade);
                if(i%12<3)return;
                int a=3+N(9),b=6+N(15);
                int count=i%12>=8 ? 4 : 2;
                for(int j=0;j<count;j++)
                {
                    int x=a+N(7)-3,y=b+N(5)-2,h=1+N(count);
                    int dir=j%2==0?-1:1;
                    Span(x-1,y,3,shade);
                    bladeRoot=y;
                    for(int k=0;k<h;k++)
                    {
                        Dot(x+dir*(k/2),y-k,k==0?g[1]:g[3]);
                        Dot(x+dir*(k/2)+1,y-1-k,k==h-1 ? g[4] : g[2]);
                    }
                    if(i%12==9 && j%2==0)Dot(x+dir*(h/2)+1,y-1-h,g[6]);
                    bladeRoot=-1;
                }
            }

            // Chaff at the margins breaks up the rectangle without claiming an
            // extra soil tile. Two drills close together wear a shared verge.
            private void WornGrass(int mask)
            {
                int dry=dusk?0x354638:0x837a3a, tan=dusk?0x555033:0xa18b43;
                for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                    {
                        int d=20;
                        if((mask&1)!=0)d=System.Math.Min(d,y);
                        if((mask&2)!=0)d=System.Math.Min(d,15-x);
                        if((mask&4)!=0)d=System.Math.Min(d,23-y);
                        if((mask&8)!=0)d=System.Math.Min(d,x);
                        if(d+N(6)>7)continue;
                        Dot(x,y,N(6)==0?tan:dry);
                        if(N(13)==0)Span(x,y,2,wood[4]);
                    }
            }

            // Straight seed drills run through a bed. Exposed ends feather out
            // into the grass. Adjacent drills share the soil along their seam.
            private void Ploughed(int mask)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int bed=dusk ? 0x49333a : 0x825232;
                int lip=dusk ? 0x674047 : 0x99623a;
                for(int y=0;y<H;y++)
                {
                    int left=w ? 0 : 1+N(2),right=e ? W : W-1-N(2);
                    for(int x=left;x<right;x++)
                    {
                        if(!n && y<2+N(2) || !s && y>20+N(2))continue;
                        int a=x%8;
                        int c=a==2 || (a==1 && N(4)!=0) ? soil[3] : a==4 && N(4)!=0 ? lip : bed;
                        if(N(7)==0)c=N(2)==0?soil[3]:lip;
                        if((!w && x==left)||(!e && x==right-1)||(!s && y==20)) c=soil[2];
                        Dot(x,y,c);
                    }
                }
                for(int j=0;j<6;j++)
                {
                    int x=2+N(12),y=4+N(16);
                    Span(x,y,2,soil[2]); Dot(x,y-1,wood[3]);
                }
            }

            private void RipeHeads(int variant,int wind)
            {
                Span(1,20,14,Ink,100); Span(4,21,8,Ink,130);
                for(int i=0;i<3;i++)
                {
                    int x=3+5*i,tip=i==1?1:4+(variant+i)%4;
                    int bend=wind==2 || (wind==1 && i!=0) ? 1 : 0;
                    Rect(x-1,tip+6,2,14-tip,soil[1]);
                    Rect(x,tip+6,1,13-tip,wood[5]);
                    for(int j=0;j<3;j++)
                    {
                        Dot(x-1-j,17-j,g[4]); Dot(x+1+j,19-j,g[2]);
                        Dot(x+1+j,18-j,g[5]);
                    }
                    x+=bend;
                    Rect(x-2,tip+2,5,6,soil[1]);
                    Rect(x-1,tip,3,9,soil[2]);
                    Dot(x,tip,wood[6]);
                    for(int j=0;j<3;j++)
                    {
                        int y=tip+1+2*j;
                        Span(x-1,y,3,dusk?0xca6936:0xe6801f);
                        Span(x-1,y,2,dusk?0xffbd58:0xffd346);
                        Dot(x+1,y+1,dusk?0xe6903d:0xffac29);
                        Dot(x-1,y+1,soil[5]);
                    }
                    Dot(x,tip+1,0xffefaf);
                    Dot(x,tip+7,wood[4]);
                }
            }

            // The grazer is one tile, with four dark hooves, a low muzzle and
            // a ridge of reed hair. A blink and a nose dip imply no food state.
            private void ReedBack(int pose)
            {
                int hide=dusk?0x804945:0x9b4d2d, fur=dusk?0xb6714b:0xd4833d;
                int straw=dusk?0xeab969:0xffdc8d, shade=dusk?0x352331:0x52292b;
                Span(1,21,13,Ink,125); Span(3,22,9,Ink,74);
                for(int x=2;x<=11;x+=3)
                {
                    int hoof=x==2||x==8 ? 21 : 19;
                    Rect(x-1,15,2,hoof-14,Ink);
                    Rect(x,16,1,hoof-16,hoof==21 ? fur : shade);
                    Dot(x+1,hoof,Ink);
                }
                // The rump is round and high, the chest tapers down.
                Span(3,7,6,Ink);Span(2,8,8,Ink);Rect(1,9,10,7,Ink);
                Span(2,16,9,Ink);Span(6,17,4,Ink);
                Span(0,10,2,Ink);Dot(0,11,hide);Dot(0,12,Ink);
                Span(3,8,6,hide);Rect(2,9,8,6,hide);Span(4,15,6,shade);
                Span(3,10,6,fur);Span(2,11,6,fur);Span(2,12,4,fur);
                Dot(3,12,straw);Dot(5,11,straw);Dot(6,13,wood[4]);Dot(2,14,wood[5]);
                for(int a=3;a<=9;a+=2)
                {
                    int top=a==5?4:a==7?3:6;
                    for(int j=top;j<=9;j++)
                    {
                        int b=a-(9-j)/3;
                        if(a==3 && j<8) b--;
                        Dot(b-1,j,Ink); Dot(b,j,j==top ? Ink : j==top+1 ? straw : g[5]);
                    }
                }
                // Sweep the short rear blade back. Keep the high perch.
                Dot(2,5,Ink); Dot(2,6,Ink); Dot(3,7,Ink);
                Dot(3,6,straw); Dot(4,7,g[5]);
                int y=pose==1?11:9;
                Span(8,y,6,Ink); Rect(8,y+1,6,6,Ink);Span(7,y+2,8,Ink);
                Rect(9,y+1,4,5,fur); Span(10,y+1,3,straw);Span(8,y+5,2,hide);
                Rect(7,y-2,2,3,Ink);Dot(8,y-1,fur);Dot(9,y,Ink);
                Span(12,y-1,2,Ink);Dot(14,y-2,Ink);Dot(13,y,wood[5]);
                Rect(11,y+4,5,4,Ink);Span(10,y+4,4,wood[6]);
                Span(11,y+5,4,wood[5]);Dot(13,y+6,shade);Dot(11,y+6,straw);
                Dot(11,y+3,Ink);Dot(12,y+3,Ink);
                if(pose!=2){Dot(11,y+2,Ink);Dot(12,y+2,0xffffdf);}
            }
        }
    }
}
