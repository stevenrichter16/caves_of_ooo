using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int GoatFelt=0x171525, Midnight=0x1e213b, CrownBlue=0x32385f, LakeBlue=0x596788,
            SunCord=0xedc386, Rawhide=0xaa6a46;

        // One continuous warp between two pegs. The back of the canvas is
        // visible at the creases. A patch changes the construction, never
        // the width of an opening.
        void Catenary(int style,int offset,int length)
        {
            int span=(length-1)*W;
            for(int x=0;x<W;x++)
            {
                int u=x+(offset-1)*W;
                float p=(u+.5f)/span, curve=4*p*(1-p);
                int fall=(int)Math.Round(curve*(length+3));
                int y=5+fall, low=21-(int)Math.Round(curve*2);
                int edge=Math.Min(u,span-u-1);
                int h=low-y;
                int upper=style==3?0x9e5242:style==4?0x464267:CrownBlue;
                int mid=style==3?0x70323a:style==4?0x322749:0x242644;
                int dye=style==3?0x442337:Midnight;
                Bar(x,low+1,1,0x4c2926,111);
                Box(x,y,1,h+1,GoatFelt);
                Box(x,y+1,1,h-2,dye);
                Box(x,y+1,1,(h-2)/2,mid);
                Box(x,y+1,1,2+(edge<4?2:0),upper);
                Dot(x,y+1,style==3?0xe58c55:LakeBlue);
                if((u*3+2)%13<3)Dot(x,low-2,style==3?Red:0x44405a);
                if(edge<3 || edge>8 && edge<12)Dot(x,low-1,0x7c4e3e);
                if(edge==2 || edge==3)Box(x,y+4,1,4,GoatFelt);
                if(u%13==0)Dot(x,y+3,0xa17866);
                if(style==1 && u<9)
                {
                    int end=15-u/2;
                    Box(x,y+1,1,end-y,0xb58661);
                    Box(x,y+1,1,end-y-1,u<3?Chalk:0xeed2a0);
                }
                if(style==2 && (span-u)%9<5)
                    Bar(x,y+3,1,(span-u)%9==2?Chalk:0x9f9584);
                int guy=4+(int)Math.Round(curve*(length+1));
                if(style is 1 or 4 || edge<7)
                    Dot(x,guy,edge==3?Chalk:style==4?0xc77b45:SunCord);
            }
        }

        void EndCap(int m)
        {
            bool up=(m&1)!=0, down=(m&4)!=0, west=(m&8)!=0, east=(m&2)!=0;
            int p=west && !east?9:6;
            if(up || down)
                Box(3,up?0:8,10,down?24:19,Midnight);
            for(int side=-1;side<=1;side+=2)
            {
                if(side<0?!west:!east)continue;
                for(int x=p;x>=0 && x<W;x+=side)
                {
                    int a=Math.Abs(x-p);
                    int top=3+Math.Min(2,a/3);
                    Box(x,top,1,22-top,GoatFelt);
                    Box(x,top+1,1,18-top,Midnight);
                    if(a>3)Box(x,top+1,1,13-top,0x292d4c);
                    Dot(x,top+1,LakeBlue);
                    Dot(x,top,SunCord);
                    if(a==5)Box(x,top+3,1,5,0x8c6b52);
                    if(!down)Dot(x,22,0x552c20,119);
                }
            }
            if(down && !up)
            {
                Box(2,14,12,10,GoatFelt);Box(4,15,8,9,CrownBlue);
            }
            if(west!=east)
            {
                int side=west?-1:1;
                Thread(p+2*side,5,p+5*side,20,Umber);
                Thread(p+3*side,5,p+6*side,19,SunCord);
            }
            if(!down)Bar(p-4,22,9,0x4b2d26,128);
            Box(p-2,1,5,21,0x351829);Box(p-1,2,3,19,0x78362b);
            Box(p-1,7,1,13,0xca7140);Box(p,3,1,15,0x97452b);
            Box(p-1,1,3,4,0xda8343);Bar(p-1,1,3,Linen);
            Bar(p-3,5,7,0x501f25);Bar(p-2,5,5,SunCord);Bar(p-2,7,5,0xd99551);
            Dot(p-1,5,Chalk);Dot(p-1,6,Straw);Dot(p+2,8,Rawhide);
            Bar(p-2,19,5,0xba7842);Bar(p-1,19,2,SunCord);
            if(!down)Bar(p-3,21,7,0x281622);
        }

        void SideCloth(bool east,int k)
        {
            Box(2,0,12,24,GoatFelt);
            Box(3,0,10,24,CrownBlue);
            Box(east?8:5,0,4,24,Midnight);
            Box(3,0,1,24,0x546082);
            Box(east?12:4,0,1,24,0xb77b52);
            for(int y=0;y<24;y++)
            {
                int u=5+Math.Abs(6-(y+6)%12)/2;
                Dot(east?u:15-u,y,0x3c446c);
                if(y%7==3)Dot(east?10:5,y,0xaa815d);
            }
            if(k!=1 && k!=3)return;
            Box(6,3,5,14,GoatFelt);Box(7,4,3,12,0x85402a);
            Box(7,4,1,9,0xcb7445);Bar(7,4,3,SunCord);
            Bar(4,7,9,Umber);Bar(4,8,9,0xd88c53);Bar(5,9,5,Linen);
            Bar(7,11,6,0xcc8759);
        }
    }
}
