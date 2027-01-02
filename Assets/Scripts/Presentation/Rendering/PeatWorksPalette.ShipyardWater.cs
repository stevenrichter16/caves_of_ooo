using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            int Tea(int i)
            {
                if(dusk)return i switch
                { 0=>0x080f1d,1=>0x091421,2=>0x0c1927,3=>0x102132,4=>0x172f40,5=>0x214454,6=>0x477585,_=>0x9ebac1 };
                return i switch
                { 0=>0x101515,1=>0x101c1c,2=>0x112523,3=>0x142f2c,4=>0x1a3a33,5=>0x305049,6=>0x607665,_=>0xbab782 };
            }

            void BrownWater(int banks,int look)
            {
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int d=Math.Min((banks&1)!=0?y:99,(banks&4)!=0?H-1-y:99);
                    int side=Math.Min((banks&8)!=0?x:99,(banks&2)!=0?W-1-x:99);
                    int shore=Math.Min(d,side);
                    int dark=(banks&1)!=0?Math.Max(0,12-y):0;
                    int depth=shore<2?1:shore<5 || dark>1?2:3;
                    int c=Stipple(Tea(depth),Tea(depth+1),N(6));
                    if(shore==0 && N(11)<9)c=Tea(4);
                    if(shore==1 && N(9)==0)c=Tea(5);
                    Dot(x,y,c);
                }
                for(int i=0;i<12;i++)
                {
                    int x=N(15),y=N(23);
                    int z=i%5==0?5:i%2==1?4:2;
                    if((banks&1)!=0 && y<6)z=2;
                    Span(x,y,1+N(6),Tea(z));
                }
                if(banks==0)return;
                for(int j=0;j<13;j++)
                {
                    int x=N(W),y=N(H);
                    if((banks&1)!=0 && y<4 || (banks&2)!=0 && x>=14 ||
                       (banks&4)!=0 && y>=21 || (banks&8)!=0 && x<=2)
                        Span(x,y,1+N(3),Wattle(2+N(2)));
                }
                // A drift catches against one edge. Keep its wet glints
                // horizontal, even beside a vertical bank. The dry mask only
                // describes unambiguous banks currently disclosed to sight.
                if((banks&1)!=0)
                {
                    for(int i=0;i<22;i++)
                    {
                        int y=N(4),x=N(16);
                        Span(x,y,1+N(5),y==0?YardLoam(1):Tea(i%5==0?3:1));
                    }
                    if(look!=2)
                    {
                        int offset=look==0?1:look==1?-4:6;
                        for(int j=0;j<18;j++)
                        {
                            int v=N(6);
                            int x=offset+N(11)-v/2;
                            int c=j%5==0?Wattle(3):Wattle(1+N(2));
                            Span(x,2+v/2,1+N(4),c);
                            if(j%6==2)Span(x+1,5+v,2,Tea(5));
                            if(j%5==1)Dot(x+1,2+v/2,Wattle(4));
                        }
                    }
                    Span(look*3,6,4,Tea(4));Span(look*3+3,9,4,Tea(4));
                }
                if((banks&4)!=0)
                {
                    for(int j=0;j<6;j++)
                    {
                        int x=N(14),y=21+N(3);
                        Span(x,y,1+N(4),j==2?Tea(5):Tea(2));
                    }
                }
                if((banks&8)!=0)Swash(0,1,look);
                if((banks&2)!=0)Swash(15,-1,look==1?3:look==3?1:look);
            }

            void Swash(int start,int dir,int look)
            {
                int root=look==0?4:look==1?16:look==2?10:20;
                for(int y=0;y<24;y++)
                {
                    int clump=Math.Max(0,7-Math.Abs(y-root));
                    int v=(clump+N(6))/3;
                    for(int i=0;i<v;i++)
                    {
                        int c=i==0?(clump>1?Wattle(2):YardLoam(2)):Tea(1);
                        if(clump>4 && N(4)==0)c=Wattle(3);
                        Dot(start+dir*i,y,c);
                    }
                    if(v>1 && y%2==0)
                    {
                        int x=start+dir*(v+N(2));
                        int length=1+N(v+1);
                        Span(dir>0?x:x-length+1,y,length,Tea(3+N(2)));
                    }
                }
                if(look==2)return;
                for(int j=0;j<3+look;j++)
                {
                    int y=root+N(9)-4,x=start+dir*N(4);
                    Dot(x,y,Wattle(3+N(2)));
                    Dot(x-dir,y+1,Wattle(1));
                    if(j==1)Span(x+dir,y+2,2,Tea(6));
                }
            }

            void RedPeat(int mask,int pattern)
            {
                int l=(mask&8)==0?1:0,r=(mask&2)==0?1:0;
                int w=W-l-r;
                Rect(0,0,W,H,YardLoam(0));
                Rect(l,1,w,21,YardLoam(2));
                for(int i=0;i<15;i++)
                {
                    int x=N(15),y=7+N(15);
                    Span(x,y,3+N(9),YardLoam(1+(N(2))));
                }
                for(int y=6;y<20;y+=6)
                {
                    int x=(y>10?3:7)+pattern*3;
                    int baseShade=dusk?0x482e32:0x733721;
                    Span(l,y,w,YardLoam(0));
                    Span(l,y+1,w,baseShade);
                    Span(x,y+1,5,dusk?0x64473d:0x9d4826);
                    Span(x-2,y+2,4,baseShade);
                    Span(x+5,y+1,1,YardLoam(1));
                    Stroke(x-5,y+2,x-4,y+6,YardLoam(1));
                }
                for(int x=l;x<W-r;x++)
                {
                    int top=2+N(2),deep=5+N(3);
                    for(int y=1;y<=deep;y++)
                        Dot(x,y,Wattle(y<top?4:y<deep-1?2:1));
                    Dot(x,1+N(2),Wattle(3+N(3)));
                }
                for(int i=0;i<3;i++)
                {
                    int u=1+N(13),len=i==0?9:2+N(6);
                    Stroke(u,3,u,5+len,Wattle(1),2);
                    Stroke(u,3,u,3+len,Wattle(3));
                    Dot(u,5,Wattle(5));
                }
                for(int i=0;i<3;i++)
                {
                    int x=N(14),y=18+N(4);
                    Span(x,y,1+N(4),YardLoam(0));
                }
                Span(1,23,14,Tea(1));Span(2,22,3,Tea(4));
            }

            void HewnWalk(int joins,int variety)
            {
                // Lay wide offcuts flush in the mud. Stagger the joints,
                // omit rails and let daylight catch an occasional split end.
                bool left=(joins&8)!=0,right=(joins&2)!=0;
                int top=(joins&1)==0?2:0,foot=(joins&4)==0?22:24;
                int dark=dusk?0x1c1d29:0x35251e;
                int lit=dusk?0x856857:0xc78f55;
                int tan=dusk?0x694e44:0xa06a3b;
                int brown=dusk?0x493a3c:0x73452a;
                for(int y=top;y<foot;)
                {
                    int len=foot-y<10?foot-y:5+N(4);
                    int x0=left?0:N(4),x1=right?16:16-N(4);
                    if(variety%4==1 && y>top){x0=0;x1=16;}
                    int k=N(6);
                    int tone=Stipple(tan,k>2?brown:lit,5+N(11));
                    int split=N(4)==0?1:0;
                    Span(x0,y,x1-x0,dark);
                    for(int j=1;j<len;j++)
                    {
                        int x=x0+(j==len-1 && !left?1:0);
                        int z=x1-(!right && j<3?split:0);
                        Span(x,y+j,z-x,j==1?lit:j==len-1?brown:tone);
                        if(j>1 && j<len-1 && N(4)>0)
                        {
                            int a=x+1+N(5);
                            Span(a,y+j,Math.Min(z-a,3+N(6)),Stipple(tone,k<3?lit:brown,10));
                        }
                    }
                    if(len>=5)
                    {
                        if(!left)Dot(3,y+2,dark);
                        if(!right)Dot(13,y+len-3,dark);
                        if(k%2==0)Span(x0+1,y+1,2,dusk?0x93806d:0xe2af75);
                        if((variety&3)==1)Span(x1-4,y+3,4,brown);
                    }
                    y+=len;
                }
                if(top>0 || foot<24)
                {
                    int y=top>0?0:20;
                    for(int x=0;x<=12;x+=12)
                    {
                        Rect(x,y,4,4,dark);
                        Span(x,y+1,4,lit);Span(x+1,y,2,brown);Dot(x+2,y+2,tan);
                    }
                }
                if(!left && !right && variety%3==2)
                {
                    Span(0,13,3,YardLoam(4));Dot(3,12,YardLoam(5));
                    Dot(14,18,YardLoam(3));Span(13,17,2,YardLoam(5));
                }
            }

            void SawnBank(int side)
            {
                // Continuous cut with three sediment layers. The dark lower
                // edge always meets its own tile, regardless of the water.
                Rect(0,0,16*W,H,YardLoam(0));
                for(int x=0;x<16*W;x++)
                {
                    int arc=(int)(Math.Sin(.058*x+side*2)+.83*Math.Sin(.107*x+side));
                    int lip=4+arc+N(2);
                    for(int y=1;y<21;y++)
                    {
                        int n=y-arc;
                        int c=YardLoam(n<12?2:1);
                        if(n is 10 or 14 or 18)c=YardLoam(0);
                        if(n==9 || n==13 && x%73<48 || n==17 && x%41<17)
                            c=dusk?0x533438:0x8f4226;
                        if(n==8 && x%39<18)c=dusk?0x704844:0xae5932;
                        if(N(11)==1)c=YardLoam(1);
                        if(y<=lip)c=Wattle(y<2?3+N(2):1+N(3));
                        Dot(x,y,c);
                    }
                    Dot(x,0,Wattle(2+N(3)));
                    if(N(4)==1)Dot(x,21,Tea(4));
                }
                for(int j=0;j<31;j++)
                {
                    int x=N(16*W),y=N(13)+6;
                    Span(x,y,3+N(11),YardLoam(1));
                    if(N(4)==0)Stroke(x,y,x-2,y+7,YardLoam(0));
                }
                for(int j=0;j<13;j++)
                {
                    int x=N(16*W),h=N(10)+2;
                    for(int i=0;i<3+N(6);i++)
                    {
                        int u=x+N(12),v=3+N(h);
                        Rect(u,2,2,v,Wattle(1));
                        Stroke(u,2,u,1+v,Wattle(2+N(2)));
                        Dot(u,2,Wattle(4+N(2)));
                        if(N(6)==0)Dot(u,2+v,Wattle(4));
                    }
                }
                for(int j=0;j<6;j++)
                {
                    int x=N(16*W);
                    Span(x,0,5,Wattle(4));Dot(x+2,1,Wattle(5));Dot(x+4,0,Wattle(6));
                }
            }

            void CutRushes(int plant,int phase)
            {
                Shadow();
                for(int j=0;j<10;j++)
                {
                    int sx=2+N(12),h=5+N(11),root=21-j%3;
                    int w=(phase+plant+(j%3==1?1:0))&3;
                    int gust=w==1?1:w==3?-1:0;
                    int tip=sx+(sx>8?2:-1)+gust;
                    Stroke(sx-1,root,tip-1,root-h,Wattle(0),2);
                    Stroke(sx,root,tip,root-h,Wattle(j<4?2:3));
                    Stroke((tip+sx)/2,root-h/2,tip,root-h,Wattle(3+j%2));
                    if(j%4==0)
                    {
                        Rect(tip-1,root-h-3,2,4,Wattle(1));
                        Span(tip-1,root-h-2,2,Wattle(5));
                        Dot(tip-1,root-h-3,Wattle(6));
                    }
                }
                Span(1,21,14,Wattle(1));Span(4,20,5,Wattle(3));
            }
        }
    }
}
