using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        const int Dome=WoodEnd+64,WindTree=Dome+48;
        internal const int Cup=WindTree+48, SkyHeath=Cup+4, CloudBasin=SkyHeath+8, Windbreak=CloudBasin+144, SummitEnd=Windbreak+7;
        internal static int SummitFloor(int x,int y,bool rim)=>WoodEnd+(rim?32:0)+PeatWorksRelief.Pattern(x,y);
        internal static int SummitRock(int x,int y,int mask)=>Dome+16*(PeatWorksRelief.Pattern(x,y)%3)+mask;
        internal static int SummitTree(int x,int y,bool rim)=>WindTree+6*((rim?4:0)+PeatWorksRelief.Pattern(x,y)%4);

        private sealed partial class Painter
        {
            void DrawSummit()
            {
                int[] rock=dusk ? new[]{0x211c30,0x362d45,0x52415d,0x73576d,0x85697c,0xa88090,0xcba3a4}
                                : new[]{0x442732,0x623842,0x8b4c4a,0xa96456,0xc1836d,0xd49a7c,0xf2c093};
                int[] leaf=dusk ? new[]{0x151a29,0x202934,0x274041,0x37534d,0x587355,0x8e9855,0xb8b96b}
                                : new[]{0x302129,0x394024,0x485526,0x68752c,0x91a341,0xc5c357,0xedd574};
                for(int i=0;i<64;i++)
                {
                    bool rim=i>=32;
                    Start(WoodEnd+i,18000+i);
                    int baseColor=dusk?(rim?0x39394e:0x4c405a):(rim?0x90675d:0xaf7d71);
                    int shade=dusk?(rim?0x36344a:0x42394f):(rim?0x835d57:0xa37168);
                    int light=dusk?(rim?0x494058:0x554660):(rim?0x9b7060:0xb98573);
                    Rect(0,0,16,24,baseColor);
                    for(int k=0;k<28;k++)
                    {
                        int x=N(16),y=N(24);
                        Span(x,y,k%8==0?4:1,N(3)==0?shade:light);
                    }
                    if(i%7==0)
                    {
                        int x=3+N(8),y=4+N(13);
                        for(int k=0;k<6;k++)
                        {
                            int u=x-3+N(9),v=y-4+N(8);
                            Span(u,v,3,rock[2]);Span(u,v-1,2,rock[4]);Dot(u,v-2,rock[6]);
                        }
                    }
                    if(i%9==2 || rim && i%3==0)
                    {
                        int x=4+N(7),y=9+N(11);
                        for(int k=0;k<14;k++)
                        {
                            int u=x-4+N(10),v=y-3+N(6);
                            bladeRoot=v;
                            Dot(u,v,leaf[2]);Dot(u,v-1,leaf[3+N(3)]);
                            bladeRoot=-1;
                        }
                    }
                }
                for(int k=0;k<48;k++)
                {
                    Start(Dome+k,18300+k);
                    int mask=k%16;
                    for(int x=0;x<16;x++)
                    {
                        int edge=Math.Min((mask&8)>0?x:16,(mask&2)>0?15-x:16);
                        int bend=edge switch {0=>6,1=>3,2=>2,3 or 4=>1,_=>0};
                        int lip=(mask&4)==0?24:13-bend,back=(mask&1)==0?0:1+bend;
                        for(int y=0;y<24;y++)
                        {
                            int c=rock[4];
                            if(y<back)c=rock[2];
                            else if(y==back && back>0 || y==lip)c=rock[6];
                            else if(y>lip)
                            {
                                int d=y-lip;
                                c=d>=9 || edge==0 ? rock[0] : rock[d%4==0?1:d%4==1?3:2];
                                if(x==4+k/16*4 && d>3)c=rock[1];
                            }
                            else if(edge==0)c=rock[2];
                            else if(edge==1 || y%9==x/6 && N(4)!=0)c=rock[5];
                            else if(N(24)==0)c=rock[N(3)==0?3:5];
                            Dot(x,y,c);
                        }
                    }
                    if(k%4==0)
                        for(int j=0;j<6;j++)Span(4+N(7),4+N(6),2,rock[3+N(4)]);
                }
                for(int i=0;i<8;i++)
                {
                    Start(SkyHeath+i,18500+i);
                    Shadow();
                    GorgeFern(5,20,leaf,4+N(5));
                    GorgeFern(10,21,leaf,6+N(4));
                    for(int j=0;j<3;j++)
                    {
                        int u=3+N(10),v=10+N(7);
                        Dot(u,v,i<4?0xe78648:leaf[5]);
                        Dot(u+1,v-1,leaf[6]);
                    }
                    Start(WindTree+i*6,18600+i,3,2);
                    int lean=i%2==0?1:-1;
                    int centre=24+lean*(i%4+1);
                    Span(17,46,14,0x1f1920,143);
                    for(int j=0;j<4;j++)
                    {
                        int x=18+4*j;
                        Stroke(24,39,x,45,rock[0],2);
                        Stroke(24,39,x,44,rock[3]);
                    }
                    Stroke(24,43,centre,26,rock[0],4);
                    Stroke(24,43,centre,26,rock[3],2);
                    Stroke(23,42,centre-1,27,rock[5]);
                    for(int j=0;j<3;j++)
                    {
                        int x=centre+(j-1)*(i<4?6:9);
                        int y=24+(j==1?-6:N(6));
                        Stroke(centre,34,x,y,rock[0],2);
                        Stroke(centre,33,x,y-1,rock[3]);
                        int radius=6+(i<4?0:2)+N(3);
                        for(int v=-radius;v<=radius;v++)
                        for(int u=-radius;u<=radius;u++)
                        {
                            int d=u*u+v*v+N(11);
                            if(d>radius*radius)continue;
                            int tone=d>(radius-1)*(radius-1)?0:Math.Clamp(3-(v+u/2)/3+N(3)-1,1,5);
                            Dot(x+u,y+v,leaf[tone]);
                            if(tone==5 && N(5)==0)Dot(x+u,y+v-1,leaf[6]);
                        }
                    }
                }
                for(int i=0;i<4;i++)
                {
                    Start(Cup+i,18700+i);
                    Shadow();
                    for(int j=0;j<9;j++)
                    {
                        int x=1+N(14),y=4+N(9)+(Math.Abs(x-8)<3?0:3);
                        Stroke(8,20,x,y,leaf[0],2);Stroke(8,19,x,y,leaf[4+j%3]);
                    }
                    for(int y=0;y<7;y++)
                    {
                        int a=y/2;
                        Span(2+a,14+y,12-2*a,leaf[0]);Span(3+a,14+y,10-2*a,leaf[2+y%2]);
                        Dot(4+a,14+y,leaf[4]);
                    }
                    Span(3,13,10,leaf[6]);Span(4,14,8,0x284051);
                    Span(5,14,6,dusk?0x5285a1:0x56bbcf);Span(6,14,2,0xd2ffff);
                    Dot(11,7,0xe8763c);Dot(11,6,0xffdf6a);
                }
                // Courses share a baseline across adjacent blocks. Damage
                // opens the mortar and removes pieces of the cap in stages.
                for(int damage=0;damage<=6;damage++)
                {
                    Start(Windbreak+damage,18800+damage);
                    if(damage<6)Rect(0,20,16,4,rock[1]);
                    else Span(0,1,16,rock[0],95);
                    for(int x=0;x<16;x++)
                    {
                        int height=damage==6?1:damage<3?20:20-Math.Max(0,damage*3-7-Math.Abs(x-6)/2);
                        for(int y=2;y<=height;y++)
                        {
                            int course=(y-2)/5;
                            int t=(x+course*4)%8;
                            int c=(y-2)%5==0||t==0?1:(y-2)%5==4?5:t==1?4:3;
                            if(y>=17)c=y==17?1:y==18?6:(x%8==0)?3:5;
                            if(damage>0 && x==6+y/4%2-y%3 && y>=19-3*damage)c=0;
                            if(damage>=2 && y==14-x/2 && x<9)c=1;
                            Dot(x,23-y,rock[c]);
                        }
                    }
                    for(int n=0;n<damage*2;n++)
                    {
                        int a=N(14),b=N(damage==6?8:4);
                        Span(a,23-b,3,rock[1]);Span(a,22-b,2,rock[5]);
                    }
                }
                for(int k=0;k<144;k++)
                {
                    Start(CloudBasin+k,19000+k);
                    int mask=k%16, band=k/16;
                    bool oil=band>=6,peat=band>=3 && !oil;
                    int shallow=oil?0x4c3747:peat?0x557670:0x629ca4;
                    int deep=oil?0x261d32:peat?0x2b4a50:0x365577;
                    Rect(0,0,16,24,dusk?0x473b51:0xa07162);
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        int dx=Math.Min((mask&8)>0?20:x,(mask&2)>0?20:15-x);
                        int dy=Math.Min((mask&1)>0?20:y,(mask&4)>0?20:23-y);
                        int d=Math.Min(dx,dy);
                        if(dx+dy<3)continue;
                        int c=d==0 ? rock[2] : d==1 ? (oil?0x6a4951:peat?0x799039:0xd3b698)
                            : band%3==2 ? rock[N(3)==0?1:2] : d==2 || band%3==1 ? shallow : deep;
                        if(d>2 && band%3!=2 && N(45)==0)c=oil?0x9780a1:peat?0x78a381:0xa4d4dd;
                        Dot(x,y,c);
                    }
                    if(band%3!=2)
                    {
                        Span(5,10,5,shallow);Span(7,11,3,oil?0xb499a8:0xb6d6cc);
                    }
                }
            }
        }
    }
}
