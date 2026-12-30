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

        // Just one impression, with the scale of a fallen crown. From the
        // west the fronds seem organic. Across the northern edge, glimpses
        // of a woven structure. Everything lies flat under the real finds.
        void Leaf(int cx,int cy)
        {
            const int reach=348;
            int drift=N(32)-16;
            int wear=0;
            for(int i=-reach;i<=reach;i++)
            {
                double t=(i+reach)/(2.0*reach);
                double hull=Sin(PI*t);
                int x=cx+i;
                int y=cy-(int)Round(.30*i+hull*(17+25*Sin(9*t)));
                int top=(int)(hull*(101+22*Sin(8*t+.5)));
                int bottom=(int)(hull*(85-17*Cos(10*t)));
                if((i&1)==0) wear=Clamp(wear+N(5)-2,-7,7);
                int a=(int)(4*Sin(i*.083))+wear;
                int b=(int)(6*Cos(i*.062))-wear;
                for(int j=-top-a;j<=bottom+b;j++)
                {
                    int spread=Abs(j), ledge=(j<0?top+a:bottom+b)-spread;
                    // Two broad banks of loose material interrupt different
                    // parts of the stain. Let the underlying plate show.
                    int split=i+131-drift-j*5/9+a/2;
                    int wound=Abs(split)-24+j/4+wear;
                    int end=Abs(i-165+drift+j*2/3+b)-j/2-4;
                    if(ledge<=0||wound<0||end<0)continue;
                    // The long strands gather on one side of the spine
                    // and splay on the other. Several end well inside it.
                    int id=1024+i-(j<0?spread:spread*5/4)+spread*spread/(j<0?204:261);
                    int warp=id+id%223/19;
                    int tooth=warp/36;
                    int lane=warp%36;
                    int spur=tooth*31%53+22;
                    int loss=lane>25?Max(0,spread-spur):0;
                    if(ledge<loss || spread>spur+Abs(lane-6) && tooth%5==1 && lane<13)continue;
                    int strength=11+tooth%7;
                    int tone=j<0?0x686881:0x6a657c;
                    if(lane<=6 && tooth%4!=1){tone=Shadow;strength=16+tooth%6;}
                    if(lane>26 && spread>42 && tooth%4==3){tone=Cool;strength=12;}
                    if(lane<2&&(tooth%3!=1||spread<spur)) {tone=Bone;strength=13+spread%4;}
                    if(lane==10 && j<0 && tooth%3!=0 && N(4)>0){tone=Glaze;strength=10;}
                    if(lane>11 && lane<27 && (j+400+i/2)%9<2 && j<0 && tooth%3==0)
                    {
                        tone=Bone;
                        strength=7;
                    }
                    if(j>0 && lane==10 && spread>27 && tooth%4==2){tone=Cool;strength=18;}
                    if(j<0 && spread<spur && lane%6<2 && (j-i/5+200)%6<2)strength/=2;
                    // Preserve only short runs of the central thread. A
                    // continuous light bar suggests a road through the pan.
                    int cloud=Min(Abs(i+24+j)-32,Abs(i-86+j/2)-19);
                    int rubbed=cloud/3+spread+wear;
                    if(spread<3 && rubbed>2 && (tooth%4!=0 || j<0))
                    {
                        tone=j==-2?Cool:Glaze;
                        strength=Clamp(rubbed/3+3,2,(int)(hull*10)+3);
                    }
                    if(spread<28 && rubbed<0 && N(8)+rubbed<1)continue;
                    if(ledge-loss<4 && spread>22)strength/=2;
                    if(ledge-loss<10 && N(9)>ledge-loss)continue;
                    if(ledge<4&&N(3)==0)tone=Bone;
                    if(wound<17||end<12||rubbed<8)strength/=2;
                    if(wound<7 || end<4 || rubbed<3)strength/=2;
                    Dot(x,y+j,tone,strength);
                }
                if(i>-78 && i<195 && top>42 && i%12==0 && N(5)!=0 && Abs(i+131-drift+top/2)>top/4+42)
                {
                    int rim=y-top-a+7;
                    int fray=14+N(15);
                    Line(x,rim+2,x+fray/2,rim-fray,Cool,11);
                    Line(x+1,rim+3,x+fray/2+1,rim-fray+1,Bone,16);
                }
            }
        }
    }
}
