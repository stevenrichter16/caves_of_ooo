using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        void Cistern(int stage,bool dry)
        {
            Foot();
            bool guest=stage<0,bad=stage==0;
            int stone=guest?0xac6c40:bad?0x827145:0xbf9d74;
            int y=guest?12:10;
            for(int k=0;k<21-y;k++)
            {
                int pad=k==0 || k==20-y?3:k==1 || k==19-y?1:0;
                Bar(pad,y+k,16-2*pad,GoatFelt);
                if(k==0 || k==20-y)continue;
                for(int x=pad+1;x<15-pad;x++)
                {
                    int v=Tone(stone,Math.Min(25,32-x*5));
                    if(k==1 || k==4)v=guest?0xe6bd77:0xf7d396;
                    if(k>=5)
                    {
                        int n=k-5;
                        if((x+(n/3%2)*4)%7==0 || n%3==2)v=0x5b3e39;
                        else if(n%3==1)v=Mix(v,Umber,44);
                    }
                    Dot(x,y+k,v);
                }
            }
            Bar(2,y+2,12,Ink);Bar(3,y+3,10,GoatFelt);
            if(!dry)
            {
                Bar(3,y+2,10,bad?0x4c542b:0x17445a);
                Bar(4,y+3,8,bad?0x7a802d:0x2c8da2);
                Bar(4,y+3,3,bad?0xb5b34d:0x81e9cb);
                Dot(10,y+2,bad?0xaaa335:0xa5f1e3);
            }
            for(int x=1;x<15;x+=12)
            {
                Box(x-1,3,3,y+1,0x3b1e25);
                Box(x,3,1,y,0xa55b30);
                Bar(x-1,y,3,0x70392b);Bar(x,y,2,Straw);
                Dot(x,3,Linen);
            }
            Box(0,2,16,3,0x3e2026);Bar(1,3,14,Weathered);
            Bar(1,2,14,bad?0xe0aa60:SunCord);
            Box(6,1,4,5,Umber);
            Box(7,1,2,5,0xe4a057);Bar(7,2,2,Chalk);
            Box(7,5,1,y-4,0x693c2e);Box(8,5,1,y-4,Linen);
            if(bad || stage==1)
            {
                Thread(6,y+4,8,y+6,GoatFelt);
                Thread(8,y+6,6,19,GoatFelt);
                Thread(7,18,10,20,GoatFelt);
                if(bad)
                {
                    Bar(4,19,3,0x828432);Bar(9,20,5,0x8f913a);
                    Bar(10,21,3,0xbeb551);Dot(8,17,0xc2b658);
                }
                else { Bar(1,17,14,0x7a603a);Bar(1,16,14,Chalk);Box(10,15,2,4,Linen); }
            }
            if(guest || stage>=2)
            {
                Bar(2,17,12,guest?0x51332e:Midnight);Bar(2,18,12,guest?0xe9a356:0x4d92a5);
                Bar(3,18,3,Linen);
                for(int j=3;j<=12;j+=4)Dot(j,17,Chalk);
            }
            if(stage==3)
            {
                Bar(0,1,16,Midnight);Bar(1,0,14,LakeBlue);Bar(0,2,16,CrownBlue);
                for(int x=0;x<=15;x+=3)Bar(x,3,2,Chalk);
            }
        }

        void PanRim(int mask)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int edge=Margin(mask,x,y);
                int level=edge+(N(10)==0?1:0);
                int rgb=level switch
                {
                    <0=>0xc08b5c,0=>0x966447,1=>0xf4bf7d,2=>0xb6825c,3=>0xe9b77d,
                    4=>0xf8dca6,_=>0xdfba8b
                };
                if(level>4 && (x+y*3)%11<4)rgb=0xe7c596;
                Dot(x,y,Tone(rgb,N(9)-5));
            }
            for(int i=0;i<6;i++)
            {
                int x=3+N(9),y=5+N(15);
                if(Margin(mask,x,y)<3)continue;
                int n=2+N(3);
                Bar(x,y+1,n,0xc5936b);Bar(x,y,n,0xfce0aa);
                Bar(x+1,y-1,n-2,Chalk);
            }
        }

        void PanWater(int frame)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(0,x,y);
                int c=d switch
                {
                    <0=>0xf4c58d,0=>0x855242,1=>0x54373b,2=>0xe9b675,
                    3=>0x70534a,_=>0x755043
                };
                if(d>=3 && frame<4)c=d==3?0x184049:y<10?0x205359:0x296f6a;
                if(d>=3 && frame==4)c=d==3?0xb39176:0xe2cfad;
                Dot(x,y,Tone(c,N(7)-3));
            }
            if(frame<4)
            {
                Bar(4,17,8,0x70b7a0);Bar(4,18,6,0xaadebe);
                Bar(4+frame,9,4,0x58968d);Bar(9-frame,12,2,0x8ecaa8);
                Bar(6,16,2,0xb2dbc0);
            }
            else if(frame==4)
            {
                Box(4,10,9,5,0xa26448);Box(5,8,5,6,0xefe0be);
                Bar(6,7,3,Chalk);Bar(6,9,5,Chalk);Bar(4,11,9,Chalk);Bar(7,12,5,0xceaf8d);
            }
            else
            {
                Thread(5,5,10,11,Umber);Thread(10,11,6,17,Ink);
                Bar(3,11,7,Umber);Bar(4,18,5,0xae8060);
            }
        }
    }
}
