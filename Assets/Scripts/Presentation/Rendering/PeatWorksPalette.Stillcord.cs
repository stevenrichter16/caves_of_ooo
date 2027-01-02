using System;
using CavesOfOoo.Core;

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
            CourtCourier=CourtShutter+2,
            CourtWake=CourtCourier+1, CourtFlowers=CourtWake+8,
            CourtHerbs=CourtFlowers+6, CourtWork=CourtHerbs+4, CourtBake=CourtWork+4,
            CourtVat=CourtBake+6, CourtRange=CourtVat+2, CourtBed=CourtRange+2,
            CourtSeat=CourtBed+1, CourtTable=CourtSeat+1, CourtDesk=CourtTable+1,
            CourtRest=CourtTable+2, CourtWinder=CourtTable+3, CourtHeater=CourtTable+4,
            CourtSkein=CourtHeater+1, CourtBook=CourtSkein+1, CourtPail=CourtBook+1,
            CourtCask=CourtPail+1, CourtChest=CourtCask+1, CourtCrest=CourtChest+1, CourtBridge=CourtCrest+1,
            CourtVerge=CourtBridge+6, CourtFlags=CourtVerge+24,
            CourtEnd=CourtFlags+12;

        internal static int MarketFloor(int x,int y)
        {
            int stone=PeatWorksRelief.Pattern(x,y)%4;
            // Broad grey flags under the watch and archive. The family
            // houses have warmer seams and a row of worn inlay at the sill.
            bool sill=y==12 && x>=30 && x<=32 || y==19 && (x==30 || x==31 || x==51 || x==52);
            return CourtFlags+(sill?8:y>6 ? 4:0)+stone;
        }

        internal static int MarketBoard(int x,int y,int mask)
        {
            if (x>=23 && x<=25 && y>=13 && y<=14
                && mask==((x==23?2:x==24?10:8) | (y==13?4:1)))
                return CourtBridge+3*(y-13)+x-23;
            return BoardFrame(MorrowfastSceneRuntime.ZoneID,x,y,mask);
        }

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
            if (mask!=0) return CourtTrack+mask+16*(noise&1);

            // Long broken ledges of flush shingle. None of these little
            // markings grows above a boot or takes on a collectible's rim.
            bool apron = x>=36 && x<=45 && (y>=8 && y<10 || y==14) ||
                x>=43 && x<=44 && y>=10 && y<14 ||
                x>=41 && x<=43 && y>=18 && y<=21 ||
                x>=35 && x<=36 && y>=5 && y<9;
            if(apron && (noise&3)!=0) return CourtFoot+noise%6;
            int strip=PeatWorksRelief.Pattern((x+1+noise%2)/4,(y+(noise>>3&1))/3);
            bool outlying=x<27 || x>=53 || y>21;
            if(outlying)
            {
                // Broken islands of grit next to the bank and on the high
                // eastern margin. Preserve stretches of quiet grass.
                int bend = (x<27 ? x-21 : x-55);
                int dy=y<12?y-4:y-20;
                int ledge=2*bend+dy;
                bool gravel=ledge*ledge+5*dy*dy<56+noise*2 || x>=61 && x<=73 &&
                    2*(x-68)*(x-68)+6*(y-12)*(y-12)<26+noise;
                if(gravel && (noise&3)!=0 || strip==12 && noise<16)
                    return CourtVerge+(noise&7);
            }
            if ((strip&7)==1 || y==5 && x>40 && x<=44 || outlying && strip%5==1 && noise<17)
                return CourtVerge+8+(noise&7);
            if ((strip&3)==0 || outlying && (strip%5==2 || x>=22 && x<=26))
                return CourtVerge+16+(noise&7);
            return CourtTurf+(noise&15);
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
            private int Turf => dusk?0x13272c:0x37452a;
            private int CordClay => dusk?0x273039:0x544934;
            private int CordEarth => dusk?0x1e242e:0x403625;
            private int Dust => dusk?0x38333e:0x765b3e;

            private void DrawStillcord()
            {
                for(int i=0;i<16;i++)
                {
                    Start(CourtTurf+i,6113+i);
                    StillcordGrass(i);
                    if(i<6)
                    {
                        Start(CourtFoot+i,6245+i);
                        StillcordGrass(i);
                        for(int k=0;k<17;k++)
                        {
                            int x=N(13),y=N(22);
                            Span(x,y,2+N(4),k%3==0?CordClay:CordEarth);
                            if(k%4==0)Span(x,y-1,2,Dust);
                        }
                        if(i!=4) Paver(1+N(3),N(7),7+N(3),4+N(2));
                        if(i==1||i==4||i==5) Paver(4+N(4),13+N(6),5+N(3),4);
                    }
                    if(i<8)
                    {
                        Start(CourtStone+i,6540+i);
                        StillcordGrass(i);
                        // Clusters of river stones bedded in the earth.
                        for(int edge=0;edge<24;edge++)
                            Span(N(4),edge,11+N(4),N(5)==0?CordClay:CordEarth);
                        int split=5+N(5);
                        int h=6+N(4);
                        if(i==2 || i==4) Paver(1,0,14,h);
                        else
                        {
                            Paver(0,0,split,h-1);
                            Paver(split,0,16-split,h);
                        }
                        int cut=5+N(6);
                        if (i==1 || i==5 || i==7) Paver(1,h-1,14,8);
                        else
                        {
                            Paver(cut,h,16-cut,7);
                            Paver(i==3 ? 2:0,h-1,cut,8);
                        }
                        if(i%3==0)Paver(2,h+7,13,15-h);
                        else
                        {
                            int mid=6+N(4);
                            Paver(1,h+7,mid-1,16-h);
                            Paver(mid,h+7,16-mid,16-h);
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
                StillcordVerge();
                Start(CourtBridge,635,3,2);
                // Boards run across the walking direction. The high rail
                // carries the new lashings. Keep the near rim light enough
                // against a moving heel.
                for(int x=0;x<48;x+=6)
                {
                    Rect(x,4,6,40,wood[1]);Rect(x+1,5,5,39,wood[3]);
                    Rect(x+1,5,1,38,wood[4]); Rect(x+3,8+N(7),1,7,wood[2]);
                    Rect(x+1,25+N(4),3,6+N(5),wood[4]);Rect(x+2,23,2,6,wood[3]);
                    Span(x+3,15+N(5),2,wood[2]);
                    Rect(x+4,33+N(4),1,3,wood[2]);
                    Dot(x+3,6,wood[1]); Dot(x+3,41,wood[1]);
                }
                Span(0,3,48,Ink);Span(0,4,48,wood[5]);Span(0,43,48,wood[5]);
                Span(0,44,48,wood[3]);Span(0,45,48,wood[2]);Span(0,46,48,Ink);
                for(int x=0;x<48;x++)
                {
                    int h=x<9||x>=39?0:x<16||x>=32?1:2;
                    Dot(x,h,wood[4]); Dot(x,h+1,wood[1]);
                }
                for(int x=0;x<48;x+=44)
                {
                    Rect(x,0,4,8,Ink);Rect(x+1,1,2,6,wood[2]);
                    Span(x,2,4,CordMint);Span(x,3,4,CordDark);
                    Rect(x,39,4,8,Ink);Rect(x+1,40,2,5,wood[2]);
                    Span(x,41,4,wood[5]);Span(x,42,4,CordDark);Span(x,43,4,CordMint);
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
                }
                MarketFittings();
                Start(CourtCrest,645); BulbCrest();
                Start(CourtCourier,646); PackCarrier();
                for(int i=0;i<2;i++) for(int k=0;k<4;k++)
                {
                    Start(CourtWake+i*4+k,850+i);
                    StillWaterStrip(16+i*16,48,16,24,k);
                }
            }

            private void StillcordVerge()
            {
                for(int i=0;i<24;i++)
                {
                    Start(CourtVerge+i,5065+i);
                    StillcordGrass(i%10);
                    int olive=dusk?0x202e32:0x4a4b2a;
                    int umber=dusk?0x0e2227:0x2c3720;
                    int color=i<8?CordClay:i<16?olive:umber;
                    int x=4+N(8), y=8+N(9);
                    for(int k=0;k<19;k++)
                    {
                        int l=x-8+N(12),h=y-8+N(15),w=3+N(7);
                        Span(l,h,w,color);Span(l+1,h+1,w-2,color);
                    }
                    if(i<8)
                    {
                        // Flat chips, eroding into silt.
                        for(int n=0;n<8;n++)
                        {
                            int l=x+N(15)-7,h=y+N(14)-7;
                            if(n>4 && i%3==0) continue;
                            Span(l,h,3,CordEarth);Span(l,h-1,2,Slate(3));
                        }
                        Paver(x-4,y-5,6+N(4),4+N(2));
                        if(i%3==0)Paver(x-2,y+1,6,4);
                    }
                    else
                    {
                        int leaf=dusk?0x213937:0x596329;
                        for(int k=0;k<4;k++)
                        {
                            int l=x+N(10)-5,h=y-5+N(10);
                            Span(l-1,h+1,4,umber);
                            Span(l-1,h,3,leaf);
                            Dot(l-1,h-1,leaf);
                        }
                        if(i==9 || i==11 || i==15 || i==23)
                        {
                            bladeRoot=y;
                            for(int k=-3;k<=3;k+=3)
                            {
                                int h=y-2-N(4);
                                Stroke(x+k,y,x+k-1,h,leaf);
                                Span(x+k-1,h-1,2,i==23?CordRed:dusk?0x78816a:0xbf8339);
                                Dot(x+k-1,h-2,dusk?0x939480:0xeac673);
                            }
                            bladeRoot=-1;
                        }
                    }
                }
                for(int i=0;i<12;i++)
                {
                    Start(CourtFlags+i,5163+i);
                    int seam=dusk?0x191824:0x403331;
                    int mid=dusk?0x393846:i<4?0x686055:0x735942;
                    int light=dusk?0x4e4956:i<4?0x837864:0x907254;
                    int dark=dusk?0x2e2a34:i<4?0x585048:0x5e4939;
                    Rect(0,0,16,24,seam);
                    for(int y=0;y<24;y+=12)
                    {
                        int l=y==0?0:6;
                        int baseColor=N(4)==0?dark:mid;
                        Rect(0,y,16,11,baseColor);
                        Span(0,y,16,light);Span(0,y+10,16,dark);
                        Rect(l,y,1,11,seam);Rect(l+1,y+1,1,6,light);
                        for(int k=0;k<3;k++)
                        {
                            int x=N(11), h=y+2+N(7);
                            Span(x,h,2+N(3),dark);
                            if(k==1)Span(x+1,h-1,2,mid);
                        }
                        Dot(l+1,y,baseColor);
                    }
                    if(i<8) continue;
                    Span(0,16,16,seam);Span(0,17,16,CordDark);
                    Span(0,18,16,dark);Span(0,19,16,light);
                    Span(0,20,16,seam);
                    for(int x=0;x<16;x+=8)
                    {
                        Span(x+2,18,3,light);
                        Dot(x+3,17,i==10?dark:light);
                    }
                }
            }

            private void StillcordGrass(int i)
            {
                Rect(0,0,16,24,Turf);
                // Keep the foot of a work site still. Only the tips respond to wind.
                int deep=dusk?0x102128:0x2e3a26, warm=dusk?0x182d31:0x424b2b;
                for(int k=0;k<10;k++)
                {
                    int x=N(16),y=N(24),c=k%3==1?deep:warm;
                    Span(x,y,2+N(5),c);
                    Span(x-2,y+1,2+N(4),c);
                }
                if(i<10)return;
                int u=3+N(9),v=6+N(14);
                int lit=dusk?0x29413c:0x636633;
                Span(u-1,v,5,deep);
                Span(u-3,v+1,4,deep);
                Span(u-2,v-1,3,lit);
                Dot(u-3,v,lit);
                if(i<12)return;
                bladeRoot=v;
                Rect(u,v-2,2,2,g[2]);
                Dot(u-1,v-3,g[3]);
                Dot(u+1,v-1,g[3]);
                Stroke(u,v,u+2,v-3,g[2]);
                if (i==12 || i==15)
                {
                    Span(u+1,v-4,2,g[4]);
                    Dot(u-1,v-3,i==12?wood[4]:CordRed);
                    Dot(u-3,v-4,lit);
                }
                bladeRoot=-1;
            }

            private void Paver(int x,int y,int w,int h)
            {
                int baseColor=N(3);
                int mid=dusk?baseColor==0?0x363b47:baseColor==1?0x303542:0x303940
                    :baseColor==0?0x77634e:baseColor==1?0x695846:0x70604f;
                int lip=dusk?0x434656:0x8c775c;
                int a=1+N(2),b=1+N(2);
                for(int j=0;j<h;j++)
                {
                    int l=j==0?a:j==h-1?b:0;
                    int r=j==0?b:j==h-1?a:0;
                    int count=w-l-r-1;
                    Span(x+l,y+j,count,j==0?lip:j==h-1?CordClay:mid);
                }
                Span(x+1,y+1,a,lip);
                if(N(5)<2)Span(x+w/2,y+h/2,2,baseColor==0?CordClay:lip);
                if(N(5)==1)Dot(x,y+h-2,g[2]);
            }

            private void Traction(int mask)
            {
                // Scuffs are interrupted where a wheel has ridden over gravel.
                // The two worn bands follow curves through the right-angle bends.
                for (int y=0;y<24;y++) for (int x=0;x<16;x++)
                {
                    int dx=x-8,dy=y-12;
                    int d=dx*dx+dy*dy;
                    if((mask&(dx<0?8:2))!=0) d=Math.Min(d,dy*dy);
                    if((mask&(dy<0?1:4))!=0) d=Math.Min(d,dx*dx);
                    if(mask is 3 or 6 or 9 or 12)
                    {
                        // A wheel turns an arc. Never saw-cut a square elbow.
                        int u=8-((mask&2)!=0?dx:-dx);
                        int v=8-((mask&4)!=0?dy:-dy);
                        if(v>=0 && u>=0)
                        {
                            int r=(int)Math.Round(Math.Sqrt(u*u+v*v))-8;
                            d=r*r;
                        }
                    }
                    if(d>30+N(42))continue;
                    int color=d>31 ? CordClay : N(15)==0 ? CordClay : Dust;
                    if(d==16 && N(6)>0) color=dusk?0x292733:0x58432f;
                    else if(d==9 && N(4)>0) color=dusk?0x423841:0x886743;
                    else if(d<29 && N(35)==0) color=dusk?0x403941:0x93714b;
                    Dot(x,y,color);
                }
                if(N(3)==1)Paver(3+N(6),7+N(6),5,4);
            }

            // Heavy capped stone. The wall top continues across exposed joins,
            // an open end has one vertical seam of reflected light.
            private int Slate(int value) => value switch
            {
                0 => dusk?0x101825:0x211d23,
                1 => dusk?0x1b2330:0x393036,
                2 => dusk?0x303342:0x56474a,
                3 => dusk?0x444556:0x766459,
                4 => dusk?0x585c6c:0x9d876c,
                5 => dusk?0x787d87:0xc5ad82,
                _ => dusk?0xaab3b0:0xe4cb91
            };

            private void Coping(int x,int y,int width,int height,int lit)
            {
                Rect(x,y,width-1,height-1,Slate(lit));
                Span(x+1,y,width-3,Slate(lit+1));
                Span(x+1,y+1,1+N(2),Slate(lit+1));
                Span(x+1,y+height-2,width-2,Slate(lit-1));
                Rect(x+width-2,y+1,1,height-2,Slate(lit-1));
                Dot(x,y,Slate(1));
                Dot(x+width-2,y,Slate(1));
                Dot(x,y+height-2,Slate(1));
                if(width>5)
                {
                    Dot(x+1,y,Slate(lit+2));
                    if(N(4)==1)Span(x+3,y+2,2,Slate(lit-1));
                }
            }

            private void StillcordWall(int mask,int v)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int a=w?0:1,b=e?16:15;
                int width=b-a+(e?0:1);
                Rect(0,0,16,24,Slate(0));
                if(!s)
                {
                    // Shadow under the projecting course. Stone faces are cooler.
                    int cut=v==0?6:10;
                    Coping(a,14,cut-a,5,2);
                    Coping(cut,14,b-cut,5,2);
                    Coping(a,19,width,5,2);
                }
                if(s)
                {
                    int start=n?0:1;
                    Coping(a,start,width,8-start,v==1?3:4);
                    Coping(a,8,width,8,3);
                    Coping(a,16,width,8,v==1?4:3);
                }
                else
                {
                    int cut=v==0?9:7;
                    Coping(a,n?0:1,cut-a,n?12:11,4);
                    Coping(cut,n?0:1,width+a-cut,n?12:11,3);
                    Span(a+1,11,b-a-2,Slate(2));
                }
                if(!w)Rect(a,2,1,s?22:9,Slate(4));
                if(!e)Rect(b-1,2,1,s?22:9,Slate(1));
                if(v==1 || !n&&!s&&w!=e)
                {
                    int x=v==1?2:8,y=s?7:10;
                    Span(x,y,7,g[1]);
                    Span(x+1,y-1,4,g[3]);
                    Span(x+3,y-2,4,g[2]);
                    Rect(x+2,y+1,2,2,g[1]);
                    Dot(x+2,y,g[4]);
                    Dot(x+5,y-2,g[4]);
                    Dot(x+2,y+2,g[2]);
                }
            }

            private void Binding(int x,int y,int width)
            {
                Rect(x,y,width,5,Ink);
                for(int i=0;i<width-2;i++)
                {
                    int rise=i%3;
                    int col=i<width/2?5:3;
                    Rect(x+i+1,y+2-(rise/2),1,2,wood[col-1]);
                    Dot(x+i+1,y+1+rise/2,wood[col]);
                }
            }

            private void StillcordArch()
            {
                // The small wrapped bell in the middle is the one the watch can ring.
                // Only the feet are solid. The centre of the beam hangs above the path.
                Rect(5,2,70,7,Ink);
                Rect(6,3,68,4,wood[2]);
                Span(8,3,62,wood[4]); Span(25,4,29,wood[3]);
                Span(10,6,35,wood[1]); Span(52,4,14,wood[4]);
                foreach (int x in new[]{0,64})
                {
                    Rect(x+1,1,14,22,Ink);
                    Rect(x+2,2,12,19,wood[1]);
                    Rect(x+4,2,9,17,wood[2]);Rect(x+5,2,4,17,wood[3]);
                    Rect(x+5,4,2,12,wood[4]);
                    Binding(x+1,6,14);Binding(x+1,14,14);
                    Rect(x,18,16,6,Slate(0));
                    Coping(x+1,19,15,5,3);
                    Coping(x+1,0,15,6,4);
                    Span(x+2,8,8,CordMint);Span(x+4,9,4,CordDark);
                }
                for (int i=-1;i<=1;i++)
                {
                    int x=40+14*i,y=i==0?19:14;
                    Binding(x-3,2,7);
                    Rect(x-1,7,3,y-4,Ink);
                    Rect(x,7,1,y-6,wood[4]);
                    Rect(x-3,y-3,7,8,Ink);
                    Rect(x-4,y+1,9,5,Ink);
                    Rect(x-2,y-2,5,5,Bronze);
                    Rect(x-1,y-2,2,4,Brass);
                    Span(x-3,y+2,7,Bronze);
                    Span(x-3,y+3,7,Brass);
                    Dot(x-1,y+2,wood[6]);Dot(x,y+5,Brass);
                    if(i!=0)continue;
                    Rect(x-2,y+5,5,4,Ink);
                    Rect(x-1,y+5,3,3,CordDark);Span(x-1,y+5,2,CordMint);
                    Stroke(x-3,y,x+3,y-2,CordDark,2);
                    Span(x-3,y-1,4,CordMint);
                }
            }

            // The narrow neck of the basin leaves the four corner cells
            // walkable. Both changing water strips share this coordinate space.
            private int CisternEdge(int y)
            {
                int curve=y<46?46-y:Math.Max(0,y-66);
                int cellLimit=y<24 || y>=96 ? 16 : 1;
                return Math.Max(cellLimit,1+curve*curve/54);
            }

            private void StillWaterStrip(int origin,int row,int width,int height,int phase)
            {
                for (int j=0;j<height;j++)
                {
                    int y=row+j;
                    int edge=CisternEdge(y)+9;
                    for(int i=0;i<width;i++)
                    {
                        int x=origin+i;
                        int depth=Math.Min(x-edge,63-x-edge);
                        if(depth<0) continue;
                        int k=Math.Min(3,Math.Max(0,Math.Min(depth,y-27))/4);
                        int reflection=(x+2*y+phase)/6;
                        if (k>0 && reflection%9==1) k--;
                        if (k>1 && (x<18 || (x-y/2+13)%14<3)) k--;
                        int color=water[k];
                        if(y%7==2 && (x+phase+y/3)%17<6) color=water[Math.Min(k+1,4)];
                        if(y>=48 && y<72)
                        {
                            int ray=(x+y/3+phase+2)%11;
                            if(y%5==2 && ray<6 && k==3)
                                color=water[ray<2 ? 5 : 4];
                            if((y==51+phase || y==67-phase) && x>=23-phase && x<27+phase)
                                color=dusk?0x4ba5a9:0x96b78b;
                            if(y==52+phase && x==25-phase)
                                color=dusk?0x77bcc1:0xead485;
                            if((y==54+phase || y==61-phase) && x>27+phase && x<35+phase)
                                color=water[x<30+phase?6:5];
                            if(y==64+phase && x>=24-phase && x<=27-phase)
                                color=dusk?water[5]:0x8a925d;
                        }
                        Dot(i,j,color);
                    }
                }
            }

            private void StillcordCistern()
            {
                for(int y=12;y<114;y++)
                {
                    int edge=CisternEdge(y>102?102:y);
                    if(y>103)edge+= (y-103)*(y-103)/15;
                    if(edge>=32) continue;
                    Span(edge,y,64-2*edge,Slate(0));
                    for(int x=edge+1;x<63-edge;x++)
                    {
                        int d=Math.Min(x-edge,63-x-edge);
                        int k=y>100 ? 1 : d==1 ? 4 : d<9 ? 3 : 1;
                        if(y>=95)
                        {
                            if(y==95||y>=112|| (x+4*(y/6))%10==0)k=0;
                            else k=y%6==0?3:y%6==5?1:2;
                        }
                        Dot(x,y,Slate(k));
                    }
                }
                // Worn stones make a broad ring around a dark well of water.
                for(int y=16;y<103;y++)
                {
                    int edge=CisternEdge(y);
                    for(int side=0;side<2;side++)
                    {
                        int x=side==0?edge+1:63-edge-8;
                        int joint=(y+(side==0?4:2))%11;
                        int value=(y/11+side)%3==0?4:3;
                        Span(x,y,8,Slate(joint==0?1:joint==1?5:value));
                        if(joint>1)
                        {
                            Dot(x,y,Slate(side==0 ? 5 : 4));
                            Dot(x+7,y,Slate(2));
                            if(joint==10)Span(x,y,8,Slate(2));
                            if(joint==2)Span(x+1,y,2,Slate(5));
                        }
                    }
                }
                for(int j=0;j<3;j++)
                {
                    Coping(17+10*j,15,10,10,3+(j==0?1:0));
                    Coping(17+10*j,95,11,10,3+(j==1?1:0));
                }
                // Work the broad shoulders at the stair-step in the mask.
                for(int side=0;side<2;side++)
                {
                    int u=side==0?11:43;
                    Coping(u,24,11,7,3);
                    Coping(u,90,11,6,3);
                    for (int t=0;t<4;t++)
                    {
                        int v=32+N(55);
                        int x=side==0 ? CisternEdge(v)+3:58-CisternEdge(v);
                        Span(x-2,v,6,g[1]);Span(x-2,v-1,3,g[3]);
                        Dot(x+2,v,g[2]);Dot(x+1,v+1,g[1]);
                    }
                }
                // Spill on the inside of the stone. Keep the live two-cell
                // wake independent of the still windlass and the separate pail.
                for(int y=26;y<93;y++)
                {
                    int u=CisternEdge(y)+8;
                    Span(u,y,64-2*u,water[1]);
                }
                for(int y=27;y<93;y++)
                {
                    int edge=CisternEdge(y)+9;
                    for(int x=edge;x<64-edge;x++)
                    {
                        int d=Math.Min(x-edge,63-edge-x);
                        int k=Math.Min(3,Math.Min(d,y-27)/4);
                        if((x-y/2+13)%14<3 && k>1)k--;
                        if(y>84) k=Math.Max(1,k-1);
                        Dot(x,y,water[k]);
                    }
                    if(y%5==0)Span(edge+N(3),y,2+N(3),water[3]);
                    if(y%11==7)Span(44-N(6),y,4,y>83 ? water[2]:water[4]);
                }
                // Offset winder above the rear rim, a handle on the left.
                Rect(23,3,7,36,Ink);Rect(24,4,5,33,wood[2]);
                Rect(24,4,2,31,wood[4]);
                Rect(35,7,7,29,Ink);Rect(36,8,4,26,wood[2]);
                Rect(36,8,1,25,wood[3]);
                Binding(22,28,9);Binding(35,24,8);
                Rect(17,4,30,7,Ink);Rect(18,5,28,4,wood[3]);
                Span(18,5,26,wood[5]);Span(26,8,19,wood[2]);
                for(int x=25;x<37;x+=2)
                {
                    Rect(x,2,2,11,wood[1]);Rect(x,3,1,9,wood[4]);
                    Rect(x,4,1,4,wood[6]);
                }
                Rect(18,6,3,10,Ink); Rect(19,7,1,8,Bronze);
                Span(17,14,5,wood[4]);Span(17,15,6,Ink);
                Rect(32,12,3,26,Ink);
                Rect(33,11,1,27,wood[4]);
                for(int y=15;y<=34;y+=4)Dot(33,y,wood[6]);
                Rect(28,36,11,11,Ink);Rect(29,37,9,8,wood[2]);
                Rect(30,38,2,6,wood[4]);Rect(33,39,1,4,wood[3]);
                Span(29,38,9,wood[5]);Span(29,39,9,Ink);
                Span(29,44,9,Slate(4));Span(30,43,3,Slate(5));
                Span(31,47,5,water[4]);
            }

            // Three weights of dye plus one bleached fold. Violet belongs to
            // the Second Bowl. The Long Loop mends green cloth with ochre.
            private int Stitch(bool cook,bool patch,int tone)
            {
                if(patch)return tone switch
                {
                    0 => dusk?0x53303b:0x795037,
                    1 => dusk?0x845044:0xb47a45,
                    2 => dusk?0xb57e62:0xe0a853,
                    _ => dusk?0xe2ab73:0xffdb8c
                };
                if(cook)return tone switch
                {
                    0 => dusk?0x251e3d:0x422338,
                    1 => dusk?0x543852:0x723453,
                    2 => dusk?0x885073:0xa85a75,
                    _ => dusk?0xb0849a:0xd08388
                };
                return tone switch
                {
                    0 => dusk?0x11222f:0x193338,
                    1 => dusk?0x1b4246:0x2a5145,
                    2 => dusk?0x346565:0x527558,
                    _ => dusk?0x689487:0x9eaa6e
                };
            }

            private void StillcordCanopy(bool food)
            {
                int width=food?48:64, hem=food?56:49, table=food?84:74;
                // Recess the counter. The shopkeeper stands to the open side.
                for(int y=table-2;y<=table+18;y++)
                    Span(3+(y-table+2)/6,y,width-8,Slate(0),140);
                Rect(4,15,width-8,table-8,wood[1]);
                Rect(6,hem,width-12,table-hem,wood[0]);
                Rect(8,hem+3,width-16,table-hem-8,Ink);
                Span(6,table-13,width-12,wood[2]);
                Span(6,table-12,width-12,wood[1]);
                for(int x=2;x<width;x+=width-10)
                {
                    Rect(x,8,6,table+9,Ink);
                    Rect(x+1,9,4,table+6,wood[2]);
                    Rect(x+1,9,2,table+6,wood[3]);
                    Rect(x+1,hem+7,1,table-hem-5,wood[5]);
                    Binding(x,hem+5,6); Binding(x,table+7,6);
                }
                // One roof at full width, with a shallow belly between pegs.
                // Use broad triangular folds along the weight of each seam.
                int panels=food?5:6;
                int Hem(int x) => hem+3-(x-width/2)*(x-width/2)*12/(width*width);
                for(int x=0;x<width;x++)
                {
                    int lip=Hem(x);
                    int ridge=food?10+Math.Abs(x-31)/5:6+Math.Abs(x-24)/4;
                    Rect(x,ridge,1,lip+9-ridge,Ink);
                    for(int y=ridge+2;y<=lip;y++)
                    {
                        int scaled=100*panels*x/width + (x-width/2)*(hem-y)/30;
                        scaled=Math.Max(0,Math.Min(100*panels-1,scaled));
                        int u=scaled%100,strip=scaled/100;
                        bool ochre=food?strip==2:strip==1||strip==4;
                        int light=u<14 ? 3:u>86?1:2;
                        if((y-ridge<3||y>=lip-5)&&light>0)light--;
                        if(y>lip-4 && u>65)light=0;
                        if(u>31 && u<33+(hem-y)/4 && (x+5*strip)%3==1)light=3;
                        if(N(65)==0 && light>1)light--;
                        Dot(x,y,Stitch(food,ochre,light));
                    }
                    Dot(x,ridge+1,wood[5]);
                    Dot(x,lip,wood[6]);
                    int s=panels*x*100/width,index=s/100,pleat=Math.Abs(s%100-50)/18;
                    bool amber=food ? index==2:index==1||index==4;
                    for(int y=lip+2;y<=lip+6-pleat;y++) Dot(x,y,Stitch(food,amber,s%100>76?0:1));
                    Dot(x,lip+6-pleat,wood[4]);Dot(x,lip+7-pleat,Ink);
                    if(pleat>0)Span(x,lip+8,1,Ink,92);
                }
                // Salvaged patch with three large thread catches.
                int px=food?5:33,py=food?22:16;
                Rect(px-1,py,10,11,Stitch(food,false,0));
                Rect(px,py-1,9,10,Stitch(food,false,1));
                Span(px+1,py,7,Stitch(food,false,2));
                for (int y=py;y<py+10;y+=3)
                    Span(px-1,y,2,wood[5]);
                for(int x=2;x<width;x+=width-9)
                {
                    Rect(x,5,5,13,Ink);Rect(x+1,6,3,11,wood[2]);
                    Span(x+1,6,3,wood[5]);Binding(x-1,12,7);
                }
                for(int i=0;i<=1;i++)
                {
                    int x=i==0?6:width-8;
                    int bottom=Hem(x)+5;
                    Rect(x-1,bottom-1,3,7,wood[1]);
                    Rect(x,bottom,1,4,wood[4]);
                    Dot(x,bottom+4,Brass);
                }
                if(food)
                {
                    // The returned tent wing is confined to two side cells.
                    Rect(48,26,14,43,Ink);Rect(49,27,11,40,wood[2]);
                    for(int x=50;x<=59;x++)
                    {
                        int y=27+(x-50)/2;
                        Rect(x,y,1,52-y,Stitch(true,false,x%5==0?1:2));
                        Dot(x,y,wood[5]);Dot(x,51,wood[5]);
                    }
                    Rect(51,53,7,11,wood[0]);Binding(56,62,6);
                }
                Rect(1,table-2,width-2,16,Ink);
                Rect(2,table-1,width-4,13,wood[1]);
                for(int x=3;x<width-6;x+=7)
                {
                    Rect(x,table+4,6,7,wood[2]);Span(x,table+4,5,wood[3]);
                    Dot(x+1,table+6,wood[4]);
                }
                Rect(2,table,width-4,3,wood[3]);Span(3,table,width-7,wood[5]);
                Span(3,table+12,width-6,wood[3]);
                if(food)
                {
                    Span(4,table+1,12,wood[4]);Span(6,table+1,6,wood[5]);
                    for(int i=0;i<3;i++)
                    {
                        int x=6+12*i;
                        Rect(x+2,table-6,7,6,Ink);
                        Rect(x+3,table-3,6,3,Stitch(false,false,1));
                        Rect(x+1,table-4,10,2,Stitch(false,false,3));
                        Span(x,table-5,12,Ink);
                        for(int k=0;k<4;k++)
                        {
                            int v=table-6-N(i==1?6:3);
                            Rect(x+2+2*k,v,2,table-5-v,i==1?CordRed:g[3]);
                            Dot(x+2+2*k,v,i==1?CordLight:g[5]);
                        }
                        Dot(x+3,table-4,wood[6]);
                    }
                    // A narrow rest, with ground left free in front.
                    Rect(8,104,31,10,Ink);
                    Rect(9,105,29,6,wood[2]);Span(10,105,27,wood[4]);
                    Span(10,108,27,wood[1]);Span(10,109,19,wood[3]);
                    Rect(11,111,4,4,Ink);Rect(32,111,4,4,Ink);
                }
                else
                {
                    for(int i=0;i<2;i++)
                    {
                        int x=8+i*11,y=table-10-i*3;
                        Rect(x+2,y-3,6,6,Ink);
                        Rect(x+3,y-2,4,5,wood[4]);
                        Rect(x,y+2,10,table-y-1,Ink);
                        Rect(x+1,y+3,8,table-y-3,wood[2]);
                        Rect(x+2,y+3,3,table-y-5,wood[3]);
                        Span(x+1,y+3,7,wood[4]);
                        Span(x+2,y+5,2,wood[6]);
                    }
                    Coil(40,table-6,8);
                    Rect(50,table-7,6,6,wood[3]);Span(50,table-7,6,Brass);
                    // The actual customer-facing anchor is south of the table.
                    Rect(49,96,14,13,Ink);Rect(50,96,12,11,wood[2]);
                    Rect(51,97,10,8,CordDark);Span(51,104,10,CordMint);
                    Span(50,96,11,wood[4]);Dot(53,99,Brass);
                }
            }

            private void Coil(int x,int y,int r)
            {
                for(int j=-r;j<=r;j++) for(int i=-r;i<=r;i++)
                {
                    int amount=i*i+j*j*2;
                    if(amount>r*r)continue;
                    int band=(int)Math.Sqrt(amount);
                    Dot(x+i,y+j,band==r||band<2?Ink:wood[Math.Min(5,band%3+(j<=0?3:1))]);
                }
                Stroke(x-r+1,y+2,x+r-1,y-2,wood[1],2);
                Stroke(x-r+1,y+1,x+r-1,y-3,wood[4]);
            }

            private void StillcordCart()
            {
                // Offset boards, one open coil and a folded pair of tools.
                for(int x=17;x<29;x+=6)
                {
                    Rect(x-1,7,5,78,Ink);Rect(x,9,3,74,wood[2]);
                    Rect(x,12,1,70,wood[4]);Binding(x-1,76,5);
                }
                Span(16,85,13,Slate(0),105);
                Rect(3,24,26,46,Ink);Rect(4,25,23,43,wood[2]);
                for(int i=0;i<4;i++)
                {
                    int x=5+i*5,y=27+N(5);
                    Rect(x,y,5,64-y,wood[1]);
                    Rect(x,y,4,63-y,wood[3]);Rect(x,y,1,57-y,wood[4]);
                    Span(x,y,4,wood[6]);Span(x,62,4,wood[2]);
                }
                for(int x=0;x<=26;x+=26)
                {
                    Rect(x,39,6,21,Ink);Rect(x+1,40,4,18,wood[1]);
                    Rect(x+1,40,1,11,wood[4]);Rect(x+2,43,2,6,wood[3]);
                    Rect(x+1,47,4,4,Slate(3));Span(x+2,48,2,Slate(5));
                }
                Coil(14,36,9);
                Rect(5,48,22,17,Ink);
                Rect(6,49,20,14,wood[2]);
                Rect(7,50,18,11,wood[0]);
                Stroke(9,51,13,60,wood[4],2);
                Rect(7,51,6,4,Slate(3));Span(7,51,6,Slate(5));
                Rect(17,51,6,9,CordDark);Rect(18,52,4,6,CordMint);
                Span(16,55,7,wood[4]);Span(6,61,19,wood[5]);
                Binding(7,64,18);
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

            // A punched copper bulb under a little drip board. The counter
            // is a walkable signpost. Carry its crest one row up to leave
            // the identifying mark above the person reading it.
            private void BulbCrest()
            {
                Rect(5,17,6,7,Ink);
                Rect(6,18,3,6,wood[2]); Rect(6,19,1,5,wood[4]);
                Rect(1,6,14,14,Ink);
                Rect(2,6,12,13,wood[3]);
                Rect(3,7,10,11,wood[1]);
                Span(3,3,10,Ink); Span(2,4,12,wood[4]);
                Span(1,5,14,wood[3]); Span(0,6,16,Ink);
                Span(1,6,14,wood[5]); Dot(3,6,Brass);
                Stroke(4,8,7,11,CordMint,2);Span(5,8,2,CordMint);
                Stroke(11,8,8,11,g[4],2); Span(9,9,2,CordMint);
                Rect(5,11,6,5,CordRed); Span(4,12,8,CordRed);
                Span(4,13,8,CordRed); Span(5,11,6,CordLight);
                Span(4,12,5,CordLight); Span(7,16,2,Brass);
                Span(5,12,2,wood[6]); Dot(5,13,Brass);
                Span(2,18,12,wood[4]); Span(5,21,6,Brass);
                Span(6,22,4,wood[1]); Dot(7,22,wood[4]);
            }

            private void StillcordPost(bool fish)
            {
                if(!fish)
                {
                    Rect(5,0,6,7,Ink);Rect(6,0,3,6,wood[2]);Rect(6,0,1,6,wood[4]);
                    Rect(1,7,14,11,Ink); Rect(2,9,12,7,wood[2]);
                    Rect(3,11,10,5,wood[1]); Rect(0,5,16,5,Ink);
                    Rect(1,6,14,3,wood[3]); Span(1,6,14,wood[5]);
                    Span(5,7,7,wood[4]); Span(2,13,12,wood[3]);
                    Span(2,15,12,wood[4]); Rect(2,16,2,3,Ink);Rect(12,16,2,3,Ink);
                    Rect(5,11,6,4,CordDark); Span(5,11,6,CordMint); Dot(7,13,Brass);
                    return;
                }
                Rect(6,5,4,16,Ink);Rect(7,5,2,15,wood[3]);
                Span(4,20,8,Ink);Span(5,19,6,wood[4]);
                Rect(0,3,16,12,Ink); Rect(1,4,14,10,wood[2]);
                Span(1,4,14,wood[5]);Rect(2,5,12,8,CordDark);
                Span(7,7,4,CordMint);Rect(5,8,7,3,CordMint);
                Span(6,11,4,CordMint);Dot(10,9,Ink);
                Stroke(3,7,5,9,Brass);Stroke(3,11,5,9,Brass);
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
                // Leave a clean working area to the right of the coil.
                Coil(10,14,8);
                Stroke(9,19,5,29,wood[1],3);
                Stroke(10,19,6,29,wood[5]);
                Stroke(14,28,23,22,wood[1],3);
                Stroke(14,27,23,21,wood[5]);
                Rect(21,19,4,7,Ink);Rect(22,20,2,5,Slate(4));
                Rect(22,6,7,8,Ink);Rect(23,7,5,6,CordDark);
                Span(23,7,5,CordMint);Span(23,9,5,Ink);Dot(24,10,CordMint);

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
                        int c=Slate(gap ? 0 : k==1 ? 4 : y>=44 ? 2 : 3);
                        Dot(x,y,c);
                    }
                }
                // A cool turf-backed oven. The stone lip shades the
                // mouth even at noon. The actual stove is a separate owner.
                for(int x=3;x<29;x++)
                {
                    int y=9+(x-16)*(x-16)/13;
                    Rect(x,y,1,5+N(6),g[1]);Rect(x,y,1,3+N(3),g[2]);
                    Dot(x,y,g[N(2)+3]);
                    if(x%7==0)Rect(x,y+5,1,5,g[2]);
                }
                Coping(11,1,10,7,3);Coping(8,0,16,4,4);
                for(int y=30;y<50;y++)
                {
                    int rim=y<39?(39-y)*(39-y)/12:0;
                    Span(3+rim,y,26-2*rim,Slate(1)); Span(5+rim,y,22-2*rim,Slate(4));
                    if(y>32)Span(7+rim,y,18-2*rim,Ink);
                }
                Rect(1,48,30,7,Slate(0));
                Coping(1,49,16,5,4);Coping(17,49,15,5,4);
                Span(8,46,16,Slate(1));Span(13,46,9,Slate(2));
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
                Span(2,21,13,Ink,117);
                Rect(3,6,10,14,Ink);Rect(4,7,8,6,Slate(3));Rect(4,11,8,8,wood[2]);
                Rect(5,12,2,7,wood[4]);Rect(9,12,1,6,wood[3]);
                Span(4,11,8,Slate(4));Span(4,17,8,Slate(3));Dot(5,12,Brass);
                Span(5,8,6,Ink);Span(7,5,5,wood[6]);Span(6,17,5,Slate(5));
                Start(CourtCask,939);
                Rect(0,6,16,13,Ink);Rect(1,7,14,11,wood[2]);Span(1,9,14,wood[4]);
                Span(1,14,14,wood[3]);Rect(2,7,2,11,stone[3]);Rect(11,7,2,11,stone[3]);
                Start(CourtChest,940);
                Rect(0,5,16,16,Ink);Rect(1,6,14,13,wood[2]);Span(1,6,14,wood[5]);Span(1,12,14,Ink);
                Rect(2,6,2,13,stone[3]);Rect(12,6,2,13,stone[3]);Rect(6,11,4,5,Brass);Dot(7,13,Ink);
            }
        }
    }
}
