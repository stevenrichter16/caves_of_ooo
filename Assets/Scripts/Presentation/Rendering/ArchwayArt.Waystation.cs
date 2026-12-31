using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        Tile[] skins,loads;
        int StationFrames => 4+(peg==null ? 0 : Desert ? 27*TradeWind.Count+9 : 27);

        void MakeStationTiles(Color32[] pixels,Zone zone)
        {
            skins=new Tile[2];
            loads=new Tile[2];
            for(int i=0;i<2;i++)
            {
                new Painter(pixels,tiles.Count,frameHeight).RoadSkin(i!=0);
                skins[i]=Frame();
                new Painter(pixels,tiles.Count,frameHeight).FreightBasket(i!=0);
                loads[i]=Frame();
            }
            stationSail=Desert;
            if(stationSail) StationSail(pixels,zone.IsWaterCourt);
            else MakeCanopy(pixels,zone.UpperLayout,zone);
        }

        readonly partial struct Painter
        {
            // Paving and the exposed brick skirt meet at the actual ledge.
            // A side stair interrupts the coping at the traveler's foot.
            internal void DrawWaystation(UpperLevelLayout plan,int x,int y,bool water)
            {
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool left=!plan.TrySupport(x-1,y,out _),right=!plan.TrySupport(x+1,y,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                bool side=stair && foot.y==y;
                int axis=0;
                while(plan.TrySupport(x-axis-1,y,out _)) axis++;
                int band=0;
                while(plan.TrySupport(x,y-band-1,out _)) band++;
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i;
                    int edge=left ? i : right ? 15-i : 16;
                    int round=front && !stair && edge<5 ? (edge switch {0=>6,1=>4,2=>2,_=>1}) : 0;
                    for(int j=Lift+round;j<Lift+24;j++)
                    {
                        int v=y*24+Lift+23-j;
                        int seam=(u+v/7*6)%13;
                        int n=Fleck(u,v);
                        int tone=Fleck((u+v/7*6)/13,v/7)%5;
                        int c=water ? tone switch {0=>0xd78954,1=>0xe79a61,_=>0xdf925a} :
                            tone switch {0=>0xc97546,1=>0xdf8d54,_=>0xd37e48};
                        if(v%7==0 || seam==0) c=water ? 0xc57a4f : 0xb46640;
                        else if(v%7==1 || n%29==0) c=water ? 0xf0aa6a : 0xe59761;
                        else if(n%17==0) c=0xc77946;
                        // Sun-bleached textile under the freight basket.
                        if(!water && axis>=4 && axis<=7 && !front)
                        {
                            int px=axis*16+i-104,py=band*24+Lift+23-j-(axis>=6 ? 12 : 36);
                            int a=Math.Abs(px),b=Math.Abs(py);
                            if(a<=20 && b<=11)
                            {
                                c=0x8d4931;
                                if(b<11 && a<20) c=(px+py)%3==0 ? 0xbc6440 : 0xc97341;
                                if(a==17 || b==8) c=0xf9bc6a;
                                if((a+b)%9==4 && b<7) c=0x80443b;
                                if(a>=19 && py%3==0) c=0xefad69;
                            }
                        }
                        if(edge<=2 && !side) c=edge==0 ? Mortar : edge==1 ? SandLight : Brick;
                        if(back && j>=39) c=j==41 ? Mortar : j==40 ? 0xffcd78 : 0xbb693c;
                        if(front && (!stair || side) && j-Lift-round<=2)
                            c=j==Lift+round ? Mortar : j==Lift+round+1 ? Rim : SandLight;
                        Dot(i,j,c);
                    }
                    // Low parapet at the rear, capped by a line of pale blocks.
                    if(back)
                    {
                        int h=water ? 3 : axis>=4 ? 2 : 6;
                        Fill(i,39,1,h+1,Mortar);
                        for(int z=0;z<h;z++) Dot(i,39+z,u%13==0 ? Mortar :
                            z==h-1 ? SandLight : z==h-2 ? Rim : z==0 ? 0x88402e : Brick);
                    }
                    if(!front) continue;
                    if(stair && !side) { CourtTreads(i,0);continue; }
                    Fill(i,round,1,5,0x48221b,168);
                    for(int j=3;j<Lift;j++)
                    {
                        int seam=(u+7*(j/5))%15;
                        int c=j<=5 ? 0x7a3827 : j<10 ? 0x9d492e : 0xbb5f38;
                        if(j%5==0 || seam==0 || edge==0) c=Mortar;
                        else if(j%5==4) c=j>=11 ? 0xe49255 : 0xb96039;
                        else if(Fleck(u,j)%18==0) c=0x964528;
                        if(j==16) c=0xe08b50;
                        if(j==17) c=0x913f2a;
                        Dot(i,j+round,c);
                    }
                }
            }

            // Compose each part on its own visible floor tile. Both pillars
            // and the thrown shadow leave with the cloth when it collapses.
            internal void CaravanSail(int col,int row,int wear,bool water,int pose=-1,bool bare=false)
            {
                const int ink=0x502834;
                for(int i=0;i<W;i++)
                {
                    int x=col*16+i,d=Math.Min(x,47-x);
                    int sag=7-(int)((x-23.5)*(x-23.5)/55);
                    int hem=(water ? 40-sag : 38-sag/2)+(pose>0 ? TradeWind.LiftAt(x,pose) : 0);
                    for(int j=0;j<24;j++)
                    {
                        int y=row*24+j;
                        int sx=Math.Abs(2*x-49),sy=Math.Abs(y-29);
                        int c=0;
                        if(pose>=0)
                        {
                            int pixel=start+(j+Lift)*Stride+i;
                            var p=pixels[pixel];
                            if(p.a==255)
                            {
                                // All nine covered stones, including the rear
                                // row. Keep each paving joint and the parapet.
                                int lean=(y-34)/16;
                                int edge=Math.Min(x+lean-1,46-x-lean);
                                edge=Math.Min(edge,Math.Min(y-2-(x-22)*(x-22)/98,
                                    69-y-(x-27)*(x-27)/96));
                                int shade=Math.Clamp(2+edge/2,0,6);
                                // The back corners and near supply stone
                                // still cover the whole stance of the hood.
                                if(d>=5 && y>=6 && y<=62)shade=Math.Max(shade,4);
                                // The worn hem breaks the near penumbra. Keep
                                // its longest fingers away from the next tread.
                                if(y<11 && d>8 && x%6==3 && shade>1)shade--;
                                if(y>12 && y<28 && (wear==1 && x==18 ||
                                    wear==2 && Math.Abs(x-30)<(28-y)/4))shade-=Math.Min(2,shade);
                                int blue=Math.Min(255,p.b+shade*3);
                                pixels[pixel]=new Color32((byte)(p.r*(14-shade)/14),
                                    (byte)(p.g*(17-shade)/17),(byte)blue,p.a);
                            }
                            if(bare)continue;
                        }
                        else if(sx<45 && sy<18 && sx+2*sy<68)
                        {
                            c=sy==17 || sx>=43 ? 0xb5653f : 0x864333;
                            if(y%7==2 || (x+(y/7)*6)%13==0) c=0x75382c;
                            if(sy<14 && sx<36 && (sx+sy)%11==3) c=0x9a5036;
                        }
                        // A fluted sandstone post for water, wooden spars
                        // with wrapped rope and a crosspiece for the freight.
                        if(water && d<=10 && y>=17 && y<=59)
                        {
                            int a=Math.Abs(d-5);
                            if(y<=24 || y>=52)
                            {
                                if(a<=5 && (y!=59 || a<5)) c=y switch
                                {
                                    17 or 24 or 52 or 59=>ink,
                                    23 or 55 or 58=>a>=5 ? ink : 0xffdd8a,
                                    18 or 53=>0x733326,
                                    _=>a>=5 ? ink : d<5 ? 0xe08d45 : 0xbd6237
                                };
                            }
                            else if(a<=3)
                            {
                                c=d switch {2 or 8=>ink,3=>0xffcc76,4 or 5=>0xde8644,6=>0x91432a,_=>0xb76034};
                                if(y==27 || y==49) c=0x613430;
                                if(y==28 || y==48) c=0xf5b75d;
                            }
                        }
                        if(!water && d>=3 && d<=8 && y>=15 && y<56)
                        {
                            c=d==3 || d==8 || y==15 || y==55 ? ink : d<=5 ? 0xd58a4e : 0x854230;
                            if(y==21 || y==23 || y==49 || y==51) c=0xefbc6d;
                            if(y==20 || y==50) c=0x4a2c24;
                        }
                        int t=y-hem;
                        bool rip=wear>=1 && (x==18 && t<8 || x==17 && t<3) ||
                            wear==2 && x>25 && x<35 && t<13-2*Math.Abs(x-30);
                        if(d>=7 && t>=0 && t<=14 && !rip)
                        {
                            c=water ? 0xb32d2b : 0x266369;
                            if(x%8==2 || t==5) c=water ? 0xd14a32 : 0x37888b;
                            if(x%8==1 || t==3) c=water ? 0x972128 : 0x204754;
                            if(t==14 || t==0) c=ink;
                            if(t==13 || t==2) c=0xf3ac58;
                            if(t==12 || t==1) c=water ? 0xe0502e : 0x4d9c91;
                            // The doubled linen edge holds the sail against
                            // the dark opening. Leave actual tears open.
                            if(pose>=0 && water)
                            {
                                if(t==2) c=0xffe9aa;
                                if(t==1) c=x%6==3 ? 0xffce83 : 0xc5684a;
                                if(t==13 && (x<13 || x>33)) c=0xffdb8a;
                            }
                            if(t>3 && t<11 && Math.Abs((x+1)%8-4)+Math.Abs(t-7)==3) c=0xffdc85;
                            if(wear>0 && x==19 && t<=8) c=0x652627;
                        }
                        if(pose<0 && d>8 && x%6==3 && t<0 && t>=-4 && !rip)
                            c=t==-4 ? ink : t==-2 ? 0xfac675 : 0x902626;
                        if(c!=0) Dot(i,j+Lift,c);
                    }
                }
                if(bare || pose<0 || row!=1)return;
                for(int x=9;x<=38;x+=6)
                {
                    if(wear==2 && x>25 && x<35)continue;
                    int sag=7-(int)((x-23.5)*(x-23.5)/55);
                    int hem=(water ? 40-sag : 38-sag/2)+TradeWind.LiftAt(x,pose);
                    int pull=TradeWind.Swing(x,pose);
                    for(int step=1;step<=4;step++)
                    {
                        int u=x+step*pull/4-col*16;
                        int color=step==4 ? ink : step==2 ? 0xfac675 : water ? 0x902626 : 0x204754;
                        Dot(u,hem-24+Lift-step,color);
                    }
                }
            }

            internal void RoadSkin(bool filled)
            {
                Fill(2,3,12,3,0x40242a,148);
                for(int y=0;y<12;y++)
                {
                    int r=y<2 ? 3+y : y<8 ? filled ? 5 : 4 : 12-y;
                    for(int x=-r;x<=r;x++)
                        Dot(7+x,5+y,Math.Abs(x)==r || y==0 ? 0x4c2524 :
                            x<0 && y>3 ? 0xcf7739 : 0x9c4726);
                }
                Fill(6,15,4,5,0x512323);Fill(6,17,4,1,0xffcf7a);
                for(int y=9;y<16;y++) Dot(13-(y-9)/2,y,0x592629);
                for(int x=4;x<=10;x++) Dot(x,8+(x-4)/2,0xffcf79);
                if(filled) { Fill(6,9,4,3,0x22495b);Fill(7,10,2,3,0x79e0d5); }
            }

            internal void FreightBasket(bool full)
            {
                RushBasket(false);
                if(!full) return;
                for(int b=0;b<2;b++)
                {
                    int x=2+b*6,y=12+b;
                    Fill(x,y,6,6,0x573327);
                    Fill(x+1,y+1,4,4,0xffe6a5);
                    Fill(x+2,y+1,1,4,0xce8e52);
                    Dot(x+4,y+4,0xfff3c6);
                }
                Fill(2,12,12,1,0xa65b2b);
            }
        }
    }
}
