using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // A single apron at full world scale. The worn lip never rises
        // higher than a chip of glaze. The crossings break the braid.
        void FountainWalk(int dx,int dy)
        {
            Yard(dx,dy,false);
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=dx*W+x-8,v=dy*H+y-12,a=Math.Abs(u),b=Math.Abs(v);
                int d=Math.Max(Math.Max(a,b),(a+b)*7/10);
                if(d>68)
                {
                    // The east and west cart lanes meet the commons half a
                    // tile above center. A fan of pressed sand goes all the
                    // way to the rim, without painting an extra road north.
                    if(a>=65 && b<38)
                    {
                        int delta=Math.Abs(v+12*(a-65)/23);
                        int w=13+(a-65)/2;
                        if(delta<=w)
                        {
                            int dust=delta<w-3?0xca9866:delta==w?0xac744f:0xb58558;
                            Dot(x,y,Tone(dust,N(11)-5));
                        }
                        if(u<0 && v>=-5 && v<-2 && (u+91)%12<8 && a>72)
                            Dot(x,y,v==-5?0xe2b375:v==-4?0x5c7981:0x92644a);
                    }
                    continue;
                }
                int t=(a>=b?v:u)+96;
                bool step=Math.Min(a,b)<13;
                bool broken=t/3%12==4 && (u<0 || v>0);
                int c;
                if(d>=66)
                {
                    if(step || v<0 || d==68 && N(3)>0)continue;
                    c=d==66?0x89543d:0xae734d;
                }
                else if(d>=48)
                {
                    int joint=t%15;
                    c=step?0xcd9c69:0xd7ae7f;
                    if(d==65)c=0x83513c;
                    else if(d==64 || d==49)c=0xf9dc9d;
                    else if(d==63 || d==48)c=0xa6754e;
                    else if(joint==0)c=0x90603e;
                    else if(joint==1)c=0xeabf88;
                    if(step && d>54 || broken)c=Mix(c,0xbf8759,N(45)+43);
                    if(d is >=53 and <=59 && !step && joint>0 && !broken)
                    {
                        c=d switch
                        {
                            59=>0x9a704e,
                            58=>0xf5d698,
                            57=>0x47546a,
                            56=>0x537a85,
                            55=>0x73a1a2,
                            54=>0x936745,
                            _=>0xf8d190
                        };
                        if(joint==7)c=d is 56 or 55?0xc68c56:0xf6d9a4;
                        if(joint==8 && d==56)c=Chalk;
                    }
                }
                else if(d>=26)
                {
                    int joint=(u+116+(v+108)/18%2*13)%29;
                    int row=(v+108)%18;
                    c=joint==0 || row==0?0xaf8159:joint==1 || row==1?0xe3ba83:0xd2a878;
                    if(d==47)c=0xba8c5e;
                    if((u+26)*(u+26)+(v-21)*(v-21)<85)c=Mix(c,0x9c8564,20);
                }
                else
                {
                    c=d==25?0xf6ce94:d==24?0x885a3e:d==23?0x81664e:
                        d>=13?0xb79166:d==12?0xcaa473:0x927254;
                    if(d<22 && d>14 && t%10==0)c=0x99734f;
                }
                Dot(x,y,Tone(c,N(9)-4));
            }
        }

        void Porcelain(int tx,int ty,bool road)
        {
            if(road)Path(15,false);
            else
            {
                int cell=SandAt(tx,ty);
                for(int y=0;y<H;y++)
                    Array.Copy(pixels,(cell/Columns*H+23-y)*Width+cell%Columns*W,
                        drawing,(oy-y)*Width+ox,W);
            }
            int u=tx-19;
            for(int j=0;j<2;j++)
            {
                int h=(int)Math.Round(10+24*Math.Sin((u+j*.48)/16*1.54))-(ty-11)*H;
                if((u*2+j)%13 is 0 or 5 or 6)continue;
                int tone=(u+j*2)%5;
                int dye=tone==1?0x92a099:tone==3?0x696576:0x537883;
                int x=j*8+1,w=4+(j+u)%4;
                Bar(x+1,h+2,w,0xa5744f);
                Bar(x,h+1,w+1,0x8a644d);
                Bar(x+1,h-1,w-1,0xf2c881);
                Bar(x,h,w,dye);
                Bar(x+1,h+1,w-2,Mix(dye,0xffdf96,19));
                Dot(x,h,0xd4a066);
                if(tone==2)Bar(x+1,h,2,0xce945b);
            }
        }

        void Matting(int job,int mask)
        {
            int stripe=job switch { 0=>0x405065,1=>0x8a523a,2=>0x756467,3=>0x954434,_=>0x634053 };
            int field=job switch { 0=>0xc49a70,1=>0xb98252,2=>0xd3a471,3=>0xc28a59,_=>0xbe956e };
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y);
                int c=d switch
                {
                    <=0=>0x673628, 1=>0xa87449, 2=>0xf4c781,
                    3 or 4 or 6=>stripe,5=>((x+y)&3)==0?0xf9d789:stripe,
                    7=>0xe6b375,_=>field
                };
                if(y%8==7 && d>7)c=Tone(c,-16);
                if(y%8==0 && d>7)c=Tone(c,8);
                if(d>7 && job==0 && x is 5 or 8 && y%8 is 5 or 6)c=0xc98e54;
                if(d>7 && job==4 && y%12==4)c=Tone(c,-10);
                Dot(x,y,Tone(c,N(11)-5));
            }
        }
    }
}
