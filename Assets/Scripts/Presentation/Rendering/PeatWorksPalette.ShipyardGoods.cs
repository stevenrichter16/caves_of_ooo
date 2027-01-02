using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // Glass in a fitted timber rack. The fixed vessels are part of
            // the cabinet, never a count of loose items in its inventory.
            void GlassRack(int slot,int grain,int accent)
            {
                Start(slot,grain);
                Shadow();
                Rect(1,4,14,17,Ink);
                Rect(2,3,12,3,Ink);Span(2,4,12,wood[4]);Span(3,4,4,wood[6]);
                Rect(2,6,12,13,wood[0]);Rect(2,6,1,13,wood[3]);
                Rect(13,6,1,13,wood[2]);
                for(int row=0;row<2;row++)
                {
                    int y=6+row*7;
                    for(int u=0;u<2;u++)
                    {
                        int x=4+5*u;
                        int dye=u==row ? accent : (row==0?wood[4]:Tea(5));
                        int neck=x+1+u;
                        int lit=u==row ? Tea(7) : wood[6];
                        Span(neck-1,y,3,wood[3]);Dot(neck,y+1,dye);
                        Span(x+1,y+2,2,dye);Span(x,y+3,4,dye);
                        Span(x,y+4,4,Stipple(dye,wood[1],12));
                        Dot(x+1,y+2,lit);Dot(x,y+3,lit);
                    }
                    Span(2,y+5,12,wood[4]);Span(3,y+5,5,wood[5]);Span(3,y+6,10,wood[2]);
                }
                Rect(1,19,2,3,Ink);Rect(13,19,2,3,Ink);
                Dot(2,20,wood[3]);Dot(13,20,wood[3]);
            }

            void YardGoods()
            {
                GlassRack(Shipyard.Vials,31842,Tea(6));
                for(int n=0;n<4;n++)
                {
                    Start(Shipyard.Bed+n,7264+n);
                    TownCot(n);
                    for(int j=0;j<3;j++)
                    {
                        Span(4,13+2*j,9,Yarn(n%3,1));
                        Span(5,14+2*j,7,Yarn(n%3,2));
                    }
                    Span(4,12,8,wood[5]);
                    Start(Shipyard.Watch+n,7331);
                    Beacon(n==3?0:1+n);
                }
                for(int i=0;i<2;i++)
                {
                    Start(Shipyard.Pump+i,12497);
                    YardWell(i==1);
                    Start(Shipyard.Bow+i,12577+i);
                    Trestles(i==1);
                    Start(Shipyard.RaisedBow+i,22648+i);
                    LiftedKeel(i==1);
                    Start(Shipyard.Packing+i,12479+i);
                    Shadow();
                    Rect(1,7,14,15,YardLoam(0));Rect(2,8,12,12,wood[2]);
                    Rect(3,10,9,9,wood[1]);Span(2,8,12,wood[5]);
                    Span(2,9,12,wood[3]);Span(2,20,12,wood[4]);
                    Stroke(3,11,11,19,wood[4],2);
                    Stroke(3,19,11,11,wood[3],2);
                    if(i==1)
                    {
                        Rect(2,8,2,13,Tea(1));Rect(12,8,2,13,Tea(1));
                        for(int j=2;j<=12;j+=10)
                        {
                            Span(j,8,2,Tea(6));Dot(j,11,wood[6]);Dot(j,18,wood[4]);
                        }
                    }
                    else
                    {
                        Rect(2,9,1,11,wood[4]);Rect(13,9,1,11,wood[4]);
                    }
                }

                for(int n=0;n<6;n++)
                {
                    Start(Shipyard.Shaving+n,22383+n);
                    int centre=7+(n%3-1)*3;
                    for(int i=0;i<21;i++)
                    {
                        int u=centre+N(15)-7,v=N(24);
                        if(n>=3)
                        {
                            Span(u,v,2+N(5),YardLoam(1));
                            Span(u,v+1,2+N(3),YardLoam(2));
                            if(i%4==0)Dot(u+1,v,Tea(5));
                        }
                        else
                        {
                            Span(u,v+1,2,YardLoam(2));
                            Span(u,v,1+N(3),wood[i%5==1?6:4]);
                            if(i%4==2)Dot(u+1,v-1,wood[5]);
                        }
                    }
                }
                Start(Shipyard.Tin,12533);
                Shadow();
                Rect(1,17,14,5,Ink);Rect(2,17,12,3,DockStone(4));Span(3,17,10,DockStone(6));
                Rect(3,12,10,5,Ink);Span(4,13,8,wood[5]);Rect(5,14,6,2,Tea(5));
                for(int i=0;i<3;i++)
                {
                    int x=4+3*i,y=i==1?4:6;
                    Rect(x-1,y-1,4,13-y,YardLoam(0));Rect(x,y,2,12-y,wood[4]);
                    Dot(x,y,wood[6]);Span(x,10,2,Tea(6));
                }
                Start(Shipyard.Rolls,12514);
                Shadow();
                Rect(1,10,14,7,YardLoam(0));Rect(0,11,16,4,YardLoam(1));
                Rect(2,16,3,6,YardLoam(0));Rect(11,16,3,6,YardLoam(0));
                Rect(3,17,1,4,wood[3]);Rect(12,17,1,4,wood[3]);
                Rect(1,7,14,8,Yarn(0,1));Span(1,15,13,wood[4]);Span(3,14,10,YardLoam(0));
                Rect(1,4,14,10,YardLoam(0));Rect(2,5,12,8,wood[3]);
                for(int side=0;side<2;side++)
                {
                    int x=2+6*side;
                    Rect(x,6,6,6,dusk?0xb49b74:0xe5bc78);
                    Rect(x+1,5,4,6,dusk?0xe0c590:0xffe3a3);
                    for(int v=6;v<=10;v+=2)Span(x+1,v,v==10?2:4,wood[3]);
                }
                Rect(7,5,1,8,wood[2]);
                Rect(10,11,1,7,Yarn(0,3));Dot(10,17,wood[6]);
            }

            void Trestles(bool pitch)
            {
                Shadow();
                int black=YardLoam(0);
                for(int y=5;y<=16;y+=11)
                {
                    Rect(0,y,16,4,black);
                    Span(1,y+1,14,wood[4]);Span(1,y+2,14,wood[2]);
                    for(int side=1;side<16;side+=12)
                    {
                        Rect(side,y+2,2,4,black);
                        Dot(side,y+1,wood[6]);Span(side,y+3,2,wood[2]);
                    }
                }
                for(int y=0;y<22;y++)
                {
                    int d=Math.Abs(y-10);
                    int w=y<8?(pitch?5:6):d>=10?1:d>=9?2:d>=7?3:d>=5?4:d>=4?5:6;
                    int x=8-w;
                    Span(x,y,w*2,black);
                    if(w<=1)continue;
                    Span(x+1,y,w*2-2,pitch?wood[1]:wood[2]);
                    if(y%4==2)
                    {
                        Span(x+1,y,w*2-2,wood[5]);
                        Dot(x+1,y,wood[6]);
                        Span(8,y,1,wood[3]);
                    }
                    else if(y%4==3)Span(x+1,y,w*2-2,wood[0]);
                    if(pitch && y>5 && y<14)Span(9,y,w-2,y%3==1?Tea(2):black);
                    Dot(x+1,y,wood[5]);Dot(x+w*2-2,y,wood[3]);
                }
                Rect(7,1,2,21,pitch?wood[2]:wood[3]);Rect(7,1,1,20,pitch?wood[5]:wood[6]);
                Span(2,0,12,black);Span(3,1,10,pitch?wood[4]:wood[5]);
                Span(7,0,2,wood[5]);Span(7,22,2,black);Dot(8,3,wood[6]);
                if(pitch){Span(6,5,4,wood[3]);Span(7,6,2,wood[4]);}
            }

            // A pointed stem, narrow enough to keep ground on both sides.
            // It is filed into the layer underneath the passing traveler.
            void LiftedKeel(bool pitch)
            {
                int start=pitch?14:7;
                for(int y=start;y<24;y++)
                {
                    int d=y-start;
                    int w=Math.Min(pitch?5:6,1+d/2);
                    Span(8-w,y,2*w,YardLoam(0));
                    if(w>1)
                    {
                        Span(9-w,y,2*w-2,pitch?wood[0]:wood[2]);
                        Dot(9-w,y,wood[5]);Dot(w+6,y,wood[3]);
                        if(y%4==2)Span(9-w,y,2*w-2,pitch?wood[3]:wood[5]);
                    }
                    if(y>start)Span(7,y,2,pitch?wood[3]:wood[4]);
                    if(y>start+1)Dot(7,y,wood[6]);
                }
                if(!pitch)
                {
                    Span(5,12,5,wood[4]);Span(6,12,2,wood[6]);
                    Span(5,13,5,wood[0]);
                }
            }

            void YardWell(bool dry)
            {
                Shadow();
                // Broad, elliptical mouth and an open lifting frame.
                // The rope ends over the water. An empty well loses the
                // reflected strip inside the lip, never the stone course.
                Rect(1,11,14,9,YardLoam(0));Rect(3,9,10,13,YardLoam(0));
                Rect(2,12,12,7,DockStone(3));Rect(4,12,8,9,DockStone(4));
                Span(2,17,12,DockStone(1));Span(4,19,8,DockStone(2));
                Span(3,10,10,DockStone(5));Span(5,9,6,DockStone(6));
                Rect(3,11,10,4,YardLoam(0));
                if(!dry){Span(4,13,8,Tea(4));Span(4,14,7,Tea(6));Span(5,14,3,Tea(7));}
                Span(2,14,2,DockStone(6));Span(12,14,2,DockStone(5));
                Span(3,15,10,DockStone(6));Span(4,16,7,DockStone(5));
                Rect(4,17,1,2,DockStone(5));Rect(9,18,1,2,DockStone(1));
                Dot(7,16,DockStone(2));Dot(5,20,DockStone(5));
                for(int j=0;j<=13;j+=13)
                {
                    Rect(j,1,3,16,YardLoam(0));
                    Rect(j+1,2,1,13,wood[3]);Dot(j+1,12,wood[5]);
                    Stroke(j+1,8,j==0?5:10,4,YardLoam(0),2);
                    Stroke(j+1,7,j==0?5:10,3,wood[3]);
                }
                Rect(0,1,16,4,YardLoam(0));Span(1,2,14,wood[5]);Span(1,3,14,wood[2]);
                Rect(7,4,2,7,YardLoam(0));Rect(7,4,1,7,wood[6]);
                Span(6,10,4,YardLoam(0));Span(7,11,2,wood[3]);Span(7,9,2,wood[4]);
                Dot(1,3,wood[6]);Dot(14,3,wood[6]);
            }
        }
    }
}
