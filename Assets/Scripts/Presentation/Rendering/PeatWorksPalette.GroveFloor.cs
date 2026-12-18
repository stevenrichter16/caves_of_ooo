using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // 3 materials at each of 4 corners. Reuse boundary samples and reserve
        // extra silhouettes for the common unbroken expanses of one material.
        private const int Duff=ProfileEnd, Blanket=Duff+81, CarpetVariants=12;
        internal const int Fern=Blanket+3*CarpetVariants, HealingLeaf=Fern+8,
            Sway=HealingLeaf+8,
            // Intact NESW masks still have their own columns 0..15.
            Briar=((Sway+2*16+Columns-1)/Columns)*Columns,
            Fan=Briar+(VineEnd-Hurdle), FloorEnd=Fan+8;

        internal static int MossFrame(int corners,int form) => corners%40==0
            ? Blanket+corners/40*CarpetVariants+form%CarpetVariants : Duff+corners;

        private sealed partial class Painter
        {
            private void DrawUnderstory()
            {
                for(int i=Duff;i<Fern;i++)
                {
                    Start(i,731+i-Duff);
                    MossCarpet(i<Blanket ? i-Duff : 40*((i-Blanket)/CarpetVariants));
                }
                for(int v=0;v<8;v++)
                {
                    Start(Fan+v,305+v);
                    VioletShelf(v);
                    for(int pose=0;pose<3;pose++)
                    {
                        int drift=pose==0?0:pose==1?-1:1;
                        Start(pose==0?Fern+v:Sway+(pose-1)*16+v,640+v);
                        Bracken(v,drift);
                        Start(pose==0?HealingLeaf+v:Sway+(pose-1)*16+8+v,137+v);
                        SilverLeaf(v%4,v>=4,drift);
                    }
                }
            }

            // Bilinear terrain, broken up inside a tile with clustered pixels.
            // Match the fine grains at joins, including the north and south rims.
            private void MossCarpet(int code)
            {
                int nw=code%3,ne=code/3%3,sw=code/9%3,se=code/27;
                int dark=dusk?0x1c302d:0x303e26, light=dusk?0x30392c:0x45492b;
                int path=dusk?0x3f3a30:0x625436;
                int fleck=dusk?0x4f5633:0x72713c, shadow=dusk?0x122123:0x1b2c1c;
                for(int y=0;y<H;y++)
                {
                    int west=nw*(H-1-y)+sw*y, east=ne*(H-1-y)+se*y;
                    for(int x=0;x<W;x++)
                    {
                        int q=(west*(W-1-x)+east*x)*24/((H-1)*(W-1));
                        bool edge=x==0||y==0||x==W-1||y==H-1;
                        if(!edge) q+=N(7)-3;
                        q=Mathf.Clamp(q,0,48);
                        int baseColor=q<24 ? Stipple(dark,light,q) : Stipple(light,path,q-24);
                        Dot(x,y,baseColor);
                    }
                }
                bool worn=code==80;
                for(int j=0;j<(worn?4:8);j++)
                {
                    int x=2+N(12),y=1+N(21);
                    int mid=SampleGround(x,y);
                    int moss=Stipple(mid,N(2)==0 ? shadow : fleck,4+N(4));
                    Span(x-1,y,2+N(3),moss);
                    if(!worn || j==0)
                    {
                        Span(x-2,y+1,2+N(3),moss);
                        Dot(x+1,y-1,Stipple(moss,fleck,3));
                        Dot(x-1,y+2,moss);
                    }
                    if(j%3==1) Dot(x,y+1,Stipple(mid,shadow,7));
                }
                if(worn)
                {
                    int x=3+N(8),y=3+N(17);
                    Span(x,y,3,Stipple(path,wood[4],5));
                    Span(x+3,y+2,2,Stipple(path,soil[2],5));
                }
                // Fallen ochre leaves are low contrast and never stand upright
                // like collectible stems. Most tiles have no leaf cluster.
                if(code%40!=0 || N(worn?9:3)!=0)return;
                int cx=4+N(8),cy=4+N(15);
                int russet=dusk?0x634038:0x84502a, lit=dusk?0x82604a:0xb27634;
                int dir=N(2)==0?1:-1;
                Span(cx-1,cy+1,3,shadow);
                Span(cx-1,cy,3,russet);
                Span(cx+dir-1,cy-1,2,lit);
                Dot(cx+dir*2,cy+1,wood[2]);
                Dot(cx-dir*2,cy,wood[3]);
                if(N(2)==0)Span(cx-3,cy+3,2,russet);
                if(N(2)==0)Dot(cx+3,cy-2,lit);
            }

            private int SampleGround(int x,int y)
            {
                var c=pixels[(frame/Columns*H+H-1-y)*Width+frame%Columns*W+x];
                return (c.r<<16)|(c.g<<8)|c.b;
            }

            private static int Stipple(int a,int b,int t)
            {
                int k=24-t;
                int r=((a>>16)*k+(b>>16)*t)/24;
                int g=(((a>>8)&255)*k+((b>>8)&255)*t)/24;
                int bl=((a&255)*k+(b&255)*t)/24;
                return (r<<16)|(g<<8)|bl;
            }

            // In a grove the vines support themselves. The two curling roots
            // cross and uncross between common endpoints, with no fence posts.
            private void LiveBraid(bool north,bool east,bool south,bool west,int bend)
            {
                int bark=dusk?0x6c4b30:0x80512d, gold=dusk?0xbf8038:0xd7983f;
                int shade=dusk?0x0c2925:0x163320, leaf=dusk?0x36653f:0x547927;
                int lime=dusk?0x7f9c4c:0xa6bf3c, spot=dusk?0xaabd67:0xd4d852;
                bool spine=north||south,arc=east||west||!spine;
                void Spray(int x,int y,int dir)
                {
                    for(int i=0;i<4;i++)
                    {
                        int dx=x+dir*i,dy=y+(i==3?2:i==2?1:0);
                        Stroke(dx,dy-1,dx,dy+3,shade);
                        Stroke(dx,dy,dx,dy+1,i<3?leaf:shade);
                        Dot(dx,dy,i<3?lime:leaf);
                    }
                    Dot(x,y,spot);
                    Dot(x+dir,y+2,leaf);
                }
                if(spine)
                {
                    int start=north?0:arc?8:3, end=south?23:arc?16:20;
                    for(int y=start;y<=end;y++)
                    {
                        int r=Mathf.Min(y,23-y);
                        int turn=(r<2?0:r<6?1:r<9?2:1)*(bend%2==0?1:-1);
                        int x=7+turn;
                        Span(x-5,y,12,Ink);
                        Span(x-4,y,10,shade);
                        int dx=(r<2?-2:r<4?-1:r<6?0:r<9?1:2)*(bend>=2?-1:1);
                        if(r<3)dx=-2;
                        Span(x-dx-1,y,3,wood[2]);Dot(x-dx-1,y,leaf);
                        Span(x+dx-1,y,4,wood[0]);
                        Span(x+dx,y,2,bark);Dot(x+dx,y,gold);
                    }
                    if(north || !arc) { Spray(8,5,-1);Spray(9,6,1); }
                    if(south || !arc) { Spray(5,16,-1);Spray(9,17,1); }
                    if(!arc) { Spray(4,10,-1);Spray(10,12,1); }
                }
                if(!arc)return;
                int l=west?0:spine?6:1,h=east?15:spine?9:14;
                for(int x=l;x<=h;x++)
                {
                    int d=Mathf.Min(x,15-x);
                    int pin=x<7&&!west&&!spine?Mathf.Max(0,4-x):x>8&&!east&&!spine?Mathf.Max(0,x-11):0;
                    int top=5+(d<2?0:(d+bend)%3)+pin;
                    int foot=20-pin-(d<2?0:(x+bend)%2);
                    Stroke(x,top,x,foot,Ink);
                    Stroke(x,top+1,x,foot-1,shade);
                    if(!south)Dot(x,foot+1,Ink,129);
                    int wave=d<2?0:d<4?1:d<6?3:4;
                    int a=12+(bend%2==0?wave:-wave);
                    int b=16-wave+(bend==3?d/3:0);
                    Stroke(x,b-1,x,b+2,wood[0]);
                    Dot(x,b,leaf);Dot(x,b+1,bark);
                    Stroke(x,a-1,x,a+2,wood[0]);
                    Dot(x,a,gold);Dot(x,a+1,bark);
                    if(d>=4 && d<=6)Dot(x,a,wood[5]);
                    Dot(x,top+1,leaf);
                }
                if(west||!spine) { Spray(3,5+(bend%2),-1);Spray(2,8,1); }
                if(east||!spine) { Spray(12,6+(bend%2),1);Spray(12,8,-1); }
                Spray(7,4+(bend%3),1);Spray(7,5+(bend%3),-1);
                Spray(6+bend,17,bend%2==0?-1:1);
                if(!east&&!spine)Spray(11,13,1);
                if(!west&&!spine)Spray(4,12,-1);
                if(south){Stroke(6,15,7,21,bark,2);Stroke(6,16,7,21,gold);}
                if(north)Spray(7,7,1);
            }

            private void Bracken(int v,int drift)
            {
                int lo=dusk?0x102328:0x162b1a, mid=dusk?0x275041:0x47682b;
                int top=dusk?0x548750:0x8ca63f, gold=dusk?0x9db86c:0xc3d960;
                int root=7+(v%3-1), h=8+(v*5%6);
                Span(2,21,12,lo,130);Span(root-3,22,7,lo,90);
                if(v%2==0 || v==5)
                {
                    int side=v%4==0?1:-1;
                    int tip=root+side*2+drift;
                    int y=18-h;
                    Stroke(root,20,tip,y,lo,2);
                    Stroke(root,19,tip,y,top);
                    Span(tip+(side<0?-3:0),y-1,4,lo);
                    Span(tip+(side<0?-2:0),y-2,3,gold);
                    Dot(tip+side*3,y,top);
                    Dot(tip+side*2,y+1,mid);
                    Dot(tip+side,y,gold);
                }
                for(int j=0;j<4;j++)
                {
                    int side=(j+v)%2==0?-1:1;
                    int peak=20-(j<2?h:4)+(j==1?-2:j==3?1:0);
                    int width=5+((j+v)%3);
                    int baseX=j<2?root:8;
                    int oldX=baseX,oldY=20;
                    for(int u=0;u<=width;u++)
                    {
                        int x=baseX+side*u+drift*u/width;
                        int y=peak+((u-4)*(u-4)*(20-peak)+8)/16;
                        if(u==0) y=20;
                        Stroke(oldX,oldY+1,x,y+1,lo,2);
                        Stroke(oldX,oldY,x,y,mid);
                        oldX=x;oldY=y;
                        Stroke(x,y,x,y+2,lo);
                        Dot(x,y+1,mid);
                        if(u>=2 && u%2==0)
                        {
                            Dot(x,y+2,mid);
                            Dot(x+side,y+3,lo);
                        }
                        Dot(x,y,u==width?mid:j<2&&u%3!=0?gold:top);
                        if(u==1) Stroke(baseX,20,x,y+1,mid);
                    }
                }
                Span(root-1,20,3,mid);
                Dot(root,19,top);
            }

            // Broad silver midribs outdoors, upright folded blades in rain.
            private void SilverLeaf(int v,bool folded,int drift)
            {
                int pale=dusk?0xbddcbd:0xdcf6c9;
                int green=dusk?0x407c6a:0x51a372, cool=dusk?0x20524e:0x28614b;
                int shadow=dusk?0x10212a:0x152d28;
                Span(2,21,12,shadow,157);Span(5,22,6,shadow,110);
                for(int j=-2;j<=2;j++)
                {
                    int side=j%2==0?1:-1;
                    int end=8+(folded?2:3)*j+drift;
                    int tip=(folded?5:8)+Mathf.Abs(j)*(folded?2:3)+(v+j+2)%3;
                    int h=21-tip;
                    for(int i=h;i>=0;i--)
                    {
                        int x=end+(8-end)*i/h,y=tip+i;
                        int r=(i<1||i==h)?0:folded?1:i<3||i>=h-2?1:2;
                        Span(x-r-1,y,2*r+3,shadow);
                        Span(x-r,y,2*r+1,cool);
                        Span(x-r,y,r+1,green);
                        if(i<h-1)Dot(x,y,pale);
                        if(!folded && r==2 && i%3==0)Dot(x+side,y-1,pale);
                    }
                    Dot(end,tip-1,shadow);
                }
                Stroke(8,21,4,18,green);
                Stroke(8,21,11,18,cool);
                Dot(6,19,pale);
            }

            private void VioletShelf(int v)
            {
                int ink=dusk?0x181726:0x221827;
                int shade=dusk?0x38223d:0x48263f, purple=dusk?0x66416c:0x81507a;
                int edge=dusk?0x935374:0xb76983, cream=dusk?0xd5b685:0xf2d390;
                int ochre=dusk?0x976038:0xc98237, gill=dusk?0x6a4041:0x8f5039;
                Span(1,21,14,ink,170);Span(3,22,10,ink,138);
                int side=v%2==0?1:-1, root=side==1?7:8;
                Stroke(root-2,20,root+side-1,6,ink,5);
                Stroke(root,20,root+side,6,gill,3);
                Stroke(root+1,20,root+side,6,ochre);
                void Cap(int x,int y,int r,int tilt)
                {
                    int baseY=Mathf.Min(21,y+3+r);
                    for(int i=-r;i<=r;i++)
                    {
                        int t=Mathf.Abs(i), summit=y-1-(r*r-i*i)*3/(r*r);
                        int lip=y+i*tilt/r+(t==r?1:0);
                        Stroke(x+i,lip,x-tilt,baseY,ink);
                        Stroke(x+i,summit,x+i,lip,ink);
                        if(t==r) continue;
                        Stroke(x+i,lip+1,x-tilt,baseY-1,i%2==0 ? cream:gill);
                        Stroke(x+i,summit+1,x+i,lip-1,t>=r-2?shade:purple);
                        Dot(x+i,summit+1,i<=0?edge:purple);
                        Dot(x+i,lip,t>r-2 ? gill:ochre);
                        if(i==-r/2)Dot(x+i,lip,cream);
                    }
                }
                Cap(root+side,6+v%3,v==2||v==6?6:5,side);
                if(v!=3 && v!=6)Cap(root-side*2,10+(v%2),5,-side);
                Cap(root+side*(v%3==0?2:0),12+(v*3%4),6+(v<3?1:0),side);
                if(v%3!=2)Cap(root-side*4,19,3,-side);
                Span(root-2,20,4,gill);
                Span(root-1,20,2,ochre);
                Dot(root+4*side,19,g[3]);Span(root+3*side,20,2,g[1]);
            }
        }
    }
}
