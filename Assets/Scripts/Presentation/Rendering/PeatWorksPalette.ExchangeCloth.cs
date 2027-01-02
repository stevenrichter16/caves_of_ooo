using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // Apricot, indigo and undyed sailcloth under one sun.
            int Glaze(int dye,int light)
            {
                int value=Math.Clamp(light,0,7);
                int c=dye switch
                {
                    0=>value switch
                    {
                        0=>0x361a1d,1=>0x5c251b,2=>0x823c1a,3=>0xa9511d,
                        4=>0xcb722a,5=>0xe89c3f,6=>0xf7c66c,_=>0xffe0a2
                    },
                    1=>value switch
                    {
                        0=>0x120f1f,1=>0x20192c,2=>0x30223b,3=>0x3b3458,
                        4=>0x484574,5=>0x5f5a90,6=>0x8176aa,_=>0xbcb2cb
                    },
                    2=>value switch
                    {
                        0=>0x261323,1=>0x472435,2=>0x69403b,3=>0x92594a,
                        4=>0xb17c5d,5=>0xd7a66d,6=>0xeacc8d,_=>0xffe6b7
                    },
                    _=>value switch
                    {
                        0=>0x28121b,1=>0x46202a,2=>0x67282a,3=>0x933e2b,
                        4=>0xad512d,5=>0xc8693a,6=>0xe29353,_=>0xf8b273
                    }
                };
                if(!dusk)return c;
                int r=((c>>16)&255)*53/100;
                int g=((c>>8)&255)*55/100;
                int b=(c&255)*78/100+9;
                return (r<<16)|(g<<8)|b;
            }

            void CanvasQuarter()
            {
                for(int dye=0;dye<4;dye++)
                for(int slice=0;slice<8;slice++)
                {
                    for(int beat=0;beat<3;beat++)
                    {
                        Start(XFold+24*dye+slice*3+beat,22127+8*dye+slice);
                        ExchangeFold(dye,slice,beat);
                    }
                    Start(XSide+8*dye+slice,22234+8*dye+slice);
                    SailclothEdge(dye,slice);
                    Start(XPost+8*dye+slice,22342+8*dye+slice);
                    MarketUpright(dye,slice);
                }
            }

            void RugsOfExchange()
            {
                // The covered stall and the two sleeping pads have different
                // orientations. Set the weave out once over each footprint.
                Loom(0,0,16,3,1);
                Loom(48,1,8,4,1);
                Loom(80,2,10,3,3);
                Loom(110,3,8,2,0);

                void Loom(int offset,int role,int cols,int rows,int ground)
                {
                    Start(XRunner+offset,22627+offset,cols,rows);
                    int width=cols*W,height=rows*H;
                    int end=role==0?4:8;
                    Rect(0,0,width,height,Tread(role==3?3:2));
                    for(int x=end;x<width-end;x++)
                    for(int y=4;y<height-5;y++)
                    {
                        int u=x-end,v=y-4;
                        int a=Math.Min(x,width-1-x)-end,b=Math.Min(y,height-2-y)-4;
                        int edge=Math.Min(a,b);
                        int thread=3+(N(17)==0?1:0);
                        int tint=ground;
                        if(edge<1 || edge==2 || edge==8)thread=1;
                        else if(edge==1 || edge==3 || edge==7)
                        {
                            thread=4;tint=0;
                        }
                        else if(edge<7)
                        {
                            int pick=(a>b?u:v)%7;
                            if(pick==0 || pick==edge-3 || pick==10-edge)
                            {tint=2;thread=5;}
                            else thread=2;
                        }
                        else if(role==3)
                        {
                            if(a%3==1)tint=3;
                            if(b==10 || b==12)thread=2;
                        }
                        else if(role==1)
                        {
                            // Dark indigo sleeping mat. A pale half moon
                            // catches one corner of the circular weave.
                            int dx=x-width/2,dy=y-height/2;
                            int radius=dx*dx+dy*dy;
                            if(radius<770)
                            {
                                thread=2;
                                if(radius>654 && radius<733){tint=3;thread=4;}
                                if(radius>517 && radius<593){tint=0;thread=4;}
                                if(radius<303 && (dx-6)*(dx-6)+(dy+3)*(dy+3)>205)
                                {tint=2;thread=5;}
                            }
                            else if(Math.Abs(dx)%18==3 && Math.Abs(dy)%16==3)
                            {tint=2;thread=4;}
                        }
                        else if(role==2)
                        {
                            // Registry cloth. Two staggered sets of marks
                            // along the long edges with a gap for the clerk.
                            int dx=Math.Abs(x-width/2),dy=Math.Abs(y-height/2);
                            int tally=(dx+dy/2)%19;
                            if(dy>8 && (tally==2 || tally==5 || tally==8 || tally==11))
                            {tint=2;thread=4;}
                            if(dy==7){tint=0;thread=4;}
                            if(dx>50 && dx+dy<64){tint=1;thread=3;}
                            if(dx+2*dy==11 || dx+2*dy==15){tint=0;thread=5;}
                        }
                        else
                        {
                            const int repeat=38;
                            int diag=Math.Abs((Math.Abs(x-width/2)+repeat/2)%repeat-repeat/2);
                            int k=diag+Math.Abs(y-height/2);
                            if(k==repeat/2 || k==repeat/2-2 || k==6 || k==1)
                            {thread=3;tint=0;}
                            else if(k<5){thread=3;tint=3;}
                            else if(k==repeat/2+2)thread=2;
                        }
                        Dot(x,y,Glaze(tint,thread));
                    }
                    for(int x=end+2;x<width-end-2;x+=3)
                    {
                        int len=1+N(3);
                        Rect(x,4-len,1,len,Glaze(2,3));
                        Rect(x,height-5,1,len,Glaze(2,3));
                    }
                }
            }

            void ExchangeFold(int dye,int slice,int beat)
            {
                // Work from the selvedge and draw the two hanging skins
                // separately. Only the free triangle responds to the breeze.
                int back=dye==2?1:dye==0?1:dye==3?0:1;
                int fly=dye==0?0:dye==1?1:dye==2?2:0;
                Rect(0,0,16,23,Glaze(back,0));
                Span(0,1,16,wood[3]);Span(0,2,16,wood[1]);
                for(int x=0;x<16;x++)
                {
                    int u=slice*16+x;
                    int t=Math.Min(u,127-u);
                    int h=t<16?3+(t*9-t*t/4+4)/11:10;
                    int b=Math.Min(20,h+7+t/12);
                    int j=Math.Abs((u+4)%19-9);
                    int crease=j<2?0:j<4?1:j<6?2:3;
                    int tone=2+(u%33>23?1:0);
                    for(int y=h+1;y<=b;y++)
                    {
                        int v=y-h;
                        int value=v<3?1:Math.Min(5,crease+tone-1);
                        if(v>=6 && x%5==2 && N(3)==0)value++;
                        if(y==b)value=1;
                        Dot(x,y,Glaze(back,value));
                    }
                    int scallop=Math.Abs((u+1)%12-6);
                    if(dye<3 && t>4)
                    {
                        Dot(x,b-2,Glaze(dye==1?3:0,4));
                        if(scallop%3==0)Dot(x,b-3,Glaze(2,5));
                    }
                    Span(x,3,1,Glaze(fly,2));
                    int pulse=beat==1?37:beat==2?42:-40;
                    int flutter=Math.Abs(t-pulse)<6?1:0;
                    int roll=t<16?h:10+Math.Min(2,(t-16)/5);
                    int hem=roll+flutter;
                    for(int y=4;y<=hem;y++)
                    {
                        int f=hem-y;
                        int value=f==0?3:f==1?6:f<=3?5:f==4?3:4;
                        if(f>2 && y<6)value--;
                        if(t<6)value-=1;
                        if(y==4)value=3;
                        if(t>6 && t<27 && y==5+t/5)value++;
                        if(f==1 && N(6)!=0)value++;
                        if(dye==1 && f==1)value-=2;
                        Dot(x,y,Glaze(fly,value));
                    }
                    Dot(x,hem+1,Glaze(back,0));
                    if(dye==2 && x%8==0 && hem>=7)Dot(x,hem-2,Glaze(3,3));
                }
            }

            void SailclothEdge(int dye,int slice)
            {
                int n=slice&3,fly=dye==3?0:dye;
                for(int y=0;y<H;y++)
                {
                    int u=y+24*n;
                    int t=Math.Min(u,95-u);
                    int d=Math.Min(3,t/9);
                    int X(int x)=>slice<4?x:15-x;
                    for(int x=0;x<=13;x++)
                    {
                        int i=x-d;
                        int tone=i switch
                        {
                            0=>3,1=>6,2=>5,3=>4,4=>2,5=>3,6=>4,7=>3,8=>1,9=>2,_=>0
                        };
                        if(x==1 || x==2)Dot(X(x),y,wood[x==2?4:2]);
                        else if(x>=2 || d==0)Dot(X(x),y,Glaze(fly,tone));
                        if(t is 2 or 3 && x<11)Dot(X(x),y,Glaze(2,t==2?6:3));
                    }
                    if(d==3 && u%6==0)Dot(X(11),y,Glaze(0,4));
                }
            }

            void MarketUpright(int dye,int join)
            {
                int cloth=dye==3?0:dye;
                // Corners finish both seams. The end posts fall short of
                // open landings and leave the doorway its full width.
                bool left=join is 1 or 3 or 4 or 6;
                bool right=join is 0 or 2 or 4 or 5;
                bool below=join is 0 or 1;
                bool above=join is 2 or 3;
                int x=join==5?3:join==6?11:7;
                if(above || below)
                {
                    Rect(x-6,above?0:9,12,15,Glaze(cloth,1));
                    Rect(x-4,above?0:9,3,15,Glaze(cloth,4));
                }
                for(int u=0;u<W;u++)
                {
                    if((u<x && !left) || (u>=x && !right))continue;
                    int d=Math.Abs(u-x);
                    Rect(u,0,1,23,Glaze(cloth,0));
                    Dot(u,1,wood[3]);
                    Rect(u,2,1,15-d/2,Glaze(cloth,d<5?2:4));
                    Dot(u,5+d/2,Glaze(cloth,5));
                }
                Rect(x-4,3,9,20,Glaze(2,0));
                Rect(x-3,2,6,19,wood[1]);
                Rect(x-2,4,2,15,wood[3]);
                Rect(x-2,5,1,7,wood[5]);
                Span(x-3,20,6,wood[3]);Span(x-2,21,5,wood[1]);
                Rect(x-4,0,9,5,Glaze(2,0));
                Rect(x-3,1,7,3,wood[4]);Span(x-2,1,5,wood[6]);Span(x,3,4,wood[2]);
                Stroke(x-4,4,x+3,7,Glaze(2,3),2);
                Stroke(x-3,4,x+4,7,Glaze(2,6));
                Stroke(x+3,4,x-4,7,Glaze(2,6));
                Span(x-4,9,9,wood[0]);Span(x-4,10,8,Glaze(0,4));
                if(join is 5 or 6)
                {
                    Rect(x-2,12,5,7,Glaze(1,1));
                    Span(x-2,12,5,Glaze(0,5));
                    Span(x-1,18,3,Glaze(0,4));
                    Dot(x,15,Glaze(0,6));
                }
            }
        }
    }
}
