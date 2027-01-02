using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            int DockStone(int i)
            {
                if(dusk)return i switch
                {0=>0x0e1220,1=>0x1a232c,2=>0x2c3540,3=>0x38414e,4=>0x4c5665,5=>0x5b6971,_=>0x899599};
                return i switch
                {0=>0x1b191e,1=>0x393031,2=>0x51453e,3=>0x6d5e4d,4=>0x93785a,5=>0xb59268,_=>0xe3c192};
            }

            // Share dye, border and knot between the rug and each door
            // hanging. The three houses hang different stages of a frame.
            int Yarn(int house,int k)
            {
                if(house==0)return k switch
                {0=>dusk?0x261c2a:0x3c1e20,1=>dusk?0x452031:0x692726,
                 2=>dusk?0x5b2d35:0x843728,_=>dusk?0x783f41:0xae5031};
                if(house==1)return k switch
                {0=>dusk?0x101d29:0x13242a,1=>dusk?0x112e35:0x16363b,
                 2=>dusk?0x184146:0x205158,_=>dusk?0x205357:0x2b6661};
                return k switch
                {0=>dusk?0x161729:0x212039,1=>dusk?0x232041:0x302a4c,
                 2=>dusk?0x2d2951:0x3e355f,_=>dusk?0x3e3761:0x544572};
            }

            void YardHouses()
            {
                for(int n=0;n<64;n++)
                {
                    Start(Shipyard.Wall+n,32836+n);
                    DockWall(n&15,n>>4);
                }
                for(int n=0;n<16;n++)
                {
                    Start(Shipyard.Flat+n,13368+n);
                    DockFlags(n);
                }
                for(int j=0;j<3;j++)
                {
                    int wide=11-j*2;
                    for(int s=0;s<2;s++)
                    {
                        Start(Shipyard.Flags+2*j+s,13122+s+20*j);
                        DockWall(s==1?2:8,j);
                        int x=s==1?2:3;
                        Rect(x,4,11,17,DockStone(0));
                        Rect(x+1,5,9,14,Yarn(j,1));
                        Span(x,4,11,wood[4]);Span(x+1,5,9,wood[6]);
                        for(int v=1;v<10;v++)
                        {
                            if(v%2==0)Rect(x+v,18,1,3,wood[5]);
                            Dot(x+v,16,Yarn(j,3));
                        }
                        for(int t=0;t<4;t++)
                        {
                            Dot(x+5-t,9+t,wood[5]);Dot(x+5+t,9+t,wood[5]);
                            Dot(x+5-t,15-t,wood[5]);Dot(x+5+t,15-t,wood[5]);
                        }
                        Dot(x+5,12,wood[6]);
                    }
                    // Draw each slice as a continuous wall and only then
                    // carve the occupied segment of the rack on its face.
                    for(int u=0;u<wide;u++)
                    {
                        Start(Shipyard.Frames+12*j+u,13211+u+j*16);
                        DockWall(10,u&3);
                    }
                    Start(Shipyard.Frames+12*j,3345+j,wide);
                    WallTimbers(j,wide*W);
                    int high=j==2?3:4;
                    for(int h=0;h<5*high;h++)
                    {
                        Start(Shipyard.House+20*j+h,4923+h+13*j);
                        DockFlags((j+h)&15);
                    }
                    Start(Shipyard.House+20*j,14349+j,5,high);
                    Knotwork(j,high*H);
                }
            }

            void DockFlags(int n)
            {
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int d=x==(y/12==0?4:12)?0:y%12==0?0:y%12==1?1:2;
                    int color=d==0?DockStone(1):d==1?DockStone(3):Stipple(DockStone(2),DockStone(3),9+n%5+N(4));
                    Dot(x,y,color);
                }
                Span(1+N(10),2+N(19),3,DockStone(2));
                Span(N(12),2,2,DockStone(3));
            }

            void DockWall(int mask,int n)
            {
                int a=(mask&8)!=0?0:1,b=(mask&2)!=0?16:15;
                int extent=(mask&4)!=0?H:7;
                Rect(0,0,W,H,DockStone(0));Rect(a,0,b-a,extent,DockStone(5));
                if((mask&1)==0)
                {
                    Span(a,0,b-a,DockStone(0));
                    Span(a,1,b-a,DockStone(6));
                    Span(a,2,b-a,DockStone(4));
                }
                if(a>0)
                {
                    Rect(1,1,1,extent-1,DockStone(6));
                    Rect(2,1,1,extent-1,DockStone(3));
                }
                if(b<16)Rect(b-2,2,2,extent-2,DockStone(3));
                if(extent==H)
                    for(int h=1;h<24;h+=8)
                    {
                        Span(a,h,b-a,DockStone(2));
                        Span(a,h+1,b-3-a,DockStone(6));
                        Span(3+N(7),h+5,2,DockStone(4));
                    }
                else
                {
                    Rect(n+4,1,1,5,DockStone(3));Rect(n+5,2,1,4,DockStone(6));
                    Span(a,6,b-a,DockStone(4));
                    Span(a,7,b-a,DockStone(6));
                    Span(a,8,b-a,YardLoam(1));
                    for(int j=0;j<3;j++)
                    {
                        int y=10+j*4,split=(j*7+n+2)%15;
                        Span(a,y,b-a,j==0?DockStone(2):DockStone(3));
                        Span(a,y+1,b-a,DockStone(2));
                        Span(a,y+2,b-a,DockStone(1));
                        Rect(split,y,1,3,DockStone(0));
                        Dot(split+1,y,DockStone(4));
                    }
                }
                if(((mask&10)==2 || (mask&10)==8) && (mask&5)!=0)
                {
                    int x=a>0?1:11;
                    Rect(x,2,4,20,Ink);Rect(x+1,3,2,18,Tea(5));
                    for(int y=4;y<23;y+=8)
                    {
                        Span(x,y,4,wood[3]);Span(x+1,y,2,wood[5]);Dot(x+2,y+1,YardLoam(0));
                    }
                }
            }

            void WallTimbers(int house,int width)
            {
                int edge=8+house*3;
                Rect(edge,9,width-2*edge,3,YardLoam(0));
                Span(edge,9,width-2*edge,wood[3]);
                Span(edge+1,10,width-2*edge-2,wood[1]);
                int count=house==0?10:house==1?8:6;
                for(int i=0;i<count;i++)
                {
                    int u=edge+4+(width-2*edge-10)*i/(count-1),dir=i<count/2?1:-1;
                    int length=house==2?8:i%5==0?10:11;
                    for(int v=0;v<length;v++)
                    {
                        int bend=house==0?v*v/10:house==1?(v*v+3*v)/17:v/2;
                        int x=u+dir*bend;
                        Span(x-2,11+v,6,YardLoam(0));
                        Span(x-1,11+v,3,v<2?wood[2]:wood[3]);
                        Dot(x-1,11+v,v==2 || v==length-1?wood[6]:wood[4]);
                    }
                    Rect(u-2,7,5,5,YardLoam(0));
                    Rect(u-1,8,3,3,wood[3]);Span(u-1,8,3,wood[5]);Dot(u,10,wood[1]);
                }
                if(house==2)
                    for(int j=0;j<2;j++)
                    {
                        Span(13,15+4*j,width-26,wood[1]);
                        Span(13,16+4*j,width-26,wood[3]);
                    }
            }

            void Knotwork(int house,int h)
            {
                int h0=house==2?3:8, bottom=h-h0;
                int pale=dusk?0x9d876c:0xe5ba75, gold=dusk?0x695852:0xb17a46;
                for(int v=h0;v<bottom;v++)
                for(int u=2;u<78;u++)
                {
                    int a=Math.Abs(u-40),b=Math.Abs(v-h/2);
                    int edge=Math.Min(Math.Min(u-2,77-u),Math.Min(v-h0,bottom-1-v));
                    int c=Yarn(house,N(100)<6?3:2);
                    if(edge<2)c=Yarn(house,0);
                    else if(edge==2 || edge==5)c=(u+v)%3==0?gold:pale;
                    else if(edge==4 && ((u^v)&1)==0)c=gold;
                    else if(edge<8)c=Yarn(house,1);
                    else if(house==0)
                    {
                        int d=a+2*b;
                        if(d is 17 or 26)c=gold;
                        if(d==25 || d is 23 or 22 && u%3==0)c=pale;
                        if(d==18)c=Yarn(0,0);
                        if(d<16)c=Yarn(1,d<9?3:2);
                        if(d==9 || d==8)c=gold;
                        if(b>19 && Math.Abs(8-u%16)==b-19)c=gold;
                    }
                    else if(house==1)
                    {
                        int d=Math.Abs(a-15)+b;
                        if(d is 11 or 10)c=gold;
                        if(d==8 || d==4)c=pale;
                        if(d<4)c=Yarn(0,2);
                        if(Math.Abs(a%14-7)+b==26)c=gold;
                        if(Math.Abs(a%14-7)+b==19)c=Yarn(1,3);
                    }
                    else
                    {
                        int bow=Math.Abs(a-13)/4;
                        if(a<=24 && (Math.Abs(b-bow)==8 || a==0 && b<12 || a==24 && b<=10))c=pale;
                        if(a is >3 and <22 && (v+bow)%4==0 && b<8)c=gold;
                    }
                    Dot(u,v,c);
                }
                for(int u=3;u<78;u+=3)
                {
                    Dot(u,h0-1,Yarn(house,2));Dot(u,bottom,Yarn(house,2));
                    Dot(u,h0-2,gold);Dot(u,bottom+1,gold);
                }
            }
        }
    }
}
