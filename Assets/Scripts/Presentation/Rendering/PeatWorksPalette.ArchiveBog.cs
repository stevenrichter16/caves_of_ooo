using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DigCommons()
            {
                Start(Archive.Flats,33789,Archive.Breadth,Archive.Tall);
                DigGround(Archive.Breadth*W,Archive.Tall*H,true);
                for(int i=0;i<48;i++)
                {
                    Start(Archive.Street+i,19722+i);
                    DigGround(W,H,false);
                    WalkedLoam(i&15);
                }
                for(int i=0;i<64;i++)
                {
                    Start(Archive.Pool+i,18069+i);
                    BlackMirror(i&15,i>>4);
                }
                for(int i=0;i<32;i++)
                {
                    Start(Archive.Sedge+i,17307+i/4);
                    CutRushes(i/4,i%4);
                    if(i/4%3!=1)
                    {
                        int v=i/4%2==0?3:6,x=6+(i%4==1?1:i%4==3?-1:0);
                        Stroke(7,16,x,v,Wattle(4));
                        Rect(x-1,v,2,3,Flax(6));Span(x-1,v,2,Flax(8));
                    }
                    Start(Archive.Board+i,16437+i);
                    PegWalk(i&15,i>>4);
                    Start(Archive.Edge+i,10985+i);
                    Breach(i&15,1);
                }
                for(int i=0;i<16;i++)
                {
                    Start(Archive.CanalDeck+i,15843+i);
                    PegWalk(5,i);
                }
                CutYard();
                CutEnds();
                BogDeck();
                RaisedSnags();
                Start(Archive.Weathered,14253,16);
                Breach(10,16);
            }

            int BogFelt(int tone)
            {
                if(dusk)return tone switch
                {
                    0=>0x0a1017,1=>0x111820,2=>0x182329,3=>0x1d272c,4=>0x233038,
                    5=>0x2c3940,6=>0x324047,7=>0x38464b,8=>0x45565a,_=>0x698388
                };
                return tone switch
                {
                    0=>0x111518,1=>0x1f2320,2=>0x282d24,3=>0x303526,4=>0x383b2a,
                    5=>0x434732,6=>0x494d39,7=>0x575937,8=>0x626841,_=>0x8f8f53
                };
            }

            void DigGround(int width,int height,bool tuft)
            {
                // A whole strip of compressed wet felt rather than a grid
                // of tuft centres. Dry flowerheads cluster on raised seams.
                int ground=BogFelt(4);
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                    Dot(x,y,Stipple(ground,BogFelt(N(3)==0?3:5),N(13)));
                int area=width*height;
                for(int i=0;i<area/52;i++)
                {
                    int x=N(width),y=N(height),v=N(4),k=v==1?2:v==2?6:4;
                    int spot=Stipple(ground,BogFelt(k),10+N(7)),length=4+N(14);
                    for(int j=0;j<2+v;j++)Span(x+N(4),y-j,2+N(length),spot);
                }
                for(int i=0;i<area/77;i++)
                {
                    int x=N(width),y=N(height),k=2+N(5);
                    Span(x,y,1+N(3),BogFelt(k));
                    if(k==5)Dot(x,y-1,BogFelt(7));
                }
                if(!tuft)return;
                int sky=dusk?0x445968:0x5d6b63;
                for(int i=0;i<13;i++)
                {
                    int x=N(width-37),y=11+N(height-22);
                    for(int j=0;j<15;j++)
                    {
                        int dx=N(21),dy=N(11)-6;
                        int u=x+dx+dy/2,v=y+dy;
                        Span(u,v,1+N(12),j%5==0?Stipple(BogFelt(5),sky,14):BogFelt(2+N(2)));
                    }
                }
                for(int i=0;i<25;i++)
                {
                    int x=15+N(width-30),y=14+N(height-16);
                    for(int j=0;j<6;j++)
                    {
                        int u=x+N(21)-10,v=y-N(6);
                        Span(u-6,v+1,10,BogFelt(3));Span(u-3,v,6,BogFelt(2));
                        bladeRoot=v;
                        for(int n=-1;n<=1;n++)
                        {
                            int dx=2*n+N(2),h=2+N(5);
                            Stroke(u,v-1,u+dx,v-h,BogFelt(5+N(2)));
                            Dot(u+dx,v-h,BogFelt(7+N(2)));
                            if(i%2==0 && j%2==0 && h>=4)
                            {
                                Stroke(u,v,u+dx,v-h-3,BogFelt(8));
                                Dot(u+dx,v-h-4,Flax(7));Span(u+dx,v-h-3,2,Flax(5));
                            }
                        }
                        bladeRoot=-1;
                    }
                }
            }

            void WalkedLoam(int mask)
            {
                int soil=dusk?0x3b3638:0x684f38;
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int inner=Math.Min((mask&1)==0?y:99,(mask&4)==0?23-y:99);
                    inner=Math.Min(inner,Math.Min((mask&8)==0?x:99,(mask&2)==0?15-x:99));
                    int weight=inner+N(4);
                    if(weight<3)continue;
                    int v=Stipple(soil,Flax(5),N(3));
                    int color=Stipple(BogFelt(4),v,Math.Min(17,2*weight));
                    Dot(x,y,color);
                }
                for(int i=0;i<8;i++)
                {
                    int u=3+N(9),v=6+N(13);
                    Span(u,v,1+N(4),Stipple(soil,BogFelt(4),N(16)));
                }
                if(N(7)==1)
                {
                    Span(4,14,7,Stipple(soil,BogFelt(2),12));
                    Span(6,13,6,Stipple(soil,Tea(6),11));
                }
            }

            void BlackMirror(int banks,int n)
            {
                // The light above the long cuts reflects in ink blue. The
                // sharp edge is always a real, currently disclosed shoreline.
                int high=dusk?0x28465c:0x3f655f,low=dusk?0x102135:0x123231;
                int dark=dusk?0x080f1d:0x0a1c21;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int a=(banks&1)!=0?y:24,b=(banks&4)!=0?23-y:24;
                    int u=(banks&8)!=0?x:24,v=(banks&2)!=0?15-x:24;
                    int depth=Math.Min(Math.Min(a,b),Math.Min(u,v));
                    int edge=Math.Max(0,6-depth*2);
                    int candle=Math.Max(0,11-a);
                    int m=Stipple(low,dark,edge*2+candle);
                    Dot(x,y,Stipple(m,high,N(4)));
                }
                for(int i=0;i<8;i++)
                {
                    int x=N(W),y=N(H);
                    if((banks&1)!=0 && y<6)continue;
                    Span(x,y,1+N(6),i==6 && n==0?high:Stipple(low,i%2==0?high:dark,7));
                }
                if(banks==0)return;
                for(int i=0;i<18;i++)
                {
                    int x=N(16),y=N(24);
                    int u=(banks&8)!=0?x:24,v=(banks&2)!=0?15-x:24;
                    if((banks&1)!=0 && y<4 || (banks&4)!=0 && y>21 || u<2 || v<2)
                    {
                        Span(x,y,1+N(4),i%3==0?BogFelt(4+N(4)):BogFelt(1));
                        if(y<4)Span(x-1,y+1,2,high);
                    }
                }
                if((banks&1)==0)return;
                Span(0,0,16,BogFelt(1));
                for(int i=0;i<5;i++)Span(N(16),N(3),2+N(5),BogFelt(2+N(3)));
                if(n==1)Span(5,5,9,high);
            }

            void PegWalk(int joins,int n)
            {
                // Iron fishplates bind the planks on the two exposed sides.
                // A real join omits the plate and admits uninterrupted grain.
                bool along=(joins&5)==0;
                int run=along?24:16,depth=along?16:24;
                void Put(int x,int y,int c)
                {
                    if(along)Dot(y,x,c);
                    else Dot(x,y,c);
                }
                bool near=(joins&(along?1:8))==0,far=(joins&(along?4:2))==0;
                int a=(joins&(along?8:1))==0?1:0,b=depth-((joins&(along?2:4))==0?1:0);
                for(int y=a;y<b;)
                {
                    int h=b-y<9?b-y:4+N(4);
                    int mid=Stipple(Flax(4),N(3)==0?Flax(2):Flax(6),N(10));
                    for(int x=0;x<run;x++)
                    for(int i=0;i<h;i++)
                    {
                        int c=Stipple(mid,Flax(2),N(4));
                        if(i==h-1)c=Flax(1);
                        if(i==0)c=Stipple(mid,Flax(7),11);
                        if(near && x==0 || far && x==run-1)c=Flax(0);
                        Put(x,y+i,c);
                    }
                    if(h>3)
                    {
                        int l=N(8);
                        for(int i=l;i<l+6;i++)Put(i,y+2,Stipple(mid,Flax(2),7));
                        if(near)Put(2,y+2,Flax(1));
                        if(far)Put(run-3,y+2,Flax(1));
                    }
                    y+=h;
                }
                if(n%4==0 || a!=0 || b!=depth)
                    for(int k=0;k<2;k++)
                    {
                        if(k==0?!near:!far)continue;
                        int u=k==0?0:run-3,v=a!=0?a:b-5;
                        for(int i=0;i<5;i++)for(int j=0;j<3;j++)
                            Put(u+j,v+i,i==1 && j==1?Flax(7):i==0?Tea(6):j==0?Tea(3):Tea(1));
                    }
            }

            void Breach(int mask,int count)
            {
                int l=(mask&8)==0?1:0,r=(mask&2)==0?16*count-1:16*count;
                Rect(0,0,count*W,H,BogFelt(0));
                int clay=dusk?0x5c3936:0x915127;
                for(int x=l;x<r;x++)
                {
                    int seam=14+(int)(1.4*Math.Sin(x*.043)+.9*Math.Sin(x*.127));
                    for(int y=4;y<22;y++)
                    {
                        int tone=y<6?1:y==seam || y==seam+1?4:y==seam-1 || y%6==0?0:2;
                        int c=tone==4?Stipple(clay,Flax(1),N(11)):Stipple(BogFelt(tone),Flax(tone),N(10));
                        Dot(x,y,c);
                    }
                }
                for(int i=0;i<15*count;i++)
                {
                    int x=l+N(r-l),y=6+N(15);
                    Span(x,y,1+N(7),i%5==0?Flax(2):BogFelt(1));
                }
                int drop=0;
                for(int x=l;x<r;x++)
                {
                    int len=2+(int)(2.3+1.8*Math.Cos(x*.23))+N(2);
                    if(N(14)==0)drop=5+N(7);
                    for(int y=0;y<len+drop;y++)
                        Dot(x,y,y==0?BogFelt(2):y==1?BogFelt(8+N(2)):y==2?BogFelt(7):BogFelt(3+N(4)));
                    drop=Math.Max(0,drop-4);
                    if(drop>0)Dot(x,len+drop/2,BogFelt(8));
                    if(N(5)==0)Dot(x,len-1,BogFelt(9));
                    if(N(9)==0)Span(x,22,2,Tea(4));
                }
            }
        }
    }
}
