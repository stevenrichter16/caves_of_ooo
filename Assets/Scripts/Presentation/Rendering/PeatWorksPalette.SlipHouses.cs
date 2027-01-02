using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // The wattle survives in the same order on both banks. On the
            // far side some bark is planed through to pith and the small
            // squares of dyed wool have been worn to plain threads.
            void WickerBay(int mask,bool east,int turn)
            {
                int stem=dusk?0x313244:east?0x564e42:0x4d3928;
                int mid=dusk?0x595268:east?0x86735c:0x91613e;
                int sun=dusk?0x797688:east?0xc9b48e:0xdfae69;
                int vine=dusk?0x272c38:east?0x484c39:0x62641c;
                int tip=dusk?0x606255:east?0x868256:0xb9a344;
                int shade=dusk?0x101420:0x22191a;
                bool south=(mask&4)!=0,north=(mask&1)!=0;
                int x=(mask&8)!=0?0:3,right=(mask&2)!=0?16:13;
                int h=south?24:22,top=north?0:3;
                int w=right-x;
                Rect(x,top,w,h-top,Ink);
                if(!south)Span(x,22,w,shade,164);
                if(north||south)
                {
                    int dy=north?0:4;
                    Rect(4,dy,8,h-dy,shade);
                    Rect(5,dy,4,h-dy,stem);
                    for(int i=0;i<3;i++)
                    {
                        int a=dy+8*i;
                        Stroke(6,a,10,a+4,mid);
                        Stroke(6,a+1,10,a+5,shade);
                        Stroke(10,a+6,6,a+8,mid);
                        Span(6,a,3,stem);
                    }
                    if(mask==5)
                    {
                        int side=turn==1?5:7;
                        for(int i=0;i<24;i++)
                        {
                            int u=side+(i<12?i/4:(23-i)/4);
                            Dot(u,i,vine);
                            if(N(5)<2)
                            {
                                Span(u-1,i,3,vine);Dot(u-1,i-1,tip);
                            }
                        }
                        Span(8,6+turn*7,3,shade);Dot(10,7+turn*7,mid);
                    }
                    for(int i=0;i<2;i++)
                    {
                        int u=3+8*i;
                        Rect(u,top,2,h-top,Ink);Rect(u,top,1,h-top,i==0?mid:stem);
                        Rect(u,top+N(7),1,2+N(5),i==0?sun:mid);
                    }
                }
                if((mask&10)!=0 || mask==0)
                {
                    Rect(x,4,w,18,shade); Rect(x,9,w,10,stem);
                    Span(x,5,w,mid);
                    for(int i=0;i<5;i++)
                    {
                        int y=9+i*2;
                        Span(x,y,w,Ink);
                        int shift=x+N(5);
                        Span(shift,y,N(8)+2,Stipple(stem,mid,7));
                        if(i%2==1)Span(x+N(9),y+1,4,mid);
                    }
                    Span(x,4,w,sun);Span(x+N(4),4,4,mid);
                    Span(x,7,w,Ink);Span(x+N(3),8,w-4,vine);
                    Span(x,18,w,mid);Span(x,19,w,stem);
                    for(int j=0;j<4;j++)
                    {
                        int u=x+N(w-2),v=7+N(3);
                        Rect(u,v,1,1+N(4),vine);
                        Span(u-1,v,2,tip);
                    }
                    if(mask==10 && turn==1)
                    {
                        // A bundle of old ties hangs on the shaded face.
                        for(int i=0;i<4;i++)
                        {
                            int u=5+2*i,len=4+N(9);
                            Rect(u,6,2,len,shade);Rect(u,6,1,len-1,vine);
                            Dot(u,7,tip);Dot(u-1,4+len,mid);
                        }
                    }
                    if(mask==10 && turn==2)
                    {
                        Rect(5,4,5,9,shade);
                        Rect(6,4,3,8,east?mid:dusk?0x663e47:0xa95034);
                        Span(6,6,3,sun);Span(6,10,3,sun);
                        Dot(7,11,shade);
                    }
                }
                if(mask!=5 && (mask!=10 || turn==0))
                {
                    int u=mask==10?9:4;
                    int v=north?0:2;
                    Rect(u,v,7,h-v,Ink);Rect(u+1,v+1,5,h-v-2,stem);
                    Rect(u+1,v+1,2,h-v-2,mid);
                    Rect(u+1,v+1,1,6,sun);
                    Span(u+1,v+1,5,sun);Span(u+2,v+2,3,shade);
                    for(int j=0;j<2;j++)
                    {
                        Span(u,6+10*j,7,Ink);Span(u,7+10*j,7,mid);
                        Span(u+1,7+10*j,3,sun);
                    }
                }
            }

            void SlipInterior(bool east)
            {
                Start(EastRoad.Boards+(east?32:0),east?20226:20292,8,4);
                int baseTone=dusk?0x444357:east?0x716661:0x846047;
                int chink=dusk?0x28263a:east?0x514742:0x573d32;
                int high=dusk?0x646177:east?0x988d74:0xbd895b;
                Rect(0,0,128,96,chink);
                for(int j=0;j<12;j++)
                for(int i=0;i<9;i++)
                {
                    int u=i*16-8*(j%2),y=j*8;
                    int c=Stipple(baseTone,N(3)==1?high:chink,N(7));
                    Rect(u,y,15,7,c);
                    Span(u+1,y,13,Stipple(c,high,8));Span(u,y+1,1,chink);
                    Dot(u+14,y+6,chink);
                    Span(u+N(9),y+N(5)+1,2+N(4),Stipple(c,chink,6));
                }
                // One broad woven runner on the floor. Avoid thin stripes
                // at the entrance that can read as another step.
                int yarn=dusk?0x574053:east?0x4a5456:0x914832;
                int border=dusk?0x85665f:east?0x85816e:0xca8854;
                int warp=Stipple(chink,Ink,6);
                for(int v=0;v<2;v++)
                {
                    int y=9+v*48;
                    Rect(0,y,128,25,warp);Rect(0,y+1,128,22,yarn);
                    Span(0,y+2,128,border);Span(0,y+21,128,border);
                    for(int i=0;i<16;i++)
                    {
                        int x=i*8;
                        Span(x,y+4,5,warp);Span(x+2,y+19,5,warp);
                        if(east && (i+v)%3==0)continue;
                        Span(x+1,y+4,3,border);Span(x+3,y+19,3,border);
                        Dot(x+2,y+5,border);Dot(x+4,y+18,border);
                    }
                    for(int k=0;k<112;k++)
                        Span(N(128),y+N(20)+2,N(4)+1,Stipple(yarn,k%2==0?chink:border,5));
                }
            }

            void SlipLatch(int i)
            {
                bool shut=(i&1)==0,side=(i&2)!=0;
                if(side)
                {
                    for(int j=0;j<2;j++)
                    {
                        int y=j*19;
                        Rect(2,y,12,5,Ink);Rect(3,y+1,10,3,wood[2]);
                        Span(3,y+1,10,wood[5]);Span(5,y+2,6,wood[3]);
                    }
                    if(shut)
                    {
                        Rect(4,4,8,16,Ink);Rect(5,4,5,15,wood[3]);
                        Rect(5,4,1,15,wood[5]);Rect(8,4,1,15,wood[1]);
                        Span(4,6,8,Ink);Span(4,16,8,Ink);
                        Rect(9,10,2,2,Brass);
                    }
                    else
                    {
                        Rect(0,3,11,4,Ink);Span(1,4,9,wood[5]);Span(1,5,9,wood[3]);Dot(1,5,Brass);
                    }
                }
                else
                {
                    DwellingDoor(i);
                    if(!shut)Span(3,20,7,wood[4]);
                }
            }
        }
    }
}
