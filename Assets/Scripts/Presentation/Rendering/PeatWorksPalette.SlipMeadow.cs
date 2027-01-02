using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // The cart track thins out past the pair of posts. Wear belongs
            // to the old ground, never to a lamp or a live destination.
            void SlipMeadow(int start,int section)
            {
                bool court=section==2;
                int w=court?EastRoad.Street:EastRoad.Run,h=court?EastRoad.Rows:EastRoad.Rise;
                Start(start,20100+section,w,h);
                w*=W; h*=H;
                int west=dusk?0x222a35:0x394022;
                int east=dusk?0x1c2330:0x343d38;
                int deep=dusk?0x171b29:0x1a261b;
                int light=dusk?0x343842:0x5a5123;
                int trace=dusk?0x473843:0x734d30;
                int riverStone=dusk?0x525265:0x807966;
                int lean=dusk?0x2b3044:0x373c40;
                int Worn(int a,int b)
                {
                    if(!court || a<0 || a>=w)return 0;
                    int x=a-200,y=b-310;
                    int square=29-(x*x+(y*3/2)*(y*3/2))/146;
                    int north=26-Math.Abs(x+(y+36)/9)-Math.Max(0,-y-55)-Math.Max(0,y);
                    int track=Math.Abs(y+44-(x>114?(x-114)/7:0));
                    int trail=22-track-Math.Max(0,(x-86)/7)-Math.Max(0,-x-14);
                    int westRun=18-Math.Abs(y-x/4)-Math.Max(0,(Math.Abs(x)-99)/6);
                    int cap=32-Math.Max(0,Math.Abs(x)-157);
                    return Math.Max(0,Math.Min(cap,Math.Max(Math.Max(square,north),Math.Max(trail,westRun))));
                }
                int Wind(int x,int y)=>court?Math.Min(24,Math.Max(0,(x+y/9-143)/6)):section*24;
                int Soil(int x,int y)=>Stipple(west,east,Wind(x,y));
                for(int x=0;x<w;x++)
                for(int y=0;y<h;y++)
                {
                    int c=Soil(x,y);
                    int n=Worn(x,y);
                    if(n>0)c=Stipple(c,trace,Math.Min(17,n*2/3+N(3)));
                    Dot(x,y,Stipple(c,deep,N(3)));
                }
                // Long scalloped groups in the lee of each ridge. Avoid a
                // repeated 16-pixel cadence in the silhouette of each patch.
                for(int i=0;i<w*h/304;i++)
                {
                    int x=N(w-36)+18,y=N(h-18)+9;
                    int ground=Soil(x,y),grey=Wind(x,y);
                    int hue=Stipple(light,lean,grey);
                    bool lit=N(3)!=0;
                    int dy=N(4)-2;
                    for(int k=0;k<27;k++)
                    {
                        int u=x+N(30)-15,v=y+N(9)-4+(u-x)*dy/7;
                        int n=Worn(u,v);
                        int ink=n>4?Stipple(ground,trace,Math.Min(18,n*2/3)):ground;
                        int c=Stipple(ink,n>5?(lit?riverStone:deep):lit?hue:deep,2+N(8));
                        Span(u,v,2+N(6),c);
                    }
                }
                for(int i=0;i<w*h/147;i++)
                {
                    int x=N(w-5)+2,y=N(h-4)+2,grey=Wind(x,y);
                    int c=Worn(x,y)>7?trace:Stipple(light,lean,grey);
                    Span(x,y,1+N(3),Stipple(Soil(x,y),i%3==1?deep:c,11+N(7)));
                    if(i%4==0)Dot(x+2,y-1,Stipple(c,riverStone,6));
                }
                // Thin exposed shale, dry edges and no closed pale ring
                // that could be mistaken for a pool or a pickup.
                for(int i=0;i<w*h/6617;i++)
                {
                    int x=N(w-40)+20,y=N(h-22)+11;
                    if(Worn(x,y)>8)continue;
                    int stone=Stipple(Soil(x,y),riverStone,11);
                    for(int j=0;j<8;j++)
                    {
                        int u=x+N(16)-8,v=y+N(7)-3;
                        Span(u,v,3+N(7),deep);
                        Span(u+1,v-1,2+N(6),j==3?Stipple(stone,riverStone,16):stone);
                    }
                }
                for(int group=0;group<w*h/1041;group++)
                {
                    int x=N(w-50)+25,y=N(h-29)+19;
                    int tone=Wind(x,y);
                    int leaf=Stipple(dusk?0x474851:0x90832d,dusk?0x343e53:0x68705c,tone);
                    int bloom=Stipple(dusk?0x988661:0xe5bc64,dusk?0x515568:0x85927f,tone);
                    bool seed=N(5)==0 && tone<20;
                    bool flower=!seed && N(10)==0 && tone<12;
                    int count=2+N(5);
                    for(int j=0;j<count;j++)
                    {
                        int u=x+N(42)-21,v=y+N(14)-7;
                        if(Worn(u,v)>2)continue;
                        int size=(seed?5:2)+N(5);
                        Span(u-2,v+1,4+N(4),deep);
                        Span(u-3,v+2,7,Stipple(Soil(u,v),deep,15));
                        bladeRoot=v;
                        for(int k=0;k<5;k++)
                        {
                            int top=v-size+N(4),left=u+k-2,end=left+k-2;
                            Stroke(left,v,end,top,Stipple(deep,leaf,6+N(12)));
                            if(k==1||k==3)Dot(end,top-1,leaf);
                            if(seed && k%2==0)Rect(end,top-2,1,2,Stipple(leaf,bloom,6+N(12)));
                            if(flower && k%3==0)Span(end,top-1,2,Stipple(bloom,dusk?0xb9b0ad:0xffefce,14));
                        }
                        bladeRoot=0;
                    }
                }
                if(court)
                {
                    // Only a few yard lengths are rutted. Describe the last
                    // sharp stretch by the first lamp, then let it scatter.
                    for(int u=179;u<381;u++)
                    {
                        int v=268+Math.Max(0,(u-295)/7);
                        int strength=Math.Min(18,Math.Min((u-179)/2,(381-u)/4));
                        for(int k=-1;k<=1;k+=2)
                        {
                            int y=v+k*7+N(2);
                            if(N(26)>strength)continue;
                            Span(u,y,1+N(3),Stipple(Soil(u,y),deep,strength));
                            if(N(3)==0)Span(u,y+2,2,Stipple(Soil(u,y),riverStone,strength/2));
                        }
                    }
                    SlipApron(200,310);
                }
                bladeRoot=-1;
            }

            // Irregular ring of five courses. The mouth and timbers
            // belong to a separate one-cell object at the crown.
            void SlipApron(int x,int y)
            {
                int dark=dusk?0x101321:0x241e23;
                int flag=dusk?0x474456:0x77664c,light=dusk?0x676078:0xb09a74;
                for(int j=-2;j<=2;j++)
                {
                    int w=(j==0?3:Math.Abs(j)==2?1:2);
                    for(int i=-w;i<=w;i++)
                    {
                        int u=x+i*11-5+(j%2)*3;
                        int v=y+j*7-3+N(2)-1;
                        int value=Stipple(flag,dark,2+N(9));
                        Span(u-2,v+6,13,Stipple(value,dark,15));
                        Rect(u,v,11,6,dark);
                        Rect(u+1,v,9,5,value);
                        Span(u+2,v,7,Stipple(value,light,10+N(9)));
                        Span(u+1,v+1,3,Stipple(value,light,8));
                        Span(u+7,v+4,2,Stipple(value,dark,7));
                        if(N(3)==1)Dot(u+9,v+1,dark);
                    }
                }
                for(int i=0;i<74;i++)
                {
                    int u=N(82)-41,v=N(42)-21;
                    int t=u*u+v*v*3;
                    if(t<990 || t>1500)continue;
                    Span(x+u,y+v,N(5)+1,Stipple(dark,flag,N(24)));
                }
            }

            // Only the upper, dry lip. Wind and the walker can part
            // the heads. Roots do not overlap the neighboring water tile.
            void SlipBank(bool east)
            {
                int width=EastRoad.Reach*W;
                Start(EastRoad.Verge+(east?EastRoad.Reach:0),east?20712:20795,EastRoad.Reach,1);
                int root=dusk?0x191b2a:0x212422;
                int baseTone=dusk?east?0x1c2330:0x222a35:east?0x343d38:0x394022;
                int blade=dusk?0x424254:east?0x686948:0x716c29;
                int gold=dusk?0x736878:east?0x9e9469:0xd69a44;
                Rect(0,0,width,H,baseTone);
                for(int j=0;j<159;j++)
                {
                    int x=N(width),y=N(22);
                    Span(x,y,1+N(9),Stipple(baseTone,j%3==0?blade:root,2+N(6)));
                }
                for(int x=0;x<width;x++)
                {
                    int n=Math.Abs((x%80)-40);
                    Rect(x,20+Math.Min(3,n/10)+N(2),1,4,root);
                }
                for(int j=0;j<9;j++)
                {
                    int start=j==0?57:j==1?147:N(width-16)+8;
                    int thick=j<2?12:4;
                    for(int k=-thick;k<thick;k++)
                    {
                        int x=start+k,y=21+N(3);
                        int len=N(5)+thick-Math.Abs(k);
                        int u=x+(k<0?-len/4:len/4);
                        if(x<0||u<0||x>=width||u>=width)continue;
                        bladeRoot=y;
                        Stroke(x,y,u,y-len,root);
                        Stroke(x+1,y-1,u+1,y-len,Stipple(root,blade,10+N(15)));
                        if(len>8 && k%3==0)
                        {
                            Rect(u,y-len,2,4,Stipple(blade,gold,13));
                            Rect(u,y-len,1,3,gold);
                        }
                        else if(len>2)Dot(u,y-len,blade);
                    }
                    bladeRoot=-1;
                }
            }

            void SlipRiver(int edge,int beat)
            {
                int dark=dusk?0x0c1724:0x0e2626;
                int cool=dusk?0x1d2d44:0x154142;
                int rim=dusk?0x28384a:0x41716a;
                int glint=dusk?0x6e8497:0xc2ccaa;
                Rect(0,0,W,H,Stipple(dark,cool,11));
                for(int i=0;i<32;i++)
                {
                    int u=N(16),v=N(24),w=N(9)+2;
                    Span(u-w/2,v,w,Stipple(dark,cool,N(19)+3));
                    if(i%9==0)Span(u,v+1,2+N(3),Stipple(cool,rim,4+N(7)));
                }
                if(beat>=0)
                    for(int i=0;i<6;i++)
                    {
                        int u=N(10)+beat-2,v=N(22)+1,wide=4-Math.Abs(beat-i%4);
                        Span(u-2,v,wide+4,rim);
                        Span(u,v,wide,Stipple(rim,glint,4+wide*4));
                    }
                if((edge&1)!=0)
                    for(int x=0;x<W;x++)
                    {
                        Rect(x,0,1,3+N(3),dark);
                        Rect(x,0,1,1+N(2),dusk?0x313541:0x50532c);
                        if(N(4)==0)Span(x,6+N(3),N(5)+1,rim);
                    }
                if((edge&1)!=0 && N(4)!=1)
                {
                    int u=N(7)+3;
                    int reed=dusk?0x505464:0x887738;
                    for(int i=0;i<6;i++)
                    {
                        int x=u+i,y=N(5)+2;
                        Stroke(x,0,x+(i<3?-2:1),y,Stipple(dark,reed,7+N(14)));
                        if(i==1||i==4)Dot(x,y,reed);
                        if(i==5)Span(u-1,8+N(3),6,Stipple(cool,glint,6));
                    }
                }
                if((edge&4)!=0)
                {
                    Span(0,23,16,dark);
                    for(int i=0;i<3;i++)Span(N(14),22-N(3),3+N(4),rim);
                }
                if((edge&2)!=0)Rect(15,0,1,24,dark);
                if((edge&8)!=0)Rect(0,0,1,24,dark);
            }
        }
    }
}
