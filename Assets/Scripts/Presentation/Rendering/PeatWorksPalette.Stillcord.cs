using System;

namespace CavesOfOoo.Rendering
{
    // Stillcord's court. The three walks are wear in the turf. They never
    // establish a road, extend a bridge or provide a movement discount.
    internal sealed partial class PeatWorksPalette
    {
        internal const int CourtTurf=CastEnd, CourtFoot=CourtTurf+16,
            CourtStone=CourtFoot+6, CourtTrack=CourtStone+8, CourtWall=CourtTrack+32,
            CourtGate=CourtWall+32, CourtPool=CourtGate+10, CourtShop=CourtPool+20,
            CourtKitchen=CourtShop+20, CourtCart=CourtKitchen+20, CourtCrate=CourtCart+8,
            CourtPost=CourtCrate+2, CourtMat=CourtPost+2, CourtShutter=CourtMat+2,
            CourtGuards=CourtShutter+2, CourtCourier=CourtGuards+2,
            CourtWake=CourtCourier+1, CourtFlowers=CourtWake+8,
            CourtHerbs=CourtFlowers+6, CourtWork=CourtHerbs+4, CourtBake=CourtWork+4,
            CourtVat=CourtBake+6, CourtRange=CourtVat+2, CourtBed=CourtRange+2,
            CourtSeat=CourtBed+1, CourtTable=CourtSeat+1, CourtDesk=CourtTable+1,
            CourtRest=CourtTable+2, CourtWinder=CourtTable+3, CourtHeater=CourtTable+4,
            CourtSkein=CourtHeater+1, CourtBook=CourtSkein+1, CourtPail=CourtBook+1,
            CourtCask=CourtPail+1, CourtChest=CourtCask+1, CourtEnd=CourtChest+1;

        internal static int CourtGrass(int x,int y)
        {
            int noise=PeatWorksRelief.Pattern(x,y);
            if (x>=39 && x<=40 && y<=9 || x==38 && y>=8 && y<=14 ||
                y==6 && x>=34 && x<=38 || y==7 && x>=41 && x<=49)
                return CourtStone+(noise&7);

            // Keep a visibly quieter southern way round the back of the stall.
            if (x==40 && y>=16 && y<=22 || y==22 && x>=41 && x<=51 ||
                x==48 && y==21 || y==21 && x>=27 && x<=31 ||
                x==27 && y>=15 && y<21) return CourtFoot+noise%6;

            int mask=CartWear(x,y);
            return mask==0 ? CourtTurf+(noise&15) : CourtTrack+mask+16*(noise&1);
        }

        private static int CartWear(int x,int y)
        {
            if(y==14 && x>=18 && x<=36) return x==18?2:x==36?12:10;
            if(y==15 && x>=36 && x<=43) return x==36?3:x==43?12:10;
            if(y==16 && x>=43 && x<=48) return x==43?3:x==48?12:10;
            if(x==48 && y>=17 && y<=20) return y==20?1:5;
            return 0;
        }

        internal static int MarketMasonry(int x,int y,int mask)
            => CourtWall+mask+16*(PeatWorksRelief.Pattern(x,y)&1);

        private sealed partial class Painter
        {
            private int CordMint => dusk?0x579b8c:0x97d8ab;
            private int CordDark => dusk?0x1b4f53:0x196464;
            private int CordRed => dusk?0x96434a:0xb54d39;
            private int CordLight => dusk?0xdf8560:0xf09358;
            private int Turf => dusk?0x142d32:0x425736;
            private int Dust => dusk?0x423b3d:0x93734d;

            private void DrawStillcord()
            {
                for(int i=0;i<16;i++)
                {
                    Start(CourtTurf+i,6113+i);
                    StillcordGrass(i);
                    if(i<6)
                    {
                        Start(CourtFoot+i,6245+i);
                        StillcordGrass(0);
                        for(int k=0;k<25;k++)
                        {
                            int x=N(14), y=N(23);
                            Span(x,y,1+N(5),dusk?0x343638:0x706640);
                            if(k%4==0) Span(x,y+1,2,Dust);
                        }
                    }
                    if(i<8)
                    {
                        Start(CourtStone+i,6540+i);
                        StillcordGrass(0);
                        for(int row=0;row<3;row++)
                        {
                            int gap=4+N(9);
                            Paver(-1,row*8,gap,6+N(2));
                            Paver(gap,row*8,16-gap,6+N(2));
                        }
                    }
                    for(int v=0;v<2;v++)
                    {
                        Start(CourtTrack+16*v+i,4860+v*29+i);
                        StillcordGrass(0);
                        Traction(i);
                        Start(CourtWall+16*v+i,4110+v);
                        StillcordWall(i,v);
                    }
                }
                Start(CourtGate,636,5,2); StillcordArch();
                Start(CourtPool,637,4,5); StillcordCistern();
                Start(CourtShop,638,4,5); StillcordCanopy(false);
                Start(CourtKitchen,639,4,5); StillcordCanopy(true);
                Start(CourtCart,640,2,4); StillcordCart();
                Start(CourtCrate,641,2,1); StillcordPacking();
                for(int i=0;i<2;i++)
                {
                    Start(CourtPost+i,642); StillcordPost(i==1);
                    Start(CourtMat+i,643); StillcordMat(i==1);
                    Start(CourtShutter+i,644); StillcordShutter(i==1);
                    Start(CourtGuards+i,645); StillcordGuard(i==1);
                }
                MarketFittings();
                Start(CourtCourier,646); PackCarrier();
                for(int i=0;i<2;i++) for(int k=0;k<4;k++)
                {
                    Start(CourtWake+i*4+k,850+i);
                    Rect(0,0,16,24,water[2]);
                    for(int j=0;j<18;j++) Span(N(15),N(24),1+N(5),water[3]);
                    int phase=(i+k)%4;
                    Span(2+phase,8,4,water[4]);
                    Span(6+phase,10,3,water[phase==1?6:5]);
                    Span(7-phase,18,4,water[4]);
                }
            }

            private void StillcordGrass(int i)
            {
                Rect(0,0,16,24,Turf);
                for(int j=0;j<30;j++)
                    Span(N(16),N(24),1+N(6),dusk?0x183336:0x475b38);
                if(i<10) return;
                int x=3+N(8),y=6+N(16);
                Span(x-2,y+1,7,g[1]);
                bladeRoot=y;
                for(int k=0;k<5;k++)
                {
                    int dy=1+N(4);
                    Rect(x-2+k,y-dy+1,1,dy,g[2]);
                    Dot(x-3+k,y-dy,g[3]);
                }
                if(i==15){Dot(x,y-4,CordLight);Dot(x+2,y-2,CordRed);}
                bladeRoot=-1;
            }

            private void Paver(int x,int y,int w,int h)
            {
                int col=dusk?0x394b50:0x86856b;
                Rect(x+1,y+1,w-1,h,stone[1]);
                Rect(x+1,y,w-1,h,col);
                Span(x+1,y,w-2,dusk?0x536266:0xa5a086);
                Dot(x+1,y,Turf);
                Dot(x+w-1,y+h-1,stone[2]);
                if(N(3)==0) Span(x+2,y+3,2,stone[3]);
            }

            // Distance to the centre line of the worn cart lane. Both
            // wheel tracks bend around the same corners without tile caps.
            private void Traction(int mask)
            {
                for(int y=0;y<24;y++) for(int x=0;x<16;x++)
                {
                    int dx=x-8,dy=y-12;
                    int d=dx*dx+dy*dy;
                    if((mask&(dx<0?8:2))!=0) d=Math.Min(d,dy*dy);
                    if((mask&(dy<0?1:4))!=0) d=Math.Min(d,dx*dx);
                    if(d>56+N(11))continue;
                    int color=d>=46 ? (dusk?0x303736:0x706741) : Dust;
                    if (d==16 && N(10)>0) color=dusk?0x2d2c35:0x674d36;
                    else if(d==9 && N(3)>0) color=dusk?0x534441:0xa78759;
                    else if(N(14)==0) color=dusk?0x493f41:0x9e7a51;
                    Dot(x,y,color);
                }
            }

            private void StillcordWall(int mask,int v)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int a=w?0:1,b=e?16:15,h=s?24:13;
                Rect(0,0,16,24,Ink);
                Rect(a,n?0:1,b-a,h-(n?0:1),stone[2]);
                for(int y=n?0:1;y<h;y++)
                {
                    int shade=(y+v*4)%8;
                    for(int x=a;x<b;x++) Dot(x,y,stone[shade==0?2:N(8)==0?4:3]);
                    if(!w) {Dot(a,y,stone[1]);Dot(a+1,y,stone[4]);}
                    if(!e) Dot(b-1,y,stone[1]);
                }
                if(!n)Span(a,1,b-a,stone[5]);
                if(!s)
                {
                    Rect(a,12,b-a,11,stone[1]);
                    for(int y=14;y<22;y++) if(y!=18)
                    {
                        int joint=(v*5+(y>18?0:8))%16;
                        for(int x=a;x<b;x++)if(x!=joint)
                            Dot(x,y,stone[y==14||y==19?3:2]);
                    }
                    Span(a,11,b-a,stone[5]);Span(a,12,b-a,CordDark);
                    if(v==1) {Span(a+2,10,6,g[2]);Rect(a+2,11,2,3,g[1]);Dot(a+3,11,g[4]);}
                }
            }

            private void StillcordArch()
            {
                // Two solid feet, an open road and one hanging knot.
                foreach(int x in new[]{3,67})
                {
                    Rect(x-1,3,12,19,Ink); Rect(x+1,3,8,18,wood[2]);
                    Rect(x+2,4,2,14,wood[4]); Rect(x+5,6,2,12,wood[3]);
                    Rect(x-2,18,14,6,stone[0]); Rect(x-1,19,12,3,stone[3]);
                    Span(x-1,18,12,stone[5]);Rect(x+1,11,8,3,CordMint);
                    Span(x+1,12,8,CordDark);
                }
                for(int x=0;x<80;x++)
                {
                    int y=2+Math.Min(4,Math.Abs(40-x)/8);
                    Rect(x,y,1,8,Ink); Dot(x,y+1,Brass);
                    Dot(x,y+2,wood[3]); Dot(x,y+3,wood[2]); Dot(x,y+4,CordDark);
                    Dot(x,y+5,CordMint);
                }
                for(int x=15;x<68;x+=7)
                {
                    int y=10+N(4);
                    Rect(x,y-2,2,6,wood[1]);Rect(x-1,y+2,4,6,Ink);
                    Rect(x,y+2,2,5,x%2==1?CordRed:CordDark);
                    Span(x,y+2,2,Brass);Dot(x,y+5,CordMint);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Stroke(40,6,40+side*6,12,wood[1],2);
                    Stroke(40+side*6,12,40,20,Brass,2);
                    Stroke(40+side*4,18,40+side*4,28,CordRed,2);
                    Dot(40+side*4,28,Brass);
                }
                Rect(38,10,5,6,Brass);Rect(39,11,3,4,CordDark);
                Rect(39,20,3,8,wood[1]);Span(39,24,3,Brass);
            }

            private void StillcordCistern()
            {
                // Octagonal stone ring and bronze draw gear. Cut corners
                // match the four missing tiles of the blocking footprint.
                for(int y=0;y<120;y++)
                {
                    int edge=y<24 ? 16+Math.Max(0,9-y) :
                        y<32 ? 32-y : y<87 ? 1 :
                        y<96 ? y-86 : 16+Math.Max(0,y-110);
                    for(int x=edge;x<64-edge;x++)
                    {
                        int d=Math.Min(x-edge,63-edge-x);
                        int ink=stone[2];
                        if(y<9)ink=stone[4];
                        if(y>83)ink=stone[y>114?1:(y/6)%2==0?2:3];
                        if(d==0||y==0||y==119)ink=Ink;
                        else if(d==1 || y==1 || y==83)ink=stone[5];
                        else if((d<9 || y>85) && (y%7==0 || (x+y/7*6)%17==0))ink=stone[1];
                        else if(N(11)==0) ink=stone[3];
                        Dot(x,y,ink);
                    }
                }
                for(int y=8;y<=94;y++)
                {
                    int edge=y<24 ? 21 : y<36 ? 36-y+9 : y<78 ? 8 : 8+(y-78)*3/4;
                    Span(edge-2,y,68-edge*2,stone[5]);Span(edge,y,64-edge*2,stone[1]);
                    if(y is <13 or >89)continue;
                    Span(edge+1,y,62-edge*2,CordDark);
                    Span(edge+2,y,60-edge*2,water[y<19||y>86 ? 1:2]);
                    if(y%5==1)Span(edge+3+N(8),y,3+N(4),water[4]);
                }
                for(int x=7;x<=51;x+=44)
                {
                    Rect(x-1,29,8,23,Ink);Rect(x,29,6,21,wood[2]);
                    Rect(x+1,30,2,20,wood[4]);Span(x,43,6,Brass);
                }
                Rect(4,30,56,6,Ink);Rect(5,31,54,3,wood[3]);Span(7,31,50,wood[5]);
                for(int x=25;x<=37;x+=2)
                {
                    Rect(x-1,28,3,11,wood[1]);Rect(x,29,1,9,wood[5]);
                }
                Rect(38,34,1,10,Brass);Rect(35,40,7,6,Ink);Rect(36,41,5,4,wood[4]);
                Span(35,42,7,stone[2]);Span(36,41,5,Brass);
                Rect(27,95,10,19,stone[0]);Rect(28,95,8,18,CordDark);
                Span(28,98,8,CordMint); Rect(30,102,4,5,Bronze);Span(30,102,4,Brass);
                for(int i=0;i<22;i++)
                {
                    int x=i%2==0?3+N(9):51+N(9),y=40+N(44);
                    Span(x,y,3,g[1]);Dot(x+1,y,g[3]);
                }
            }

            private void StillcordCanopy(bool food)
            {
                int w=food?48:64, hem=food?66:57, table=food?90:76;
                int cloth=food?CordRed:CordDark,light=food?CordLight:wood[4];
                // Leave the vendor's standing place and both approaches open.
                Rect(2,4,w-4,table+13,Ink);
                Rect(4,7,w-8,table+7,wood[1]);
                Rect(4,hem,w-8,table-hem,wood[0]);
                for(int x=0;x<w;x++)
                {
                    int fold=x%8;
                    int lip=hem-(Math.Abs(fold-4)/2);
                    int a=x%16<8?cloth:light;
                    if(fold==0)a=food?0x7b3034:0x124344;
                    int top=2+Math.Abs(x-w/2)/5;
                    Rect(x,top,1,lip+4-top,Ink);
                    Rect(x,top+2,1,lip-top,a);
                    Dot(x,top+1,wood[5]); Dot(x,lip-2,Brass);
                    Dot(x,lip-5,wood[1]); Dot(x,lip-6,wood[4]);
                    if(fold==2)Rect(x,top+5,1,lip-top-16,x%16<8?light:wood[5]);
                }
                for(int x=2;x<w;x+=w-9)
                {
                    Rect(x,hem,5,table-hem+13,Ink);Rect(x+1,hem,3,table-hem+10,wood[3]);
                    Rect(x+1,hem+2,1,table-hem+6,wood[5]);Span(x,hem+3,5,Brass);
                }
                for(int y=19;y<=hem-12;y+=17)
                {
                    Span(0,y,w,wood[1]);Span(0,y+1,w,wood[4]);Dot(4,y,Brass);
                    Dot(w-4,y,Brass);
                }
                Rect(1,table,w-2,15,Ink);Rect(2,table+1,w-4,11,wood[2]);
                Span(1,table+1,w-2,wood[5]); Span(2,table+5,w-4,wood[1]);
                for(int x=6;x<w-7;x+=12)
                {
                    Rect(x,table-5,10,5,wood[2]);Span(x,table-4,10,wood[5]);
                    for(int i=0;i<4;i++)
                    {
                        int j=x+2*i,y=table-6-N(3);
                        Rect(j,y,3,3,food?CordRed:g[3]);Dot(j,y,food?Brass:g[5]);
                    }
                }
                if(food)
                {
                    Rect(7,104,34,11,Ink);Rect(8,105,32,8,wood[2]);
                    for(int i=0;i<4;i++)Span(10+i*8,107,5,wood[4]);
                    for(int x=49;x<=58;x+=9)
                    {
                        Rect(x,26,5,44,Ink);Rect(x+1,27,3,42,wood[3]);
                        Rect(x+2,30,1,37,wood[5]);Span(x,62,5,Brass);
                    }
                    Rect(48,28,16,8,CordRed);Span(48,29,16,Brass);
                }
                else
                {
                    Rect(49,96,14,18,Ink);Rect(50,97,12,15,wood[2]);
                    Rect(51,97,10,11,cloth);Span(51,99,10,Brass);
                    Rect(54,101,4,4,light);
                }
            }

            private void StillcordCart()
            {
                Rect(20,5,8,22,Ink);Rect(21,6,6,21,wood[3]);Span(21,9,6,Brass);
                Rect(3,24,26,48,Ink);Rect(5,25,22,43,wood[2]);
                for(int x=6;x<26;x+=4)Rect(x,25,1,42,wood[4]);
                for(int x=0;x<32;x+=26)
                {
                    Rect(x,37,6,25,Ink);Rect(x+1,38,4,22,stone[2]);
                    Rect(x+1,45,3,5,Bronze);
                }
                Rect(4,48,24,5,wood[1]);Span(4,48,24,wood[5]);
                for(int x=7;x<22;x+=5)
                {
                    Rect(x,26,4,36,wood[3]);Rect(x,26,1,36,wood[5]);
                    Span(x,26,4,wood[6]);Span(x,58,4,wood[1]);
                }
                Rect(6,33,19,3,CordDark);Span(6,34,19,CordMint);
                Rect(6,51,19,3,CordDark);Span(6,52,19,CordMint);
                Rect(18,67,4,18,Ink);Rect(19,67,2,16,wood[4]);
                Rect(26,67,4,18,Ink);Rect(27,67,2,16,wood[4]);
            }

            private void StillcordPacking()
            {
                for(int i=0;i<2;i++)
                {
                    int x=16*i,y=5+i*3;
                    Rect(x,y,16,22-y,Ink);Rect(x+1,y+1,14,20-y,wood[2]);
                    for(int k=y+1;k<21;k+=4) Span(x+1,k,14,wood[3]);
                    Stroke(x+1,y+1,x+14,20,wood[5]);Stroke(x+1,20,x+14,y+1,wood[4]);
                    Span(x+1,y+1,14,Brass);
                }
            }

            private void StillcordPost(bool fish)
            {
                Rect(6,5,4,16,Ink);Rect(7,5,2,15,wood[3]);
                Span(4,20,8,Ink);Span(5,19,6,wood[4]);
                Rect(0,3,16,12,Ink); Rect(1,4,14,10,wood[2]);
                Span(1,4,14,wood[5]);Rect(2,5,12,8,fish?CordDark:wood[1]);
                if(fish)
                {
                    Span(7,7,4,CordMint);Rect(5,8,7,3,CordMint);
                    Span(6,11,4,CordMint);Dot(10,9,Ink);
                    Stroke(3,7,5,9,Brass);Stroke(3,11,5,9,Brass);
                }
                else
                {
                    Rect(5,8,6,4,Brass);Span(6,12,4,Brass);
                    Span(5,9,4,CordLight);Span(6,10,3,CordRed);
                    Stroke(4,5,7,7,CordMint,2);Stroke(11,5,8,7,g[5],2);
                }
            }

            private void StillcordMat(bool lifted)
            {
                Rect(1,5,14,14,wood[0]);Rect(2,6,12,12,lifted?CordDark:wood[2]);
                for(int y=7;y<=17;y+=8)
                {
                    Span(2,y,12,lifted?CordMint:wood[5]);
                    for(int x=2;x<=13;x+=3) Rect(x,y==7?4:16,1,3,wood[4]);
                }
                Stroke(5,12,8,9,Brass);Stroke(8,9,11,12,Brass);
                Span(6,13,5,wood[1]);
            }

            private void StillcordShutter(bool open)
            {
                foreach(int x in new[]{0,13})
                {
                    Rect(x,2,3,21,Ink);Rect(x+1,3,1,19,wood[4]);
                    Span(x,5,3,Brass);Span(x,19,3,Bronze);
                }
                if(open)
                {
                    Rect(3,3,2,16,wood[1]);Rect(4,4,1,14,CordDark);
                    Span(2,21,12,wood[2]);Dot(4,13,Brass);
                    return;
                }
                Rect(3,2,10,21,wood[1]);
                for(int x=3;x<13;x+=3) Rect(x,3,2,18,wood[3]);
                for(int y=5;y<=18;y+=13){Span(2,y,12,Ink);Span(2,y+1,12,wood[5]);}
                Rect(5,7,6,6,CordDark);Span(6,8,4,CordMint);
                Rect(10,13,2,2,Brass);
            }


            private void MarketFittings()
            {
                Start(CourtFlowers,917,3,2);
                Rect(19,2,10,35,Ink);Rect(20,3,8,28,wood[3]);
                Span(16,5,16,wood[5]);Rect(21,7,6,10,CordDark);Span(21,14,6,CordMint);
                for(int i=0;i<12;i++) {int x=18+N(12),y=10+N(16);Span(x,y,4,g[2]);Dot(x,y,g[4]);}
                Boxes(48,35);
                Start(CourtHerbs,918,2,2);
                Boxes(32,13);
                // The planter's interaction point is in front, in the lane.
                // The two planted boxes are the only cells that stop feet.
                Rect(18,24,12,6,wood[1]);Span(18,24,12,wood[4]);Span(20,26,8,g[3]);

                Start(CourtWork,921,2,2);
                for(int x=3;x<28;x+=21)
                {
                    Rect(x,22,5,23,Ink);Rect(x+1,32,3,11,wood[3]);
                    Span(x,39,5,Brass);
                }
                Rect(0,4,32,30,Ink);
                for(int y=5;y<33;y+=7)
                {
                    Rect(1,y,30,6,wood[3]);Span(1,y,30,wood[5]);
                    Span(8+N(13),y+4,6,wood[2]);Dot(3,y+2,stone[4]);Dot(28,y+2,stone[4]);
                }
                for(int x=4;x<=24;x+=5) {Rect(x,10,3,16,wood[1]);Rect(x+1,9,2,15,wood[6]);}
                Span(3,14,25,CordDark);Span(3,15,25,CordMint);

                Start(CourtBake,924,2,3);
                Rect(11,0,10,18,Ink);Rect(12,1,8,16,stone[3]);
                Span(8,1,16,stone[1]);Span(8,2,16,stone[5]);
                for(int y=9;y<62;y++)
                {
                    int edge=y>=31?1:Math.Max(1,(32-y)*(32-y)/40);
                    Span(edge-1,y,34-2*edge,Ink);
                    for(int x=edge;x<32-edge;x++)
                    {
                        int k=(y-9)%6;
                        bool gap=k==0 || (x+y/6*6)%12==1;
                        int c=gap ? wood[1] : k==1 ? wood[5] : y>=44 ? wood[2] : wood[3];
                        Dot(x,y,c);
                    }
                }
                for(int y=30;y<50;y++)
                {
                    int rim=y<39?(39-y)*(39-y)/12:0;
                    Span(3+rim,y,26-2*rim,stone[2]); Span(5+rim,y,22-2*rim,stone[4]);
                    if(y>32)Span(7+rim,y,18-2*rim,Ink);
                }
                Rect(0,49,32,6,stone[1]);Span(1,49,30,stone[5]);Span(1,50,30,stone[3]);
                Rect(2,61,28,8,Ink);
                for(int x=4;x<28;x+=6)
                {
                    Rect(x,58,5,9,wood[1]);Span(x,58,4,wood[4]);Span(x+1,61,3,wood[3]);
                }
                Start(CourtVat,925,1,2);
                Rect(1,2,14,42,Ink);
                for(int x=2;x<14;x+=3) {Rect(x,6,2,36,wood[2]);Rect(x,7,1,34,wood[4]);}
                for(int y=7;y<43;y+=15){Rect(1,y,14,4,Ink);Span(1,y,14,stone[5]);Span(1,y+1,14,stone[3]);}
                Span(2,2,12,wood[5]);Span(3,4,10,wood[2]);
                Start(CourtRange,926,2,1);
                Rect(0,5,32,17,Ink);Rect(1,6,30,13,stone[2]);
                for(int x=3;x<31;x+=15)
                {
                    Rect(x,1,10,10,Ink);Span(x-1,3,12,stone[4]);
                    Span(x+2,1,6,Brass);Rect(x+2,5,5,4,stone[1]);
                    Rect(x,13,11,6,Ink);Span(x,12,11,stone[4]);Span(x+2,17,7,wood[3]);
                }
                Lodgings();
            }

            private void Boxes(int w,int edge)
            {
                Rect(0,edge-1,w,12,Ink);Rect(1,edge,w-2,9,wood[2]);
                Span(1,edge,w-2,wood[5]);Span(1,edge+6,w-2,wood[1]);
                for(int x=2;x<w;x+=7)
                {
                    Rect(x,edge,2,9,wood[3]);Dot(x,edge+2,Brass);
                }
                for(int x=1;x<w-2;x+=2)
                {
                    int h=3+N(8);
                    Rect(x,edge-h,2,h,g[1]);Span(x-1,edge-h,4,g[3]);
                    Dot(x,edge-h-1,g[5]);
                    if(N(2)==1) {Rect(x,edge-h-2,2,2,CordLight);Dot(x,edge-h-2,Brass);}
                }
            }

            private void Lodgings()
            {
                Start(CourtBed,927);
                Rect(1,1,14,22,Ink);Rect(2,2,12,19,wood[2]);
                Rect(3,4,10,15,CordDark);Rect(4,3,8,5,wood[5]);Span(4,3,8,wood[6]);
                Span(3,9,10,CordMint);Rect(4,11,2,7,g[1]);Span(3,17,10,CordMint);
                Span(2,20,12,wood[4]);Dot(2,2,Brass);Dot(13,2,Brass);
                Start(CourtSeat,928);
                Rect(4,13,2,8,Ink);Rect(10,13,2,8,Ink);
                Rect(2,8,12,8,Ink);Rect(3,9,10,5,wood[3]);Span(3,9,10,wood[5]);Span(4,12,8,wood[2]);
                for(int i=0;i<4;i++)
                {
                    Start(CourtTable+i,931+i);
                    Rect(1,10,3,12,Ink);Rect(12,10,3,12,Ink);
                    Rect(0,5,16,12,Ink);Rect(1,6,14,8,wood[3]);Span(1,6,14,wood[5]);
                    Span(1,11,14,wood[2]);Span(1,15,14,wood[4]);
                    if(i==0) {Rect(3,7,6,5,stone[4]);Span(4,8,4,CordRed);Rect(10,6,3,5,wood[1]);}
                    if(i==1) {Rect(4,5,7,8,wood[6]);Span(5,7,5,wood[2]);Span(5,9,4,wood[2]);Dot(10,11,CordRed);}
                    if(i==2) {Rect(0,3,16,6,wood[1]);Span(0,3,16,wood[4]);Span(1,6,14,CordDark);}
                    if(i==3) {Rect(3,1,3,11,wood[1]);Rect(11,1,3,11,wood[1]);for(int y=3;y<=9;y+=3) Span(2,y,12,Brass);}
                }
                Start(CourtHeater,935);
                Rect(5,0,6,12,Ink);Rect(6,1,3,8,stone[3]);Rect(0,6,16,16,Ink);
                Rect(1,7,14,12,stone[2]);Span(1,7,14,stone[5]);Rect(3,12,10,7,Ink);Span(4,11,8,stone[4]);
                Span(4,17,8,wood[3]);Span(1,19,14,stone[3]);
                Start(CourtSkein,936);
                for(int y=5;y<19;y+=4)
                {
                    Rect(2,y,12,5,wood[1]);Span(3,y,10,wood[5]);Span(3,y+2,10,wood[3]);
                    Span(5,y+2,6,Ink);
                }
                Rect(3,5,2,14,CordDark);Span(3,6,2,CordMint);
                Start(CourtBook,937);
                Rect(0,1,16,22,Ink);Rect(1,2,14,19,wood[2]);
                for(int y=3;y<=13;y+=9)
                {
                    Span(1,y-1,14,wood[5]);
                    for(int x=2;x<=12;x+=3)
                    {
                        Rect(x,y,2,7,x==11?CordDark:x==5?CordRed:wood[4]);
                        Span(x,y+2,2,x==11?CordMint:Brass);
                    }
                }
                Start(CourtPail,938);
                Rect(3,6,10,14,Ink);Rect(4,7,8,6,stone[2]);Rect(5,12,6,7,wood[3]);
                Span(4,12,8,stone[4]);Span(4,17,8,stone[3]);Dot(4,13,Brass);
                Start(CourtCask,939);
                Rect(0,6,16,13,Ink);Rect(1,7,14,11,wood[2]);Span(1,9,14,wood[4]);
                Span(1,14,14,wood[3]);Rect(2,7,2,11,stone[3]);Rect(11,7,2,11,stone[3]);
                Start(CourtChest,940);
                Rect(0,5,16,16,Ink);Rect(1,6,14,13,wood[2]);Span(1,6,14,wood[5]);Span(1,12,14,Ink);
                Rect(2,6,2,13,stone[3]);Rect(12,6,2,13,stone[3]);Rect(6,11,4,5,Brass);Dot(7,13,Ink);
            }

            private void StillcordGuard(bool captain)
            {
                int cloth=captain?CordRed:CordDark, trim=captain?Brass:CordMint;
                Span(2,22,12,Ink,155);
                Rect(3,16,4,6,Ink);Rect(9,16,4,6,Ink);
                Rect(3,8,10,10,Ink);Rect(4,9,8,8,cloth);
                Rect(2,10,12,5,Ink);Rect(3,10,10,3,stone[3]);
                Span(4,10,8,stone[5]);Span(4,15,8,wood[1]);Dot(8,15,Brass);
                Stroke(captain?11:4,9,captain?5:10,16,trim,2);
                Rect(4,2,8,8,Ink);Rect(5,4,6,4,wood[captain?3:4]);
                Dot(6,6,Ink);Dot(9,6,Ink);Span(4,7,8,cloth);Span(5,8,6,trim);
                Rect(4,2,8,3,stone[2]);Span(5,2,6,stone[5]);Span(3,4,10,trim);
                if(captain)
                {
                    Rect(7,0,2,4,CordRed);
                    Rect(0,5,2,17,Ink);Rect(1,6,1,15,wood[4]);Rect(0,2,2,4,stone[5]);
                }
                else
                {
                    Rect(11,13,5,6,Ink);Rect(12,14,3,4,Bronze);
                    Span(11,16,5,CordMint);Span(11,18,5,Brass);
                }
            }
        }
    }
}
