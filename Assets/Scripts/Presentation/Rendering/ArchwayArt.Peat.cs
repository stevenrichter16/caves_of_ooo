using System;
using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly Tile[] rushBaskets;

        readonly partial struct Painter
        {
            // Top turf and the undercut are one silhouette. World columns
            // carry the alternating wet seams past the tile boundaries.
            internal void DrawPeatRim(UpperLevelLayout plan,int x,int y,bool knoll=false)
            {
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), rear=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                bool across=stair && foot.y==y;
                for (int i=0;i<16;i++)
                {
                    int u=x*16+i, k=Fleck(u,y);
                    int edge=west ? i : east ? 15-i : 16;
                    int curve=edge switch { 0=>9,1=>7,2=>5,3=>4,4 or 5=>3,6 or 7=>2,8 or 9=>1,_=>0 };
                    int soft=(int)Math.Round(Math.Sin(u*.081)+1);
                    int rise=front && !stair ? curve+soft : 0;
                    int cap=Lift+rise, limit=Lift+24-(rear && !across ? curve+soft : 0);
                    int rim=1+Fleck(u/5,y)%2;
                    for (int j=cap; j<limit; j++)
                    {
                        int v=24*(Zone.Height-y)+j;
                        int n=Fleck(u,v), patch=Fleck((u+v/4)/9,v/6);
                        int color=patch%4==0 ? 0x59783f : 0x66813f;
                        if (n%7==0) color=0x486c42;
                        else if (n%11==0) color=0x748b42;
                        else if (n%29==0) color=0x829344;
                        if (n%91==0) color=0x97a44d;
                        if(edge<rim && !across) color=edge==0 ? 0x25371b : 0x9ba439;
                        if(rear && j>=limit-3) color=j==limit-1 ? 0x303e19 : n%2==0 ? 0x859936 : 0x566d1b;
                        if(front && !stair && j<cap+rim) color=n%3==0 ? 0x9ca839 : 0x748c25;
                        if(stair && (across ? i>2 && i<13 : j<cap+6)) color=n%3==0 ? 0xa2863d : 0x967637;
                        Dot(i,j,color);
                    }
                    // Flecks of sedge and straw stand on the rim only.
                    if (!stair && edge>3 && i>1 && i<14 && (rear || front) && k%13==1)
                    {
                        int tip=rear ? limit-6 : cap+2;
                        Fill(i,tip,1,4,0x39551b);
                        Dot(i-1,tip+2,0x9ca938); Dot(i+1,tip+3,0xc3b941);
                        Dot(i,tip+4,0xebe392);
                    }
                    if(!front) continue;
                    if(stair && !across) { FlightColumn(i,0,Lift); continue; }

                    int toe=rise+3;
                    Fill(i,rise,1,3,0x131d13,117);
                    int seam=6+Fleck(u/7,2)%2;
                    for(int j=toe;j<cap;j++)
                    {
                        int d=j-rise, n=Fleck(u,j);
                        int c=d<6 ? 0x281d1b : d<=seam ? 0x493029 :
                            d<10 ? 0x37211a : d<13 ? 0x6a3b23 : 0x4d2c1f;
                        if (d==seam+1 || d==14) c=0x251c18;
                        if (n%9==0) c=d>8 ? 0x92552c : 0x573323;
                        if (n%13==0 || d==3) c=0x1f1814;
                        if ((u+2*y)%17==0 && d<12) c=0x211a14;
                        Dot(i,j,c);
                    }
                    int root=2+Fleck(u/3,y)%3;
                    if(k%11==0) Fill(i,cap-8,1,7,0x9b6b38);
                    Fill(i,cap-root,1,root,0x263513);
                    Fill(i,cap-root+1,1,root-1,k%2==0 ? 0x456220 : 0x53691d);
                    if(k%4==0) Fill(i,cap-2,1,4,0x82972c);
                    if(k%11==1) Dot(i,toe+1,0x61771f);
                }
                // Damp tussocks and cotton grass grow in loose groups along
                // the edges. Leave gaps and a legible lane between both stairs.
                if(knoll && !stair && (rear || east || west || front))
                {
                    for(int i=0;i<3;i++)
                    {
                        int n=Fleck(3*x+i,y), a=3+n%10, low=Lift+6+n%9;
                        int h=4+n%7;
                        Sedge(a,low,h,n,false);
                        if (n%4==2)
                        {
                            Fill(a,low+h-1,2,3,0x926222);
                            Dot(a,low+h+1,0xffcb56);
                        }
                    }
                }
                int group=Fleck(x/3,y);
                if(!stair && (rear || (west||east) && group%3!=0 || Fleck(x,y)%4==0))
                {
                    int count=rear ? 5 : 3;
                    for (int q=0;q<count;q++)
                    {
                        int v=Fleck(x*7+q,y);
                        int at=3+v%10;
                        if((west && at<7 || east && at>8) && (front || rear)) continue;
                        int root=Lift+(rear ? 9 : 4)+v%6;
                        Sedge(at,root,3+(v>>4)%(rear ? 10 : 5),v,group%4==1 || v%8==3);
                    }
                }
                // Timber stays interrupt long, exposed faces. These are part
                // of the vertical face and never extend into the tile below.
                if (!knoll && front && !stair && !west && !east && x%7==3)
                {
                    Fill(1,12,14,4,Pitch); Fill(2,13,12,2,0x82532b);
                    Fill(2,14,12,1,0xc78846);
                    for(int j=0;j<11;j++)
                    {
                        int a=2+j/3;
                        Fill(a,3+j,4,1,Pitch); Fill(12-j/3,3+j,3,1,Pitch);
                        Dot(a+1,j+3,0xcb904f); Dot(a+2,j+3,0x764121); Dot(13-j/3,j+3,0x86522d);
                    }
                    Dot(5,13,0xbda56d); Dot(10,13,0xbda56d);
                }
            }

            void Sedge(int x,int y,int height,int n,bool cotton)
            {
                Fill(x-3,y,6,1,0x324622);
                Fill(x-2,y+1,4,1,0x435825);
                int a=(n&1)==0 ? 1 : -1;
                for(int j=1;j<height;j++)
                {
                    Dot(x,y+j,0x293c18);
                    Dot(x+a,y+j,0x9b9d38);
                    if(j*2<height+1)
                    {
                        Dot(x-a,y+j,0x657d21);
                        Dot(x-2*a,y+j+1,0xafab41);
                    }
                }
                Dot(x+a,y+height,0xd3c95c);
                Dot(x-2*a,y+2,0x92a339);
                if(!cotton) return;
                Fill(x-1,y+height,3,2,0x9d7845);
                Fill(x-1,y+height+1,2,2,0xf0dea4);
                Dot(x+1,y+height+1,0xc9bc85);
                Dot(x,y+height+3,0xfaf0bd);
            }

            // A low wicker mat tied to two split poles. A flattened verge
            // separates it from the standing rushes. It remains walkable.
            internal void DryingReeds(int piece)
            {
                int col=(piece-1)%5, row=(piece-1)/5;
                for (int i=0;i<16;i++) for (int j=0;j<24;j++)
                {
                    int u=16*col+i, v=(1-row)*24+j+5;
                    int n=Fleck(u,v);
                    int side=Math.Min(u,79-u), end=Math.Min(v,47-v);
                    int d=Math.Min(side,end);
                    if (d<4+n%5) continue;
                    int c=n%5==1 ? 0x8c7a36 : n%7==1 ? 0x72632b : 0x766b31;
                    if (side>10 && v>=9 && v<=36)
                    {
                        c=0x49351c;
                        if(v<12) c=0x43371a;
                        else if (side==11 || v==12 || v==36) c=0x352315;
                        else if(side<15) c=side==12 ? 0xe4ac5c : 0x915a28;
                        else if(v%3==0) c=0x886729;
                        else c=n%6==0 ? 0xad7d34 : v%3==1 ? 0xd3ac5c : 0xb18b3d;
                        if (side>=15 && v>=13 && v<36 && (u-4)%12<2 && v%6<4)
                            c=(u-4)%12==0 ? 0x5b3519 : 0xd3b65e;
                        if(side>=15 && v>=35 && v<=36 && n%3==0) c=0xd5b36a;
                        if ((side==12 || side==13) && (v==14 || v==33)) c=0xffcc67;
                    }
                    Dot(i,Lift+j,c);
                }
            }

            // The open weave shows fullness without depicting specific loot.
            internal void RushBasket(bool filled)
            {
                Fill(2,0,13,3,0x15210d,114);
                for(int y=2;y<12;y++)
                {
                    int start=y<4 ? 3 : y<7 ? 2 : 1;
                    Fill(start,y,16-2*start,1,0x321f12);
                    for(int x=start+1;x<15-start;x++)
                    {
                        int c=(y&1)==0 ? 0x824421 : (x+y)%3==0 ? 0x9d5c2e : 0xd29747;
                        if(x>10)c=y%2==0 ? 0x552b19 : 0x915026;
                        Dot(x,y,c);
                    }
                }
                Fill(2,10,12,3,0x432511); Fill(3,11,10,2,0xc78a39);
                Fill(3,9,10,3,0x241712); Fill(2,9,12,1,0xe5b253);
                if(filled)
                {
                    Fill(4,10,8,4,0x361e14); Fill(5,11,6,2,0x88522c);
                    Fill(5,13,5,1,0xb87d47); Fill(7,10,1,4,0xe0be77);
                }
                Dot(3,8,0xf4d075); Dot(12,8,0xf4d075);
            }
        }
    }
}
