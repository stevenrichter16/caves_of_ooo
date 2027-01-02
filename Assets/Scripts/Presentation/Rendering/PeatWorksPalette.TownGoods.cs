using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int TBed=TGoods, TChair=TBed+4, TMarket=TChair+2, TStill=TMarket+4,
            TAnvil=TStill+1, TChest=TAnvil+1, TSack=TChest+2, TBarrel=TSack+1, TCase=TBarrel+1,
            TVotive=TCase+1, TSpring=TVotive+2, TTrough=TSpring+1, TOven=TTrough+1,
            TSignal=TOven+4, THob=TSignal+4, TDraw=THob+4, TBeam=TDraw+16,
            TDais=TBeam+4, TMat=TDais+16, TBench=TMat+8;
        internal const int WaterBrazier=342;

        private sealed partial class Painter
        {
            // Glass in a fitted timber rack. The fixed vessels are part of
            // the cabinet, never a count of loose items in its inventory.
            void GlassRack(int slot,int grain,int accent)
            {
                Start(slot,grain);
                Shadow();
                Rect(1,4,14,17,Ink);
                Rect(2,3,12,3,Ink);Span(2,4,12,wood[4]);Span(3,4,4,wood[6]);
                Rect(2,6,12,13,wood[0]);Rect(2,6,1,13,wood[3]);
                Rect(13,6,1,13,wood[2]);
                for(int row=0;row<2;row++)
                {
                    int y=6+row*7;
                    for(int u=0;u<2;u++)
                    {
                        int x=4+5*u;
                        int dye=u==row ? accent : (row==0?wood[4]:Tea(5));
                        int neck=x+1+u;
                        int lit=u==row ? Tea(7) : wood[6];
                        Span(neck-1,y,3,wood[3]);Dot(neck,y+1,dye);
                        Span(x+1,y+2,2,dye);Span(x,y+3,4,dye);
                        Span(x,y+4,4,Stipple(dye,wood[1],12));
                        Dot(x+1,y+2,lit);Dot(x,y+3,lit);
                    }
                    Span(2,y+5,12,wood[4]);Span(3,y+5,5,wood[5]);Span(3,y+6,10,wood[2]);
                }
                Rect(1,19,2,3,Ink);Rect(13,19,2,3,Ink);
                Dot(2,20,wood[3]);Dot(13,20,wood[3]);
            }

            private void DrawTownGoods(TownStyle style)
            {
                for(int i=0;i<4;i++)
                {
                    Start(TBed+i,3410+i); TownCot(i);
                    Start(TMarket+i,3420+i); ShopFront(i);
                    Start(TOven+i,3431); BreadKiln(i);
                    Start(TSignal+i,3443); Beacon(i);
                    Start(THob+i,3456); FireStones(i);
                    if(style is TownStyle.Sill or TownStyle.Posy or TownStyle.Slip) RiverStones(i);
                    if(i>1) continue;
                    Start(TChair+i,3462+i);
                    for(int x=3;x<=11;x+=8)
                    {
                        Rect(x,4,3,17,Ink);Rect(x+1,5,1,14,wood[4]);
                        Dot(x+1,5,Brass);
                    }
                    Rect(2,11,13,6,Ink);Rect(3,12,11,4,wood[2]);
                    Span(3,12,11,wood[5]);Span(3,14,11,wood[3]);
                    Span(4,6,9,wood[2]);Span(4,7,9,wood[4]);Span(4,8,9,wood[1]);
                    if(i==1)Span(5,13,6,CordDark);
                    Start(TChest+i,3478); CedarChest(i==1);
                    Start(TVotive+i,3492); RiverTree(i);
                }
                Start(TStill,3503);
                Rect(2,17,13,5,Ink);Span(3,17,11,wood[5]);Span(4,19,10,wood[2]);
                Rect(1,10,9,8,wood[0]);Rect(2,11,7,5,wood[3]);
                Span(1,14,9,wood[4]);Span(2,12,6,wood[5]);Dot(3,13,wood[6]);
                Rect(3,7,5,5,wood[1]);Span(4,8,3,wood[4]);
                Stroke(5,7,10,2,wood[1],2);Stroke(6,7,10,3,wood[5]);
                Stroke(10,2,13,6,wood[4],2);Rect(13,6,2,6,wood[1]);
                Rect(11,13,5,5,Ink);Rect(12,14,3,3,CordDark);Span(12,14,2,CordMint);
                Start(TAnvil,3512);
                Rect(4,12,9,9,wood[0]);Rect(5,12,7,8,wood[3]);
                Span(4,15,9,wood[1]);Span(4,18,9,wood[1]);
                Rect(1,7,14,5,Ink);Rect(4,6,11,6,Ink);Rect(6,11,6,3,Ink);
                Span(1,7,13,stone[5]);Span(3,8,11,stone[3]);
                Span(4,9,9,stone[3]);Span(7,10,4,stone[2]);
                Span(7,11,3,stone[3]);Span(5,13,7,stone[3]);
                Stroke(6,7,12,1,wood[1],2);Stroke(7,7,12,2,wood[5]);
                Rect(10,1,5,4,Ink);Rect(11,1,3,2,stone[4]);Dot(11,1,stone[5]);
                Start(TSack,3517);
                Rect(3,12,11,9,wood[0]);Rect(2,14,13,6,wood[0]);
                Rect(4,12,9,8,wood[3]);Rect(5,11,6,6,wood[4]);
                Rect(5,7,7,5,wood[1]);Span(5,8,6,wood[5]);Span(6,11,5,Brass);
                Span(4,14,5,wood[5]);Span(5,18,4,wood[4]);Dot(11,15,wood[2]);
                Start(TBarrel,3523);
                Rect(1,6,14,14,Ink);Rect(2,5,12,16,Ink);
                Rect(2,7,12,12,wood[3]);Span(2,7,12,wood[1]);
                for(int x=3;x<14;x+=3) Rect(x,8,1,11,wood[2]);
                for(int j=9;j<=17;j+=7)
                {
                    Span(2,j,12,stone[1]);Span(2,j+1,12,stone[3]);
                    Span(4,j+1,4,stone[5]);
                }
                Span(3,5,10,wood[5]);Span(3,6,10,wood[3]);
                Start(TCase,3536);
                Rect(0,6,16,16,Ink);Rect(1,7,14,14,wood[3]);
                Rect(2,10,12,10,wood[1]);Span(1,7,14,wood[5]);
                Stroke(2,10,12,19,wood[4],2);Stroke(12,10,2,19,wood[3],2);
                Span(2,9,12,wood[5]);Span(1,20,14,wood[4]);
                Start(TSpring,3542); StoneRing(1,false);
                Start(TTrough,3543); StoneRing(0,false);
            }

            void TownCot(int i)
            {
                int cover=i==0?CordDark:i==1?CordRed:i==2?DustRoad(4):WarmGrass(4);
                int edge=i==0?CordMint:i==1?CordLight:i==2?wood[6]:WarmGrass(6);
                Rect(1,2,14,20,wood[0]);Rect(2,3,12,17,wood[2]);
                Rect(3,4,10,15,cover);Rect(4,4,8,4,wood[6]);
                Span(3,8,10,wood[1]);Span(3,9,10,edge);
                Rect(3,10,1,7,wood[1]);Rect(11,10,2,6,wood[2]);
                Span(4,16,8,edge);Span(3,19,10,wood[5]);
                for(int x=1;x<=12;x+=11)
                {
                    Rect(x,1,3,3,wood[0]);Span(x,2,3,wood[5]);Dot(x+1,3,Brass);
                    Rect(x,20,3,3,wood[0]);Span(x,20,3,wood[4]);
                }
            }

            void ShopFront(int i)
            {
                Rect(0,6,16,15,wood[0]);Rect(2,8,12,11,wood[1]);Span(1,7,14,wood[5]);
                Rect(1,13,14,7,wood[2]);Span(1,13,14,wood[5]);Span(1,15,14,wood[1]);
                Span(1,19,14,wood[4]);Rect(2,16,1,3,wood[4]);Rect(12,16,1,3,wood[4]);
                for(int k=0;k<3;k++)
                {
                    int u=2+4*k;
                    Rect(u,11-(k%2),3,2+k%2,k==0?CordRed:k==1?WarmGrass(4):wood[4]);
                    Span(u,10-(k%2),2,k==0?CordLight:k==1?WarmGrass(6):wood[6]);
                }
                int pigment=i==0?CordRed:i==1?CordDark:i==2?wood[3]:WarmGrass(4);
                Rect(1,3,14,6,Ink);Rect(0,5,16,3,pigment);
                Span(2,3,12,wood[1]);Span(1,4,14,pigment);
                for(int x=2;x<15;x+=6) {Rect(x,4,3,4,wood[5]);Span(x,8,3,wood[3]);}
            }

            void CedarChest(bool open)
            {
                int y=open?5:9;
                Rect(1,y,14,21-y,Ink); Rect(2,y+1,12,19-y,wood[3]);
                Rect(2,14,12,5,wood[2]);Span(2,y+1,12,wood[5]);
                Rect(2,12,12,open?4:2,wood[0]);
                for(int x=3;x<=11;x+=8)
                {
                    Rect(x,y+1,2,12-y,wood[1]);Rect(x,15,2,5,wood[1]);
                    Dot(x,y+1,Brass);Dot(x,15,Brass);
                }
                Rect(6,open?15:12,4,4,wood[0]);Rect(7,open?15:13,2,2,Brass);
            }

            void RiverTree(int i)
            {
                Rect(0,18,16,4,Ink);Span(1,19,14,stone[5]);
                Rect(3,4,10,15,Ink);Rect(4,3,8,15,Granite(3));
                Span(5,2,6,Granite(5));Span(4,4,8,Granite(4));
                Rect(7,9,2,7,wood[1]);Stroke(5,8,8,11,wood[1]);Stroke(10,7,8,11,wood[1]);
                Dot(5,7,Brass);Dot(8,8,Brass);Dot(10,6,Brass);Span(5,16,6,CordMint);
                Span(2,18,12,Granite(5));
                if(i==1)Span(1,16,3,CordLight);
            }

            void BreadKiln(int i)
            {
                Rect(1,10,14,11,Ink);Rect(2,9,12,11,Granite(3));
                Rect(3,6,10,6,Granite(3));Rect(5,3,6,6,Granite(2));
                Span(5,3,6,Granite(5));Span(4,7,8,Granite(5));Span(3,9,10,Granite(4));
                Rect(4,12,8,6,Ink);Span(5,11,6,Ink);Span(1,18,14,wood[3]);
                if(i<2)
                {
                    Stroke(8,4,7,6,Ink);Stroke(7,6,9,9,Ink);Dot(9,10,Ink);
                }
                if(i>0){Span(5,16,6,CordRed);Span(6,16,4,Brass);Dot(8,15,CordLight);}
                if(i==3){Span(1,20,14,Brass);Span(4,9,8,CordMint);}
            }

            void Beacon(int i)
            {
                Rect(6,3,4,19,Ink);Rect(7,4,2,17,wood[3]);Span(4,21,8,Ink);
                Rect(3,4,10,11,Ink);Span(5,3,6,Granite(4));
                Rect(4,5,8,8,i==0?stone[2]:wood[3]);
                Rect(5,6,6,6,i==0?stone[3]:i==1?wood[4]:wood[5]);
                if(i>0) Rect(6,7,4,4,i==1?wood[5]:wood[6]);
                Span(4,4,8,Granite(5));Span(4,13,8,Granite(3));
                if(i==3){Span(5,1,6,Brass);Span(4,15,8,CordMint);}
            }

            // A low stone crown holds the real embers above the water.
            // Broken reflected light below, with no dry pad or plank.
            void RiverStones(int i,int first=WaterBrazier)
            {
                Start(first+i,3457);
                Span(2,16,12,0x051825,171);Span(4,18,6,0x051825,152);
                Rect(2,11,12,4,Granite(0));Rect(3,10,10,6,Ink);
                for(int k=0;k<3;k++)
                {
                    Rect(3+3*k,10,3,2,Granite(3));
                    Span(3+3*k,10,2,Granite(5));
                    Rect(3+3*k,14,2,2,Granite(2));
                    Span(3+3*k,14,2,Granite(4));
                }
                Dot(2,12,Granite(4));Span(12,12,2,Granite(3));
                Span(4,12,7,wood[2]);Span(9,11,3,wood[2]);
                int water=dusk?0x486680:0x589798;
                Span(1,16,5,water);Span(10,16,5,water);Span(6,19,4,water,128);
                if(i==0)return;
                Rect(5,9,6,5,0xbe542a);
                Stroke(8,11,6+i,5+i%2,0xec782a,2);
                Span(5,10,6,0xf99d42);Rect(7,10,2,3,0xffdf79);
                Span(6+i,8,1,0xffcd59);Dot(4+i,8,0xf68737);
                Span(8-i,17,4,0xeea45b,183);
                Span(6+i,19,2,0xffcd79,138);Span(6+i%2,21,3,0xf9a151,82);
            }

            void FireStones(int i)
            {
                for(int v=0;v<8;v++)
                {
                    int a=8+(int)Math.Round(Math.Cos(.7854*v)*6);
                    int b=16+(int)Math.Round(Math.Sin(.7854*v)*3);
                    Rect(a-2,b-1,4,4,Ink);Rect(a-1,b-1,3,2,Granite(3));
                    Span(a-1,b-1,2,Granite(4));
                }
                Stroke(4,14,11,17,wood[2],2);Stroke(10,14,5,17,wood[3],2);
                if(i==0)return;
                Rect(5,10,6,6,CordRed);Span(6,9,5,CordLight);
                Rect(6,11,4,5,wood[5]);Stroke(7,12,6+i,5,CordLight,2);
                Span(7,15,3,wood[6]);
            }
        }
    }
}
