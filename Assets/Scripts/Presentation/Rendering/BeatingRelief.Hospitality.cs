using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        void OutfitWellmeet()
        {
            for(int k=0;k<4;k++)
            {
                AtLoom(Unfurled+k);SignOfWelcome(k);
                AtLoom(Balance+k);Beam(k);
                AtLoom(SpringBox+k);Cistern(k,false);
                AtLoom(UsedBox+k);Cistern(k,true);
                AtLoom(Flue+k);BreadKiln(k);
                AtLoom(Lantern+k);NightSignal(k);
                AtLoom(Provision+k);CarryingCase(k);
            }
            for(int k=0;k<6;k++){AtLoom(Seawater+k);PanWater(k);}
            for(int k=0;k<5;k++){AtLoom(BedRug+k);FeltBed(k);}
            AtLoom(Fresh);Cistern(-1,false);
            AtLoom(Fresh+1);Cistern(-1,true);
            AtLoom(GuestChest);Foot();
            Box(0,10,16,11,GoatFelt);Box(1,8,14,13,Ink);Box(3,7,10,1,Umber);
            Box(1,11,14,9,Midnight);Box(2,9,12,3,CrownBlue);
            Bar(2,9,12,LakeBlue);Bar(1,13,14,0xe6a853);
            for(int i=2;i<15;i+=11)
            {
                Box(i,9,1,11,0xbf7039);Dot(i,10,Chalk);Dot(i,18,Linen);
            }
            Box(6,12,4,5,GoatFelt);Box(7,13,2,3,Straw);Bar(7,13,2,Chalk);
            Bar(1,19,14,0xb16930);Bar(2,18,4,LakeBlue);
            AtLoom(WaterCask);CooperedCask();
            // Worn heels and two small splashes, kept below boot height.
            // No glow at the footprint of a lantern the player cannot see.
            for(int v=0;v<8;v++)
            {
                AtLoom(LampScuff+v);
                int l=2+(v&3), h=10+((v*3)&3);
                Bar(l,h,4,v<4?0x88502e:0xb3713d); Bar(l+1,h+1,2,v<4?0xc68a50:0xf1c57a);
                Dot(l-1,h-1,0x985930);
                Bar(14-l,h+3,2,v<4?0x804331:0xc98549); Dot(13-l,h+4,v<4?0xb57443:0xf8d28a);
                Dot(11,h-4,0x9f5d37);
            }
            AtLoom(RushSeat);Foot();
            for(int i=3;i<=12;i+=9)
            {
                Box(i-1,6,3,15,Ink);Box(i,7,1,13,Rawhide);Dot(i,6,Linen);
            }
            Box(4,7,8,6,Umber);Box(4,8,8,3,Honey);Bar(4,8,8,Linen);
            Box(1,13,14,5,Ink);Box(2,13,12,3,Rawhide);
            Bar(2,13,12,Linen);Bar(3,14,10,Honey);Bar(6,15,3,CrownBlue);
            AtLoom(SaltTent);Foot();
            Box(0,12,16,10,Ink);Box(1,14,14,6,Rawhide);Box(1,13,14,3,Midnight);
            Bar(1,16,14,Honey);
            Box(1,6,2,8,Ink);Box(13,6,2,8,Ink);Bar(1,12,14,Straw);
            Box(0,3,16,5,GoatFelt);Box(2,2,12,4,CrownBlue);Bar(3,2,10,LakeBlue);
            for(int x=0;x<16;x+=4)Box(x,4,2,3,Chalk);
            Bar(4,11,5,Chalk);Bar(5,10,2,Linen);Bar(10,11,2,Honey);
        }

        void SignOfWelcome(int frame)
        {
            Foot();
            Bar(1,21,8,Ink);Bar(2,20,6,Umber);
            Box(2,1,3,20,0x4b2423);Box(3,2,1,17,0xda8843);
            Box(2,0,3,4,Ink);Bar(2,1,3,Straw);Dot(3,0,Chalk);
            Bar(1,4,5,Straw);Bar(1,6,5,Straw);Bar(1,13,5,Straw);
            for(int u=0;u<11;u++)
            {
                float wave=(float)Math.Sin(u*.45-frame*Math.PI*.5);
                int y=4+u/4+(int)Math.Round(u*.12*wave);
                int h=10-u/2;
                int dye=u<2?0x242e5d:wave<0?0x2c3458:0x35477a;
                Box(5+u,y,1,h,GoatFelt);
                Box(5+u,y+1,1,h-2,dye);
                Dot(5+u,y+1,u<7?0x7484a1:0x566393);
                if(u==2 || u==4 || u==6)Box(5+u,y+3,1,3-u/4,Chalk);
                if(u==10)Dot(15,y+4,Straw);
            }
        }

        void Beam(int stage)
        {
            Foot();
            int h=stage==0?8:4;
            Box(1,18,14,4,Ink);Box(2,18,12,2,0xb46b3b);Bar(3,18,9,Linen);
            Box(6,h-1,4,20-h,Umber);Box(7,h-2,2,20-h,0xd6873e);
            int arm=stage==0?3:stage==1?1:0;
            Thread(2,h-arm,13,h+arm,Ink);Thread(2,h-arm+1,13,h+arm+1,Ink);
            Thread(2,h-arm,13,h+arm,stage>=2?Linen:Honey);
            Bar(7,h-1,2,Chalk);
            for(int i=0;i<2;i++)
            {
                int x=i==0?3:12,t=h+(i==0?-arm:arm)+7;
                Thread(x,t-6,x-2,t,Umber);Thread(x,t-6,x+2,t,Umber);
                Bar(x-3,t,7,Ink);Bar(x-2,t,5,stage>0?Straw:Rawhide);
                Bar(x-2,t+1,5,0x6a3c29);Bar(x-1,t+2,3,Ink);
                if(stage==3)Bar(x-1,t-1,3,Chalk);
            }
            if(stage==1)Thread(3,18,7,12,0x65312a);
            if(stage>=2)Box(7,13,2,3,stage==2?Aqua:Straw);
        }
    }
}
