using System;
using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int SaltFrames=5;
        readonly Tile[] saltWork;
        readonly partial struct Painter
        {
            const int Umber=0x673927, Sienna=0x9a5031, Rust=0xb66439,
                StrawRock=0xf6c878, Limestone=0xffe5a0, OchreRock=0xda8f4e;

            // Almost straight bedding lines. Let one pixel drift across
            // several cells, with broader turns confined to the ends.
            internal void SaltShelf(UpperLevelLayout plan,int x,int y,bool deposit,bool shore)
            {
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), rear=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                bool side=stair && foot.y==y;
                bool iron=plan.StairCount>2;
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i, edge=Math.Min(west ? i : W,east ? 15-i : W);
                    int bend=edge switch { 0=>6,1=>4,2=>3,3 or 4=>2,5 or 6=>1,_=>0 };
                    int ripple=((u/57+y)&1);
                    int rise=front && !stair ? bend+ripple : 0;
                    int cap=Lift+rise, limit=Lift+24-(rear && !side ? bend+ripple : 0);
                    for(int j=cap;j<limit;j++)
                    {
                        int v=(Zone.Height-y)*24+j, n=Fleck(u,v);
                        int band=(v+u/7)/14;
                        int plate=(u+band*13+v/4)/22;
                        int c=(Fleck(plate,band)%4) switch
                        {
                            0=>0xe2a85f, 1=>0xeab36e, _=>0xe7ac65
                        };
                        int joint=(u+band*13+v/4)%22;
                        if(iron) c=(Fleck(plate,band)%3) switch {0=>0xca8050,1=>0xd48a54,_=>0xd88f5c};
                        bool fissure=joint==0 && n%4!=0 || (v+u/7)%14==0 && n%3!=0;
                        if(fissure) c=iron ? 0xb9734c : 0xcd914f;
                        else if(n%19==0) c=0xf4bf78;
                        else if(n%29==0) c=0xd59c54;
                        if(n%113==0) c=Limestone;
                        // A falling tide leaves interrupted rims of powdered
                        // salt across the sand. Work in world pixels so the
                        // mineral bands continue over the joins of the shelf.
                        if(shore)
                        {
                            int line=(v+u/7+Math.Abs(u%84-42)/5)%55;
                            int lip=Math.Min(edge,Math.Min(rear ? limit-j-1 : W,front ? j-cap : W));
                            c=fissure && n%2==0 ? 0xd49158 : n%7==0 ? 0xefbc7d : 0xe3a264;
                            if(line<3 && Fleck(u/11,v/9)%5<3 || lip<4)
                            {
                                if(lip==1 || line==0 && n%3==0) c=0xffe6b2;
                                else if(n%2==0) c=n%4==0 ? 0xf9d697 : 0xf4c280;
                            }
                            else if((line<5 || lip<7) && n%8==0) c=0xffdda1;
                        }
                        if(deposit && j>Lift+1 && j<Lift+12)
                        {
                            int ring=(i-8)*(i-8)+3*(j-Lift-6)*(j-Lift-6);
                            if(ring<34) c=ring<15 ? 0x955632 : OchreRock;
                            if(ring>=28 && ring<=55 && n%3!=0) c=n%4==0 ? Limestone : StrawRock;
                        }
                        if(edge<2 && !side) c=edge==0 ? Sienna : StrawRock;
                        if(rear && j>=limit-2) c=j==limit-1 ? Sienna : StrawRock;
                        if(front && j<cap+2 && (!stair || side)) c=j==cap ? OchreRock : Limestone;
                        if(stair && !side && j<cap+4) c=StrawRock;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    if(stair && !side) { CutStone(i,0); continue; }
                    Fill(i,rise,1,5,0x49251d,shore ? (byte)158 : (byte)136);
                    for(int d=3;d<Lift;d++)
                    {
                        int n=Fleck(u,d+y*24);
                        int fracture=(u+((d+y)%9==2 ? 1 : 0)+y*9)%19;
                        int c=d switch
                        {
                            3=>Umber, 4 or 5=>0x85422c, <10=>Sienna,
                            10=>0x8c452b, <15=>Rust, 15=>0xa7512d, _=>OchreRock
                        };
                        if(iron && d>6) c=d<11 ? 0x994633 : d==15 ? 0x99422a : 0xb65835;
                        if(shore)
                        {
                            // Dry laminated sand, a darker wet seam below
                            // the cap and short salt drips hanging off its rim.
                            int stratum=d+(u/52)%2;
                            c=stratum switch
                            {
                                <=4=>Umber, <=7=>0x9d5230, 8=>0x824329,
                                <=11=>0xc16a38, 12=>0xda8951, 13=>0xa65732, _=>0xda8649
                            };
                            if(d>=Lift-1-(Fleck(u/3,y)%4) && n%6!=0) c=0xf1b97a;
                        }
                        if(fracture==0 || edge==0) c=Umber;
                        else if(fracture==1 || n%13==0) c=d<9 ? Rust : OchreRock;
                        if(d>=14 && n%12==0) c=StrawRock;
                        Dot(i,rise+d,c);
                    }
                }
            }

            void CutStone(int i,int startY)
            {
                for(int d=0;d<18;d++)
                {
                    int c=(d%9) switch {0=>Umber,1 or 2=>Sienna,3=>Rust,4=>StrawRock,5=>Limestone,_=>OchreRock};
                    if((i+d/9*4)%12==0 && d%9>=6) c=Rust;
                    if(i==0 || i==15) c=Umber;
                    else if(i==1 || i==14) c=Rust;
                    Dot(i,startY+d,c);
                }
            }

            internal void SaltSteps(bool across,bool fromWest)
            {
                if(!across)
                {
                    Fill(0,3,16,4,0x482218,112);
                    for(int i=0;i<16;i++) CutStone(i,6);
                    return;
                }
                for(int i=0;i<16;i++)
                {
                    int x=fromWest ? i : 15-i;
                    int rise=(i/4)*5+2;
                    Fill(x,0,1,rise+3,0x482218,105);
                    Fill(x,3,1,rise+1,i%4==0 ? Umber : Sienna);
                    Fill(x,rise,1,23,Umber);
                    Fill(x,rise+2,1,19,(i%4) switch {0=>Sienna,1=>OchreRock,2=>Limestone,_=>StrawRock});
                    if(i%4==0) Fill(x,rise-4,1,9,Umber);
                    Dot(x,rise+21,OchreRock);
                }
            }

            internal void SaltGoods(int kind)
            {
                if(kind==0)
                {
                    Fill(1,4,14,3,Umber,126);
                    Fill(3,3,10,2,Umber,100);
                    Spike(3,5,8); Spike(12,5,11); Spike(7,6,15); Spike(9,4,6);
                    Dot(1,5,Limestone);Dot(14,4,Limestone);Dot(5,4,0xfff9ed);
                }
                if(kind==1)
                {
                    Fill(2,3,12,3,Umber,106);
                    for(int i=0;i<10;i++)
                    {
                        int h=2+Math.Min(i,9-i)/2;
                        Fill(3+i,4,1,h,0x9896a9);
                        Fill(3+i,5,1,h-1,i%3==0 ? 0xdcdce1 : 0xfff9e4);
                    }
                    Dot(1,5,0xfff9e4);
                }
                if(kind==2)
                {
                    Fill(1,3,14,8,Umber); Fill(2,5,12,6,StrawRock);
                    Fill(3,6,10,4,Rust); Fill(3,6,10,3,0xce8849);
                    Fill(4,6,7,1,0xf6e1b9); Dot(6,7,Limestone); Dot(10,8,Umber);
                }
                if(kind==3)
                {
                    Fill(3,4,10,2,Umber,100);
                    Fill(4,5,6,3,Umber);Fill(5,6,4,3,0x6395a8);
                    Fill(5,8,3,1,0xb7d6d0);Dot(11,8,0x477899);Dot(12,7,Sienna);
                }
                if(kind==4)
                {
                    for(int i=0;i<15;i++)
                    {
                        int v=9+Math.Abs(i-9)/3;
                        Dot(i,v,0xc78e51);Dot(i,v+1,Limestone);
                    }
                }
            }

            void Spike(int x,int y,int height)
            {
                for(int j=0;j<height;j++)
                {
                    int w=Math.Min(2,height-1-j);
                    Fill(x-w,y+j,2*w+1,1,0x5e4d60);
                    if(w==0) continue;
                    Fill(x-w+1,y+j,w,1,0xfff8e4);
                    Fill(x+1,y+j,w-1,1,0xadb3ce);
                    if(j<3) Dot(x,y+j,0xded5d1);
                }
            }
        }
    }
}
