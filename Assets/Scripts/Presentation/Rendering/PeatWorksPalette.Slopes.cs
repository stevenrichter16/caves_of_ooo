using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        const int HeartwoodBase=GorgeEnd, Heart=HeartwoodBase+64;
        internal const int BoneVein=Heart+96, WoodFern=BoneVein+4, WoodCrown=WoodFern+4, WoodChunk=WoodCrown+4, WoodSalt=WoodChunk+1, WoodEnd=WoodSalt+8;
        internal static int WoodFloor(int x,int y,bool root)=>HeartwoodBase+(root?32:0)+PeatWorksRelief.Pattern(x,y);
        internal static int WoodRib(int x,int y,int mask,bool root)
            => Heart+(root?48:0)+16*(PeatWorksRelief.Pattern(x,y)%3)+mask;

        private sealed partial class Painter
        {
            void DrawWood()
            {
                int[] stone=dusk ? new[]{0x14152a,0x25223b,0x302942,0x3e344e,0x52425e,0x6e5873,0x8f7291,0xbda3b2}
                                 : new[]{0x372330,0x583340,0x70403c,0x864e43,0x965e4f,0xac7561,0xca9471,0xeab989};
                int[] leaves=dusk ? new[]{0x111927,0x203133,0x2c4843,0x49604b,0x728454,0xb3ad75}
                                  : new[]{0x32242a,0x434426,0x5f642c,0x81873b,0xb1ac4c,0xe2c264};
                Start(WoodChunk,16077);
                Shadow();
                for(int row=0;row<9;row++)
                {
                    int left=1+row/3,right=13-row/2;
                    Span(left,20-row,right-left,0x49303c);
                    if(row>0 && row<8)Span(left+1,20-row,right-left-2,row<4?0x9c8191:0xd4b8a1);
                    if(row>=2 && row<7)Dot(left+2,20-row,0xffefcb);
                }
                // The legacy single brine tile has no ground layer.
                // Keep the curved corners opaque all the way out to the rock.
                for(int k=0;k<8;k++)
                {
                    Start(WoodSalt+k,16082+k);
                    Rect(0,0,16,24,dusk?(k<4?0x53455e:0x46405c):(k<4?0xb1816e:0x976c60));
                    Basin(0,k%4,true);
                }
                for(int i=0;i<64;i++)
                {
                    Start(HeartwoodBase+i,16100+i);
                    bool root=i>=32;
                    int baseTone=dusk?(root?0x46405c:0x53455e):(root?0x976c60:0xb1816e);
                    int dark=dusk?(root?0x3e3853:0x4e4059):(root?0x90645a:0xa97a69);
                    int glint=dusk?(root?0x504760:0x615068):(root?0xa77565:0xbb8970);
                    Rect(0,0,16,24,baseTone);
                    for(int j=0;j<5;j++)
                    {
                        int x=N(15),y=N(22);
                        if(root)Rect(x,y,1,2+N(4),dark);
                        else Span(x,y,3+N(9),dark);
                        Span(x+1,y+1,1+N(4),glint);
                    }
                    for(int j=0;j<16;j++)Dot(N(16),N(24),N(2)==0?dark:glint);
                    if(i%7==0)
                    {
                        int x=4+N(7),y=5+N(13);
                        for(int k=0;k<4;k++)
                        {
                            int a=x-3+N(9),b=y-3+N(6);
                            Span(a,b,2+k/2,stone[3]); Span(a,b-1,1+k/2,stone[6]);
                            if(k==3)Dot(a,b-2,stone[7]);
                        }
                    }
                    if(i%8==3 || root && i%4==2)GorgeFern(5+N(6),7+N(15),leaves,3+N(3));
                }
                for(int i=0;i<96;i++)
                {
                    Start(Heart+i,16300+i);
                    int mask=i&15;
                    bool root=i>=48,back=(mask&1)!=0,front=(mask&4)!=0;
                    int knot=N(8)+4;
                    for(int x=0;x<16;x++)
                    {
                        int edge=Math.Min((mask&8)!=0?x:16,(mask&2)!=0?15-x:16);
                        int bevel=edge switch {0=>4,1=>2,2=>1,_=>0};
                        int ring=Math.Max(0,4-Math.Abs(knot-x));
                        int top=back?1+bevel:0,lip=front?13-bevel-ring/3:24;
                        for(int y=0;y<24;y++)
                        {
                            int k=root?x+((y/7+1)%3):y+ring/2;
                            int c=k%6==0 ? stone[4] : k%6==1 ? stone[6] : stone[5];
                            if(y<top)c=stone[3];
                            else if(back && y==top)c=stone[7];
                            else if(y==lip)c=stone[7];
                            else if(y>lip)
                            {
                                int band=(y-lip+(x>=knot && y>lip+3?1:0))%4;
                                c=y>21-bevel ? stone[0] : band==0 ? stone[1] : band==1 ? stone[4] : stone[2];
                                if(x==knot && y>lip+4)c=stone[1];
                            }
                            else if(edge==0)c=stone[2];
                            else if(edge==1)c=stone[6];
                            else if(N(40)==0)c=stone[6];
                            Dot(x,y,c);
                        }
                    }
                    if(front && (root || i%4==1))
                        for(int j=0;j<9;j++)Span(knot-3+N(6),12+N(root?6:3),1+N(3),leaves[1+N(4)]);
                }
                for(int i=0;i<4;i++)
                {
                    Start(WoodFern+i,16500+i);
                    Shadow();
                    GorgeFern(6,20,leaves,9+i);
                    GorgeFern(11,21,leaves,6);
                    if(i==2) { Dot(5,9,0xf69347);Dot(6,9,0xe8c670); }
                    Start(WoodCrown+i,16600+i);
                    Shadow();
                    Rect(6,9,4,13,stone[1]);Rect(7,11,1,10,stone[6]);
                    for(int y=0;y<17;y++)
                    for(int x=0;x<16;x++)
                    {
                        int a=x-8,b=y-8,d=a*a+b*b;
                        if(d+N(10)>62)continue;
                        int tone=d>49?0:b>4?1:Math.Max(1,Math.Min(5,3-(a+b)/6+N(3)-1));
                        Dot(x,y,leaves[tone]);
                    }
                    Start(BoneVein+i,16700+i);
                    Shadow();
                    // Pale facets climb from one shared, broken seam.
                    // Draw across the current scanline to retain the glint.
                    for(int k=0;k<6;k++)
                    {
                        int a=k/2;
                        Span(a,21-k,16-2*a,stone[1]);
                        Span(a+1,21-k,13-2*a,stone[k%2==0?4:3]);
                    }
                    for(int j=0;j<3;j++)
                    {
                        int x=1+j*4,h=(j==i%3?11:6)+N(4);
                        for(int k=0;k<h;k++)
                        {
                            int a=x+(j-1)*k/9;
                            int y=18-k+(j==1?1:0);
                            int w=k>=h-2?3:5;
                            Span(a,y,w,0x50384a);
                            Span(a+1,y,w-2,dusk?0x8892b9:0xcebec4);
                            Dot(a+1,y,dusk?0xc5d9e1:0xffedcd);
                            if(k==h-1)Dot(a+1,y-1,0xfff8d8);
                        }
                    }
                }
            }
        }
    }
}
