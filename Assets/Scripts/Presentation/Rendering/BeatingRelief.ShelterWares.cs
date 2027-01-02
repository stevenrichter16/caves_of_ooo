using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        void CooperedCask()
        {
            Foot();
            for(int y=5;y<=21;y++)
            {
                int a=Math.Abs(13-y);
                int lip=a>=8?4:a==7?2:a>=5?1:0;
                Bar(lip,y,16-2*lip,GoatFelt);
                if(a>=8)continue;
                int left=lip+1,right=14-lip;
                for(int x=left;x<=right;x++)
                {
                    int c=x>11?0x81432c:x>7?0x9d532f:x>2?0xc6783f:0x9b552e;
                    if((x+lip)%4==0)c=0x613021;
                    if(y is 11 or 18)c=0x3b2528;
                    if(y is 10 or 17)c=x>9?0x403544:0x61575b;
                    if((y is 10 or 17) && (x is 3 or 4 or 10))c=0xd7b488;
                    Dot(x,y,c);
                }
            }
            Bar(3,6,10,0xf7bd6f);Bar(2,7,12,0xe19a4d);
            Bar(4,7,8,Umber);Bar(3,8,10,0x663321);Bar(4,9,8,Straw);
            Bar(5,8,5,0xa65730);Dot(7,8,0x79402a);Bar(5,20,4,0xc26934);
        }

        void FeltBed(int station)
        {
            Foot();
            Box(2,3,12,19,Ink);Box(3,4,10,17,0x9a5330);
            Box(4,3,8,17,0xe1b670);
            Box(4,4,8,4,0xb2997c);Box(5,4,6,3,Chalk);
            int cloth=station==3?0x943531:station==4?0x5b3854:0x324064;
            Box(3,9,10,10,cloth);
            Bar(4,10,8,Tone(cloth,30));Bar(4,15,8,SunCord);Bar(4,17,8,Linen);
            for(int x=4;x<12;x+=2)Dot(x,19,Straw);
            Bar(4,20,8,Rawhide);
            Dot(3,3,Linen);Dot(12,3,Linen);
        }

        void CarryingCase(int k)
        {
            Foot();
            Box(0,7,16,14,Ink);Box(1,6,14,14,Umber);
            Box(2,7,12,4,0xba703b);Bar(1,7,14,Linen);
            Box(1,12,14,8,0xb97743);
            for(int j=1;j<14;j+=4)Box(j,12,1,7,0x91512e);
            Bar(1,12,14,Straw);Bar(1,18,14,Umber);
            for(int j=2;j<=12;j+=10)
            {
                Box(j,7,2,13,Ink);Box(j,7,1,13,Rawhide);Dot(j,12,Chalk);
            }
            Box(5,13,5,4,k%2==0?Midnight:0x76332c);Bar(6,14,3,Linen);
            Dot(7,15,Straw);
        }

        void BreadKiln(int stage)
        {
            Foot();
            Box(9,2,5,10,GoatFelt);Box(10,2,3,8,Rawhide);Bar(9,2,5,Linen);
            Box(2,8,12,14,Ink);Box(1,10,14,11,Ink);
            Box(0,13,16,8,Ink);Box(1,12,14,8,0xb66440);
            Box(2,10,12,8,0xd48248);Bar(3,9,8,Linen);Bar(2,11,4,Straw);
            Box(4,14,8,5,Midnight);Bar(5,13,6,Umber);
            Bar(0,19,16,Umber);Bar(2,18,12,Straw);
            if(stage==0)
            {
                Thread(6,9,9,11,Ink);Bar(7,12,3,Ink);Bar(6,13,2,Ink);
                Bar(10,4,4,Ink);Bar(9,5,3,Ink);
            }
            if(stage==1)Bar(2,11,12,Linen);
            if(stage>1)Bar(4,17,7,Terra);
            if(stage==3){ Bar(4,10,7,CrownBlue);Bar(5,16,4,Straw); }
        }

        void NightSignal(int stage)
        {
            Foot();
            Box(6,3,4,18,Ink);Box(7,4,2,16,0x9c552e);Bar(5,2,6,Ink);
            Bar(4,20,8,Ink);Bar(5,19,6,Rawhide);Bar(6,15,4,Honey);
            Box(3,5,10,9,Ink);Box(4,6,8,6,Umber);Bar(2,4,12,Ink);
            Bar(3,4,10,stage>=2?Honey:Rawhide);
            Box(5,6,6,6,stage==0?0x383140:stage==1?0xbb7841:Honey);
            Box(6,7,3,4,stage==0?0x695251:stage==1?Straw:Chalk);
            Bar(4,12,8,Rawhide);
            if(stage==3){Bar(5,2,6,Aqua);Bar(5,13,6,Aqua);}
        }
    }
}
