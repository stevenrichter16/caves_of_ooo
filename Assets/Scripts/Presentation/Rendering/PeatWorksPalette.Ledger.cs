using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Canvas=SpireEnd+MeadowCount, Picket=Canvas+32, Reel=Picket+1,
            Folio=Reel+3, Bier=Folio+1, Pollard=Bier+1;
        internal const int Rutted=Pollard+4;
        const int LedgerEnd=Rutted+3*15;
        internal static int PeatFrame(int x,int y)=>SpireEnd+(x+South*y)%MeadowCount;

        private sealed partial class Painter
        {
            static readonly int[] DigDay={0x32442e,0x404c30,0x495432,0x515934,0x5d5c36,0x675c3c,0x746343};
            static readonly int[] DigNight={0x142934,0x1c3034,0x213736,0x253936,0x2b3c39,0x363b3e,0x433e44};
            void DrawLedger()
            {
                var earth=dusk?DigNight:DigDay;
                for (int k=0;k<MeadowCount;k++)
                {
                    Start(SpireEnd+k,95+k);
                    for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                    {
                        int p=Patch(k,x,y,1)+Patch(k,x,y,3)/2+N(15)-7;
                        Dot(x,y,earth[Math.Clamp((p+149)/42,0,6)]);
                    }
                    for(int i=0;i<6;i++)
                    {
                        int x=N(16),y=N(23);
                        Span(x,y,1+N(3),earth[2+N(3)]);
                        if(N(4)==0) Span(x,y+1,2,earth[5]);
                    }
                    if (N(5)==0)
                    {
                        int x=2+N(12), y=6+N(17);
                        Span(x-2,y,5,earth[0]);
                        Stroke(x,y-1,x-2,y-3,earth[1]);
                        Stroke(x,y-1,x+1,y-4,earth[0]);
                        Dot(x,y-3,dusk?0x356355:0x83864a);
                        Dot(x+2,y-2,earth[6]);
                    }
                }
                // Feather worn earth back into rush soil along the verge.
                // No runtime noise, texture reads or per-cell edge overlays.
                for(int i=0;i<45;i++)
                {
                    Start(Rutted+i,127+i);
                    int mask=i%15;
                    PackedEarth(i,false);
                    for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                    {
                        int d=12;
                        if((mask&1)==0) d=Math.Min(d,y);
                        if((mask&2)==0) d=Math.Min(d,15-x);
                        if((mask&4)==0) d=Math.Min(d,23-y);
                        if((mask&8)==0) d=Math.Min(d,x);
                        int t=d+Patch(i,x,y,4)/37+N(4);
                        if(t<=4) Dot(x,y,earth[2+N(3)]);
                        else if(t<7) Dot(x,y,earth[4+N(3)]);
                    }
                }
                for(int i=0;i<32;i++) { Start(Canvas+i,i); CanvasWall(i&15,i>=16); }
                Start(Picket,0);
                Span(4,21,8,Ink,125);
                Rect(6,2,4,20,Ink);Rect(7,3,2,17,0x98623f);Rect(7,3,1,16,0xe8c678);
                for(int y=10;y<19;y+=4){Span(7,y,2,0x402829);Span(7,y+1,2,0xffe7ac);}
                Rect(8,3,7,6,Ink);Rect(9,4,5,4,0xa43138);
                Span(9,4,5,0xf17946);Span(9,5,3,0xe24f2e);Dot(9,4,0xffcc6f);
                for(int i=0;i<3;i++)
                {
                    Start(Reel+i,i);
                    Span(1,21,14,Ink,90);
                    int pole=i==1 ? 0xd6b184 : 0xad673d;
                    int line=i==2 ? 0x72edad : i==1 ? 0xfff2ac : 0xe4ba77;
                    for(int post=0;post<2;post++)
                    {
                        int top=post==0?1:12;
                        int foot=i==0 ? top+(post==0?2:-2) : top;
                        Stroke(top,6,foot,21,Ink,3);
                        Stroke(top+1,7,foot+1,20,pole);
                        Span(top,8,3,line);
                    }
                    for(int x=2;x<14;x++)
                    {
                        int h=i==0 ? 11+Math.Min(x-2,13-x) : 11;
                        Dot(x,h,Ink); Dot(x,h-1,line); Dot(x,h-2,Ink);
                    }
                    if(i==1) { Span(1,15,3,0xf6c581);Span(1,17,3,0xf6c581); }
                }
                Start(Folio,0);Shadow();
                Rect(1,11,4,11,Ink);Rect(11,11,4,11,Ink);
                Rect(2,15,2,6,0x824631);Rect(12,15,2,6,0x6d3b30);
                Rect(0,6,16,11,Ink);Rect(1,7,14,8,0x925037);Span(1,14,14,0xe39147);
                Rect(2,6,10,8,0x402332);Rect(3,5,4,7,0xffe4a0);Rect(8,5,3,7,0xf6d799);
                for(int y=6;y<12;y+=2){Span(4,y,2,0xac7047);Span(8,y,2,0x9c6746);}
                Rect(7,6,1,7,0xb86b43);Rect(7,12,1,4,0xe54833);
                Rect(12,9,3,4,Ink);Dot(13,10,0x3dafac);Stroke(12,8,14,3,Ink,2);Stroke(13,7,15,2,0xf5dc91);
                Start(Bier,0);
                // A low, peat-dark shroud on rush matting, never an upright living figure.
                Span(1,19,14,Ink,115); Rect(1,10,14,9,Ink);Rect(0,11,16,7,Ink);
                for(int y=11;y<18;y+=2) Span(1,y,14,0x8b6036);
                Rect(2,9,6,8,Ink);Rect(1,11,13,6,Ink);
                Rect(3,10,3,5,0x78422e);Span(3,11,3,0xb07543);Span(3,13,2,0x3c2324);
                Rect(6,11,6,5,0x886045);Span(6,11,5,0xc29960);Span(8,15,6,0x664035);
                Stroke(6,15,8,11,0x403331);Stroke(9,15,10,12,0x493636);Span(11,12,2,0xa27751);
                for(int k=0;k<4;k++)
                {
                    Start(Pollard+k,52+k);
                    Shadow();
                    int a=6+N(4);
                    Stroke(2,21,7,17,Ink,3);Stroke(11,21,7,17,Ink,3);
                    Stroke(5,19,a-2,3,Ink,5);Stroke(6,18,a-1,4,0x754730,3);
                    Stroke(6,18,a-1,4,0xcb9050);
                    Stroke(6,13,1,9-k,Ink,3);Stroke(2,9-k,2,5-k,Ink,2);
                    Stroke(6,12,2,8-k,0xae673d);Stroke(2,8-k,2,5-k,0xca995a);
                    Stroke(8,15,13,10+k,Ink,3);Stroke(13,10+k,13,6+k,Ink,3);
                    Stroke(9,14,14,9+k,0x835135);Stroke(14,9+k,14,6+k,0xbe854c);
                    Span(a-1,4,3,0xe4ba71);
                }
            }

            // The ridge turns into the side seam. Keep the dark hem narrow
            // and leave the unoccupied corners transparent on both axes.
            void CanvasWall(int mask,bool torn)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int pale=dusk?0xb2adb1:0xffe7ac, light=dusk?0x8b8294:0xddbf82;
                int mid=dusk?0x665972:0xab8259, shade=dusk?0x43354b:0x714737;
                int band=dusk?0x1f5058:0x1b7069;
                int left=w?0:3,right=e?15:12;
                if(n || s)
                {
                    int top=n?0:7, bottom=s?24:14;
                    Rect(3,top,10,bottom-top,Ink);Rect(4,top,8,bottom-top,shade);
                    Rect(5,top,6,bottom-top,mid);Rect(5,top,3,bottom-top,light);
                    Rect(6,top,1,bottom-top,pale);Rect(9,top,1,bottom-top,band);
                    for(int y=top+3;y<bottom;y+=12) Span(5,y,6,shade);
                }
                if(e || w || !s || !n)
                {
                    for(int x=left;x<=right;x++)
                    {
                        int fold=Math.Abs(x-7);
                        int y=4+fold/5;
                        if(n && x>=3 && x<=12) y=7;
                        int hem=s && x>=3 && x<=12 ? 14 : 20+fold/5;
                        if(torn && x>=5 && x<=8) hem-=6-Math.Abs(x-6)*2;
                        if(!(n && x>=3 && x<=12)) Dot(x,y,Ink);
                        for(int j=y+1;j<hem;j++)
                        {
                            int h=j-y;
                            int cloth=h<3?pale:h<6?light:h<8?band:h<10?mid:shade;
                            if(h>3 && (x==3 || x==12 || x==11 && h>9)) cloth=shade;
                            if(j==hem-1 && (!s || x<3 || x>12)) cloth=Ink;
                            Dot(x,j,cloth);
                        }
                    }
                    if(e && w && !n && !s)
                    {
                        // Shallow catenary, a sewn seam and the weight of the hem.
                        for(int x=0;x<16;x++)
                        {
                            int sag=(x<3 || x>12)?0:(x<5 || x>10)?1:2;
                            Dot(x,7+sag,mid); Dot(x,8+sag,pale);
                            Dot(x,13+sag,band);
                            if(x%3==1) Dot(x,14+sag,light);
                        }
                    }
                    if(!w) Post(2);
                    if(!e) Post(12);
                }
                if(torn)
                {
                    Stroke(6,10,9,13,Ink,2); Stroke(7,9,10,12,pale);
                    Dot(6,13,shade); Dot(8,14,Ink);
                }
                void Post(int x)
                {
                    Rect(x,3,3,19,Ink); Rect(x+1,4,1,17,0xa66c39);
                    Span(x,7,3,0xe4a95b);Span(x,9,3,pale); Dot(x+1,4,0xffd376);
                }
            }
        }
    }
}
