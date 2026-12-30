using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingImprint
    {
        // Old high-water terraces. Their flat facets cross tile boundaries,
        // but only today's solid evaporite can pick up an edge. Nothing here
        // samples a basin location or draws a live waterline.
        void Strand()
        {
            for (int i=0;i<42;i++)
            {
                int x=N(W),y=N(H), length=55+N(260);
                int dy=N(45)-22;
                for (int j=0;j<4;j++)
                {
                    int d=N(34);
                    Line(x+d,y+j*4,x+length,y+dy+j*4,Cool,13-j,Salt);
                    Line(x+d,y+j*4-1,x+length,y+dy+j*4-1,Bone,17-3*j,Salt);
                }
            }
            Plates(220);
        }

        void Pan(BeatingCompositionPlan plan,bool impression)
        {
            bool shelf=Abs(plan.WestY-plan.EastY)>8;
            Terraces(shelf);
            // Lopsided interlocking fields. No repeated unit or outline
            // along the approach. Leave an uninterrupted expanse on one bank.
            for (int n=0;n<9;n++)
            {
                int x=N(W),y=N(195)+(n%2==0?0:H-206);
                int length=120+N(shelf?364:246), fall=15+N(104);
                int direction=shelf?-1:1;
                int z=N(4);
                for (int j=0;j<length;j++)
                {
                    int tip=length/3;
                    int up=j<tip?j/3:tip/3-(j-tip)/11;
                    int down=Min(j/6,(length-j)/3);
                    int edge=y+direction*(j*fall/length)-up;
                    int depth=Max(0,up+down);
                    for (int k=0;k<depth;k++)
                        Dot(x+j-length/2,edge+k,k<2?Glaze:z==1?Honey:Cool,k==0?16:7,Salt);
                    if (depth>12 && N(5)>0) Dot(x+j-length/2,edge-1,Shadow,9,Salt);
                }
            }
            Plates(300);
            if (impression) Leaf(plan.FocalX*16+59,plan.FocalY*24+18);
        }

        // The highest water left a series of broken polygonal beaches.
        // They cross the more recent deposits and vanish into one another.
        void Terraces(bool shelf)
        {
            double pitch=shelf?-.27:.13;
            int phase=N(80);
            for (int n=0;n<7;n++)
            {
                int bank=phase-60+n*108;
                int start=N(340)-100;
                int x0=start-270, x1=x0+128+N(126);
                int v0=0,v1=N(65)-32;
                int step=N(26)+24;
                int hue=n%3==0?0x747481:n%3==1?0x857f7c:0x777888;
                int cracks=0, grain=0;
                for (int x=0;x<W;x++)
                {
                    if (x>=x1)
                    {
                        x0=x1;v0=v1;
                        x1+=32+N(122);v1=N(75)-44;
                        cracks=N(4)-1;
                    }
                    if ((x&3)==0) grain=Clamp(grain+N(5)-2,-3,3);
                    int y=bank+(int)((x-W/2)*pitch)+v0+(v1-v0)*(x-x0)/(x1-x0)+grain/2;
                    int depth=step+v1/3+grain/2;
                    for (int d=0;d<depth;d++)
                    {
                        int value=d==0?18:d<4?12:d<depth*2/3?7:4;
                        Dot(x,y+d,d==0?Shadow:hue,value);
                    }
                    if (N(6)>0) Dot(x,y-1,Glaze,17);
                    if (cracks>0 && N(5)>0)
                    {
                        Dot(x,y-grain-5,Bone,12);
                        Dot(x,y+5+grain/2,hue,17);
                    }
                    if (N(35)==0) Stroke(x,y+N(12),2+N(6),Glaze,8);
                }
            }
        }

        void Plates(int count)
        {
            for (int n=0;n<count;n++)
            {
                int x=N(W),y=N(H),w=24+N(68);
                int u=x+w/3, v=y-3-N(13);
                int a=x+w, b=v+N(6)-2;
                int strength=6+N(12);
                Line(x,y,u,v,Shadow,strength,Salt);
                Line(x,y+1,u,v+1,Glaze,strength,Salt);
                Line(u,v,a,b,Shadow,strength-1,Salt);
                Line(u,v+1,a,b+1,Glaze,strength+1,Salt);
                if (N(2)==0)
                {
                    Line(a,b,a+5,b+5,Shadow,13,Salt);
                    Stroke(a-11,b+3,9,Glaze,12,Salt);
                }
            }
        }

        // One ambiguous mark on the whole map. From the west, a vast fine
        // midrib. Along the north edge the parallel threads emerge in pairs,
        // cross, then end in frayed broken lengths. The feature has neither
        // solidity nor a point of interaction. The wind has taken two bites.
        void Leaf(int cx,int cy)
        {
            const int reach=346;
            int drift=N(45)-23;
            int wear=0;
            for (int i=-reach;i<=reach;i++)
            {
                double t=(double)(i+reach)/(reach*2);
                double hull=Sin(PI*t);
                int x=cx+i;
                int y=cy-(int)Round(.302*i+18*Sin(t*5.2));
                int top=(int)(hull*(107+12*Sin(t*9)));
                int bottom=(int)(hull*(83-15*Cos(t*7)));
                if ((i&1)==0) wear=Clamp(wear+N(5)-2,-6,6);
                int a=(int)(5*Sin(i*.12))+wear;
                int b=(int)(5*Cos(i*.16))-wear;
                for (int j=-top-a;j<=bottom+b;j++)
                {
                    int spread=Abs(j), ledge=(j<0?top+a:bottom+b)-spread;
                    int rib=j<0 ? i+j*7/9-j*j/400 : i-j*5/4+j*j/390;
                    int id=rib+702;
                    int warp=id+((id%127)*12/127);
                    int tooth=warp/32;
                    int lane=warp%32;
                    int tone=0x696c83;
                    int strength=15+tooth%4;
                    // Broken-off tip, a buried section and a second shorter
                    // interruption. The gaps lean in a different direction.
                    int gouge=Abs(i+116-drift-j/3+a*2+wear), split=Abs(i-145+drift+j/2+b);
                    if (gouge<15-j/2 || split<j/2-6) continue;
                    if (ledge<=0 || (ledge<7 && N(8)>ledge+1)) continue;
                    if (tooth%7==1 && spread>10 && j<0 && ledge<28) continue;
                    int spur=tooth*37%59+17;
                    if (lane<2 && (tooth%3!=0 || spread<spur)) { tone=Bone;strength=14+tooth%8; }
                    else if (lane<4 && spread<spur+11) { tone=0x8a8187;strength=6; }
                    else if (lane<=6 && tooth%4!=1) { tone=Shadow;strength=12; }
                    else if (j<0 && ledge>6 && lane%5==1 && N(5)>0)
                    {
                        tone=lane==11?Cool:Bone;
                        strength=lane==11?10:5;
                    }
                    else if (j<0 && ledge>6 && (j-i/6)%13==0 && N(3)>0) strength=6;
                    if (spread<2+(int)(hull*2))
                    {
                        tone=j==-2 ? Shadow : Glaze;
                        strength=(int)(hull*14)+2;
                    }
                    if (ledge<3 && N(3)==0) tone=Bone;
                    if (gouge<30-j/2 || split<j/2+3) strength/=2;
                    Dot(x,y+j,tone,strength);
                }
                if (i>=-90 && i<=115 && i%14==0 && top>42)
                {
                    int rim=y-top-a;
                    Line(x,rim+3,x+12,rim-14,Shadow,9);
                    Line(x+1,rim+3,x+14,rim-14,Bone,12);
                }
            }
        }
    }
}
