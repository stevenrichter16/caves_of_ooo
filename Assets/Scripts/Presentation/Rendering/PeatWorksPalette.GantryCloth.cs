using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            int Seal(int j) => dusk ? j switch
            {0=>0x211931,1=>0x391e39,2=>0x5e2a42,3=>0x983949,4=>0xbe5851,_=>0xe09366}
                : j switch
            {0=>0x301b27,1=>0x532536,2=>0x802e43,3=>0xb7443c,4=>0xd76642,_=>0xffaf68};

            void YardFrame(int mask,int kind)
            {
                bool roll=kind==3;
                int dark=roll?PostGlass(0):kind==1?Seal(0):wood[0];
                int shade=roll?PostGlass(1):kind==1?Seal(1):wood[1];
                int beam=roll?wood[2]:kind==1?Seal(2):wood[kind==2?3:2];
                int light=roll?wood[4]:kind==1?Seal(4):wood[kind==2?6:5];
                int plaster=roll?PostGlass(2):kind==2?wood[4]:Granite(5);
                int wash=roll?PostGlass(3):kind==2?wood[5]:Granite(6);
                Rect(0,0,16,24,dark);
                bool east=(mask&2)!=0, west=(mask&8)!=0;
                int left=west?0:2,w=16-left-(east?0:2);
                Rect(left,2,w,19,shade);
                Rect(left,6,w,12,plaster);
                Span(left,6,w,shade);Span(left,7,w,dark);
                Span(left,8,w,shade);Span(left,9,w,beam);
                Span(left,16,w,roll?plaster:Granite(4));
                Span(left,17,w,roll?shade:Granite(3));
                if(roll)
                {
                    for(int i=0;i<16;i+=5)
                    {
                        Rect(i,9,1,9,shade);
                        Rect(i+1,10,1,5,wash);
                    }
                    Span(0,17,16,PostGlass(4));
                }
                else if(kind==2)
                {
                    Rect(5,7,7,11,shade);Rect(6,9,5,8,dark);
                    for(int i=0;i<2;i++)
                    {
                        int x=i*4+5;
                        Rect(x,13,3,4,wood[3]);Span(x,13,3,wood[5]);Dot(x+1,12,Brass);
                    }
                }
                else
                {
                    for(int i=0;i<3;i++)
                        Span(2+N(9),10+N(5),1+N(3),N(3)==0?Granite(4):wash);
                }
                Span(left,18,w,dark);Span(left,19,w,beam);Span(left,20,w,shade);
                Span(left,22,w,shade);
                if(east||west)
                {
                    Rect(left,1,w,5,beam);Span(left,1,w,light);
                    Span(left,5,w,shade);Span(4,3,6,light);
                    if(roll)Span(0,6,16,PostGlass(4));
                }
                if(!east || !west || (mask&5)!=0)
                {
                    int x=east?1:west?9:5;
                    Rect(x-1,0,8,24,dark);
                    Rect(x,1,6,21,beam);Rect(x,1,1,19,light);Rect(x+4,1,2,21,shade);
                    int top=(mask&1)==0?1:5,foot=(mask&4)==0?20:18;
                    foreach(int h in new[]{top,foot})
                    {
                        Rect(x-1,h-1,8,4,dark);
                        Rect(x,h,6,2,beam);
                        Span(x,h,6,light);Dot(x+2,h,Brass);
                    }
                    if((mask&5)==5)
                    {
                        Span(x,0,6,beam);Span(x,23,6,beam);Dot(x,0,light);Dot(x,23,light);
                    }
                    if(roll)Stroke(x+1,9,x+4,6,Granite(6));
                }
                else
                {
                    Rect(0,1,2,19,shade);
                    Rect(0,2,1,16,beam);
                    Span(0,3,2,light);Dot(0,14,light);
                }
            }

            // One stamped bronze scale on a lake-red tablet. The ends of
            // the tablet sit above the jars. No gap below the scale.
            void AmberBeam(int part)
            {
                YardFrame(10,2);
                if(part is >=4 and <=6)
                {
                    int offset=(part-4)*16;
                    for(int x=0;x<16;x++)
                    {
                        int t=x+offset;
                        if(t<5||t>42)continue;
                        int d=Math.Min(t-5,42-t);
                        Rect(x,0,1,23,wood[0]);
                        Rect(x,1,1,20,d==0?wood[4]:d==1?wood[2]:Seal(1));
                        if(d<2)continue;
                        Rect(x,3,1,15,d<4?Seal(2):Seal(3));
                        Dot(x,1,wood[6]);Dot(x,19,wood[5]);
                        if(d==3){Dot(x,4,Brass);Dot(x,17,Brass);}
                        if(d%5==1) Rect(x,20,1,3,wood[5]);
                    }
                    int c=24-offset;
                    Span(c-12,5,25,Seal(1));Span(c-12,4,25,Brass);
                    Rect(c-1,3,3,14,wood[2]);Rect(c,2,1,14,Brass);
                    Span(c-1,3,3,wood[6]); Dot(c,4,Granite(6));
                    Span(c-3,16,7,Brass);Span(c-5,17,11,wood[5]);
                    for(int j=-1;j<=1;j+=2)
                    {
                        int u=c+9*j;
                        Stroke(u,5,u-4,12,wood[5]);Stroke(u,5,u+4,12,wood[5]);
                        Span(u-5,12,11,Brass);Span(u-4,13,9,wood[5]);
                        Span(u-3,14,7,wood[4]);Span(u-2,15,5,Seal(1));
                        Dot(u,5,Brass);
                    }
                    return;
                }
                bool drape=part==0||part==1||part==9||part==10;
                if(drape)
                {
                    for(int x=0;x<16;x++)
                    {
                        int u=(part is 1 or 10?16:0)+x;
                        int v=6+(u*(31-u))/49;
                        Rect(x,3,1,v-2,wood[3]);
                        Rect(x,4,1,v-5,wood[u%7==0?4:5]);Dot(x,v-1,Brass);Dot(x,v+1,wood[0]);
                        if(u%5==0)Dot(x,v+2,wood[6]);
                    }
                }
                else
                {
                    Rect(2,6,14,12,wood[1]);
                    for(int j=0;j<3;j++)
                    {
                        int x=4+5*j,y=5+N(3);
                        Rect(x,4,1,11,wood[5]);
                        for(int i=0;i<3;i++)
                        {
                            int s=y+i*3;
                            Span(x-1,s,3,wood[5]);Span(x-2,s+1,4,wood[4]);
                            Dot(x-1,s,Brass);
                        }
                        Dot(x,17,wood[6]);
                    }
                }
            }

            // The white cover is turned up at the corner like a page.
            void WaxLeaf(int part)
            {
                YardFrame(10,1);
                Rect(2,4,14,16,Seal(0));
                for(int y=10;y<20;y+=5)
                {
                    for(int x=3;x<=13;x+=4)
                    {
                        int level=y+N(3);
                        Rect(x,level,3,y+4-level,Granite(3));
                        Span(x,level,3,Granite(N(3)+4));Dot(x+1,level+1,Seal(2));
                    }
                    Span(2,y+4,14,wood[3]);
                }
                for(int x=0;x<16;x++)
                {
                    int u=16*(part%3)+x;
                    int v=4+u*(47-u)/72;
                    Rect(x,1,1,v+1,Seal(0));Rect(x,1,1,v-1,Granite(4));
                    Rect(x,2,1,v-3,Granite(6));
                    if((u+2*v)%10<4)Rect(x,1,1,v-2,Granite(5));
                    if(u<4||u>43)Rect(x,2,1,v-2,Seal(1));
                    Dot(x,v,Granite(5));Dot(x,v-1,Granite(6));
                    if(u%8==0 || u==47){Dot(x,v+1,Brass);Dot(x,v+2,wood[4]);}
                }
            }

            void TradeSail(int hem,int phase)
            {
                YardFrame(10,3);
                for(int x=0;x<16;x++)
                {
                    int u=hem*16+x,d=Math.Min(u,95-u);
                    int curve=u*(95-u);
                    int v=4+curve/208;
                    if(d>12) v+=phase==1?1:phase==3?-1:0;
                    int fold=2+(curve+(phase==2?130:0))/340;
                    Rect(x,3,1,v+1,PostGlass(0));
                    Rect(x,4,1,v-1,Seal(1));
                    Rect(x,4,1,v-3,Seal(3));
                    if(v>5)Dot(x,v-1,Seal(4));
                    Dot(x,v,Seal(5));
                    Dot(x,fold,Seal(2));Dot(x,fold+1,Seal(4));
                    if(u%11==4 && d>5)Dot(x,v+1,Brass);
                }
                if(hem==0||hem==5)
                {
                    int x=hem==0?0:12;
                    Rect(x,0,4,21,wood[0]);Rect(x+1,2,2,17,wood[3]);
                    Rect(x+1,1,1,17,wood[5]);Span(x,1,4,Brass);
                    Span(x,4,4,wood[5]);Span(x,6,4,wood[4]);Span(x,17,4,Granite(6));
                }
            }
        }
    }
}
