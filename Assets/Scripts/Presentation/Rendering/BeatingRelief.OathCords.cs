using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int SeamRed=0x532131, Pomegranate=0xaf3729, Frayed=0xe49957;

        // The front is heavy, taut madder wool. Its broad pair of stripes
        // is sewn across whole widths. On the far wall a shallow inner
        // valance hangs just below a second line of canvas.
        void OathSwag(int i,int span,int style)
        {
            bool back=style>1;
            int length=W*(span-1);
            for(int x=0;x<W;x++)
            {
                int u=x+W*(i-1), edge=Math.Min(u,length-1-u);
                float f=(u+.5f)/length;
                float curve=4*f*(1-f);
                int fall=(int)Math.Round(curve*(back?3:2));
                int low=20+(int)Math.Round(curve);
                int tip=3+fall;
                for(int y=tip;y<=22;y++)
                {
                    int k=y-tip;
                    if(y>low){Dot(x,y,0x6f3924,83);continue;}
                    int v=Math.Abs(u*2-length+1);
                    int chevron=y+v*12/length;
                    int dye=y>=low-2?0x7f2727:k<7?0xc14226:Pomegranate;
                    if((chevron%14) is 2 or 3)dye=Frayed;
                    if((chevron%14)==4)dye=0x79302b;
                    if(u==length/2)dye=0x7e271f;
                    if(style==1 && u>=4 && u<=11 && y>=7 && y<=14)
                    {
                        bool seam=u is 4 or 11 || y is 7 or 14;
                        dye=seam?((u+y)%2==0?Linen:Red):0xcd7740;
                    }
                    if(back)
                    {
                        int dip=y-(6+(int)Math.Round((style==2?7:6)*curve));
                        if(dip>=0 && dip<6)
                            dye=dip switch
                            {
                                0=>0x84352b,1=>0xffdfa0,2=>0xf2b572,
                                3=>0xd78c4d,4=>0xffda92,_=>SeamRed
                            };
                        if(dip>=6)dye=0x5b2228;
                    }
                    if(edge<3 && k>2)dye=Mix(dye,0x441928,edge==0?65:30);
                    if(k==0 || y==low)dye=SeamRed;
                    else if(k==1)dye=u%7<5?0xffc774:0xe49149;
                    if(u%12==2 && y>low-3)dye=0x6d242c;
                    Dot(x,y,Tone(dye,N(6)-5));
                }
            }
        }

        void TentStake(int mask)
        {
            bool north=(mask&1)!=0,south=(mask&4)!=0;
            for(int y=0;y<24;y++)
            {
                if(y<=17 && north || y>=8 && south)
                {
                    Bar(2,y,12,SeamRed);Bar(3,y,10,0xa12d2c);
                    Dot(3,y,0xe47639);Dot(12,y,0xec8843);
                }
            }
            for(int x=0;x<16;x++)
            {
                if(((mask&8)==0 || x>8) && ((mask&2)==0 || x<8))continue;
                Box(x,3,1,18,SeamRed);
                Box(x,5,1,14,x<8?0x972d24:Pomegranate);
                for(int y=8;y<=17;y++)
                    if((Math.Abs(x-7)+y)%13<3)Dot(x,y,Frayed);
                Dot(x,4,SunCord);
            }
            Box(4,2,8,19,0x401d27);
            Box(5,2,5,16,0x874128);Box(6,2,2,16,0xc77436);
            Box(6,4,1,12,Straw);
            Bar(5,1,6,Umber);Bar(5,2,5,Chalk);
            Bar(5,3,6,0x7a3e29);
            for(int y=5;y<=15;y+=10)
            {
                Bar(4,y,8,0x64312c);Bar(4,y+1,7,SunCord);Bar(5,y+1,3,Linen);
                Dot(11,y,Rawhide);
            }
            if(!south)
            {
                Bar(1,22,14,0x3e192b,108);Box(3,18,10,4,Ink);
                Bar(4,18,7,Frayed);Bar(3,19,10,0x8b462f);Bar(4,19,3,Linen);
                Bar(5,20,7,0xbb7337);Dot(6,20,Straw);
            }
        }

        void CrossWoven(int number)
        {
            bool east=number>7;
            for(int y=0;y<24;y++)
            {
                int t=(number%8)*24+y;
                for(int x=2;x<=13;x++)
                {
                    int u=east?x-2:13-x;
                    int diagonal=t+Math.Abs(u+1-6);
                    int dye=u>7?0xa13029:0xc2492b;
                    if(diagonal%18<2)dye=Frayed;
                    if(diagonal%18==2)dye=0x8a282b;
                    if(u<=1)dye=SeamRed;
                    if(u==2 || u==10)dye=0xe48742;
                    if(u==11)dye=0x4a1b2b;
                    if(t%48==23 || t%48==24)dye=t%48==23?Ink:SunCord;
                    if(t>34 && t<49 && u==4)dye=0xffe5ac;
                    Dot(x,y,dye);
                }
                if(!east)Dot(3,y,0xffca7e);
                if(t%48==22 || t%48==26)Bar(1,y,14,0x582438);
            }
        }

        void TornPennant(int index,int frame)
        {
            Foot();
            Box(1,0,4,21,Ink);Box(2,2,1,17,SunCord);Box(3,2,1,17,0xba6838);
            Bar(2,0,2,Chalk);Bar(1,1,4,Rawhide);Bar(1,2,3,SunCord);
            int reach=frame==0?10:frame==2?12:11;
            for(int x=0;x<reach;x++)
            {
                int billow=frame==0?0:frame==1?x/6:frame==2?x/4:-x/8;
                int k=2+x/4+billow;
                int hem=12-x/5+billow;
                if(hem<=k+1)hem=k+2;
                for(int y=k;y<hem;y++)
                {
                    if(x==reach-1 && y>k && y<hem-1)continue;
                    int c=index==4?CrownBlue:x<3?0x9a2523:Pomegranate;
                    if(x<2)c=0xe49c55;
                    if(y==k || y==hem-1)c=SeamRed;
                    if(y==k+1)c=Frayed;
                    if(x is 3 or 4 && y==k+3)c=Chalk;
                    Dot(4+x,y,c);
                }
            }
            Bar(1,13,5,0x6a3332);Bar(2,13,3,Linen);
            Box(0,18,6,3,Ink);Bar(1,18,3,SunCord);Bar(2,19,3,0x934129);
        }
    }
}
