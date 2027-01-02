using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // A human scale in the wind-scoured sand. These are impressions in
        // exposed ordinary sand, independent of the location of any buried
        // chamber, the file or the occupants. The same sample serves memory.
        const int Registers=0, ChalkCourt=203, SouthLeaves=432, IndexWater=532,
            IndexBed=534, OpenFile=535, IndexAltar=536, IndexSill=537, IndexBox=539, IndexSack=540;

        static int SaltYard(int x,int y)
        {
            if(x is >=26 and <=54 && y is >=1 and <=7)return Registers+(y-1)*29+x-26;
            if(x is >=34 and <=46 && y is >=8 and <=16)return ChalkCourt+(y-8)*13+x-34;
            if(x is >=34 and <=53 && y is >=17 and <=20)return SouthLeaves+(y-17)*20+x-34;
            return -1;
        }

        void DrawVault(int worldSeed)
        {
            for(int y=1;y<=20;y++)
            for(int x=26;x<=54;x++)
            {
                int n=SaltYard(x,y);
                if(n<0)continue;
                AtLoom(n,worldSeed);
                EtchedGround(x,y,n>=Registers && n<ChalkCourt || n>=SouthLeaves,worldSeed);
            }
            OutfitWellmeet();
            AtLoom(IndexWater);SaltLift(false);
            AtLoom(IndexWater+1);SaltLift(true);
            AtLoom(IndexBed);ArchivalBed();
            AtLoom(OpenFile);SaltFile(false);
            AtLoom(IndexAltar);GlovedOffering();
            AtLoom(IndexBox);Foot();
            Box(0,11,16,10,Ink);Box(1,8,14,13,Ink);Bar(3,7,10,Ink);
            Box(1,12,14,8,0x4a3430);Box(2,9,12,4,0x986544);
            Bar(1,13,14,0xad7442);Bar(2,9,12,Straw);Bar(3,8,10,0xb98256);
            Box(2,11,2,9,0xd3904d);Box(12,11,2,9,0xd3904d);
            Bar(0,14,16,Ink);Box(6,13,4,4,Ink);Box(7,13,2,3,Straw);
            Dot(7,13,Chalk);Bar(5,18,6,0x945531);
            AtLoom(IndexSack);Foot();
            Box(3,10,10,12,Ink);Box(1,13,14,7,Ink);Box(5,8,6,5,Ink);
            Box(2,13,12,6,Umber);Box(4,11,8,9,0xad7643);
            Box(3,14,7,4,0xd89a54);Box(5,12,4,4,Straw);Bar(4,12,2,Chalk);
            Box(4,5,8,4,Ink);Bar(5,7,6,0xd3944d);Bar(6,9,4,0xfdda86);
            Bar(3,18,4,0xbb7c46);Box(11,15,1,4,0x824633);Dot(10,12,0x7d4034);
            for(int i=0;i<2;i++)
            {
                AtLoom(IndexSill+i);
                ArchivePavement(i==0?5:10,0);
                // Clear line of passage. The actual door leaf above it
                // switches independently, even under a moving actor.
                if(i==0)
                {
                    Box(1,0,2,H,0x806753);Box(13,0,2,H,0x655847);
                    Bar(3,20,10,0xf7e3bb);Bar(3,21,10,0x997c64);
                }
            }
        }

        void EtchedGround(int cx,int cy,bool file,int worldSeed)
        {
            int frame=SandAt(cx,cy);
            int origin=(frame/Columns*H+H-1)*Width+frame%Columns*W;
            bool north=cy<8;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                var src=pixels[origin-y*Width+x];
                int sand=src.r<<16|src.g<<8|src.b;
                int u=(cx-40)*W+x-8,v=(cy-12)*H+y-12;
                int stone=sand;
                if(file)
                {
                    int p=north?u+232:u+104,q=north?v+276:v-108;
                    int end=north?29*W:20*W,depth=north?7*H:4*H;
                    int along=q/27;
                    int edge=Math.Min(Math.Min(p,end-1-p),2*Math.Min(q,depth-1-q));
                    int rx=p+(north?27:40)+(along&1)*6+(worldSeed&7);
                    int column=rx/54,dx=rx%54,dy=q%27;
                    int h=Style(column+20,along+3);
                    int last=36+(h%4)*2;
                    int start=4+((h>>2)&3);
                    dy-=start;
                    if(edge>0 && dx>=3 && dx<last && dy>=0 && dy<11)
                    {
                        // Break a row into long and short graphite marks.
                        // Reveal most of one lip, a grey hairline beneath.
                        int span=dx-3;
                        int drift=(p+q/2+along*13+(worldSeed&31))%131;
                        int gust=(q*3+p+along*2+(worldSeed&15))%181;
                        int cover=Math.Min(edge*2,Math.Abs(drift-69)*2-31)
                            +dy-N(22)+N(12)-Math.Max(0,52-Math.Abs(gust-71));
                        if((h&7)==1)cover-=44;
                        if(dy==0 || dx<=4 || dx==last-1)cover-=44;
                        if(cover>0)
                        {
                            int depthTone=dy==10?0x813e31:dy==1 || dy==8?0xffedc3:
                                dx==4?0xffd798:dy>3 && dy<8 && span<7?0xb7633e:0xe9bc82;
                            int opacity=Math.Min(cover,dy==1 || dy==8?49:dy==10?26:34);
                            if(N(21)<2)opacity/=3;
                            stone=Mix(sand,depthTone,opacity);
                        }
                    }
                }
                else
                {
                    int a=Math.Abs(u),b=Math.Abs(v)*10/7;
                    int radius=Math.Max(Math.Max(a,b),(a+b)*7/10);
                    int run=(a>b?v:u)+96;
                    int wind=u-v*2;
                    if(radius<66)
                    {
                        int d=Math.Max(0,radius-50);
                        int fade=80-4*d+N(11);
                        if(wind<-27 || wind>44)fade-=d;
                        if(fade>0)
                        {
                            int chalk=radius<21?0x8b715d:radius<35?0xc3a279:0xdcc095;
                            if(radius<=55)
                            {
                                if(radius is 18 or 24 or 43 or 51 or 54)chalk=0x976845;
                                else if(radius is 19 or 25 or 44 or 52 or 55)chalk=0xf7dfae;
                                else if(radius is 50 or 45)chalk=0xf9e3ab;
                                else if(radius>=44 && run%20==3)chalk=0xbb926d;
                                else if(radius<24 && run%11==2)chalk=0x6c6058;
                                else if(radius<44 && radius>26 && (a==0 || b==0))chalk=0xc59f73;
                            }
                            if(v>4 && u+v<0 && radius<30)chalk=Mix(chalk,0x836754,27);
                            // Wear at the two actual routes around the lip.
                            if(radius>26 && Math.Abs(v+u/8)<8)fade-=Math.Min(42,N(13)*3);
                            if(radius>54 && N(18)<2)chalk=0xf7d999;
                            if(radius>32 && v+u/3>22)fade-=Math.Min(49,Math.Max(0,(radius-33)*3));
                            if(radius>42 && v-u/2<-16)fade-=Math.Min(35,N(15)*2);
                            if(fade>0)stone=Mix(sand,Tone(chalk,N(13)-6),Math.Min(100,fade));
                        }
                    }
                    else if(radius<77 && v+u/2<26 && N(99)<2)stone=Mix(sand,0xffecbd,53);
                }
                Dot(x,y,stone);
            }
        }
    }
}
