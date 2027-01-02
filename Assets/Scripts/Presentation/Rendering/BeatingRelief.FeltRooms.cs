using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        void WellClay(int dx,int dy)
        {
            // Worn pear-shaped well mouth on the road. Small chips of
            // pale clay only where buckets and feet meet the brick.
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=dx*W+x-8,v=dy*H+y-12;
                int a=Math.Abs(u),b=Math.Abs(v);
                int z=Math.Max(Math.Max(a,b),(a+b)*7/10);
                int s=0xca9560;
                if(z<=33)
                {
                    int run=(a>b?v:u)+34;
                    int shift=(z>26?1:0)*6;
                    s=0xb97542;
                    if(z>19 && run>=2)
                    {
                        bool sand=run%15==12 || z is 33 or 26 or 20;
                        if(sand)s=0x8a543b;
                        else
                        {
                            if((run+shift)/15%2==0)s=0xbc7443;
                            if(z is 32 or 25 || run%15==13)s=0xd8975a;
                        }
                    }
                    if(z<20)s=z==19?0x71413a:0xa0684a;
                    if(z<14 && v>=-4)s=0x865947;
                    if(v<-8 && u is >=-11 and <10 && z is >23 and <=33 && N(42)<z-18)
                        s=0xbd8857;
                }
                else
                {
                    if(z<36 && v>0)s=0xad7651;
                    if(N(144)<2)s=0xe4b675;
                }
                Dot(x,y,Tone(s,N(11)-5));
            }
        }

        static bool Runner(int x,int y,int a,int b,int w,int h,ref int dye,int body,int stripe)
        {
            int u=x-a,v=y-b;
            if(u<0 || u>=w || v<0 || v>=h)return false;
            int side=Math.Min(u,w-1-u),hem=Math.Min(v,h-1-v);
            if(hem<3 && (u*7+1)%5<2)return true;
            dye=side==0 || hem==3?0x552537:hem<=2?stripe:
                side==1 || hem==5?0xefa564:side==4 || hem==8?stripe:body;
            if(side>5 && hem>9)
            {
                if(hem==12 && u%5<3)dye=stripe;
                else if(v%4==1)dye=Tone(dye,-7);
                else if(u%9==1)dye=Tone(dye,9);
            }
            return true;
        }

        void TentFloor(Shelter t,int i,int j)
        {
            int w=(t.W-2)*W,h=(t.H-2)*H;
            int middle=(t.EntryX-t.X-1)*W+8;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=i*W+x,v=j*H+y;
                int edge=Math.Min(Math.Min(u,w-u-1),Math.Min(v,h-v-1));
                int nap=(v+2)/15;
                int dye=t.Job switch {0=>0x732133,1=>0x68232a,2=>0x7e3923,_=>0x722339};
                if(nap%2!=0)dye=Tone(dye,7);
                if(v%15==12)dye=0x491d29;
                if(v%15==13)dye=Tone(dye,13);
                if(edge<=3)dye=edge==2?0xac5034:0x54212a;
                // Rotate the guest weave with the real door. The bedding
                // in the long dormitory is spaced every three bays.
                int fromDoor=t.EntryY==t.Y?v:h-1-v;
                switch(t.Job)
                {
                    case 0:
                        int a=middle-33;
                        if(!Runner(u,fromDoor,a,5,66,h-10,ref dye,0xc07038,0x832331))
                        {
                            if(u<a)Runner(u,v,10,20,a-18,h-33,ref dye,0xa85837,0x873334);
                            else Runner(u,v,middle+41,20,w-middle-51,h-33,ref dye,0xa85837,0x873334);
                        }
                        break;
                    case 1:
                        for(int k=0;k<3;k++)
                            if(Runner(u,v,8+48*k,10,32,h-19,ref dye,0xb96832,0x7c3329))break;
                        if(u>151)Runner(u,v,152,20,w-166,h-42,ref dye,0x965636,0x6f3032);
                        break;
                    case 2:
                        // Salt and rope chew the weave under the freight.
                        Runner(u,v,7,14,w-14,40,ref dye,0xa7633a,0x612530);
                        if(Math.Abs(u-middle)<20 && fromDoor>7 && fromDoor<h/2)
                        {
                            if(N(77)==0)dye=0xc88d5d;
                        }
                        break;
                    default:
                        Runner(u,v,7,10,37,h-42,ref dye,0xb56835,0x7a2431);
                        Runner(u,v,54,6,36,h-42,ref dye,0xba7340,0x962f36);
                        Runner(u,v,w-32,20,24,h-48,ref dye,0xa45832,0x83233f);
                        break;
                }
                if(edge<=8)dye=Mix(dye,0x431e28,Math.Max(0,55-edge*6));
                Dot(x,y,Tone(dye,N(13)-6));
            }
        }
    }
}
