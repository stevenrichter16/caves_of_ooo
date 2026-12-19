using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Two staggered halves for each state. These share the terrain atlas
        // and change by tile selection when the actual harvest is committed.
        const int FieldFrames = 6;
        readonly Tile[] crops;

        readonly partial struct Painter
        {
            const int Soil=0x583d27, Bark=0x6a4529, Ochre=0xb47538, Straw=0xebb64d;
            const int Root=0x383619, Lip=0x4c651d, Blade=0x839f2a, Sun=0xbbc545;

            static int Fleck(int x,int y)
            {
                uint n=unchecked((uint)(x*3719+y*1793+109));
                n=unchecked((n^(n>>11))*2654435761u);
                return (int)((n^(n>>15))&0x7fff);
            }

            // Round the free corners in silhouette, then carry the same curve
            // down the bank face. Successive tiles sample one turf texture.
            internal void DrawBank(UpperLevelLayout plan,int x,int y,int first)
            {
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool south=!plan.TrySupport(x,y+1,out _), north=!plan.TrySupport(x,y-1,out _);
                bool step=plan.TryStair(x,y,out var foot);
                bool side=step && foot.y==y;
                for (int i=0;i<16;i++)
                {
                    int u=(x-first)*16+i;
                    int edge=west ? i : east ? 15-i : 16;
                    int corner=edge==0 ? 10 : edge==1 ? 7 : edge<4 ? 5 : edge<6 ? 3 : edge<9 ? 2 : edge<12 ? 1 : 0;
                    int k=Fleck(u,y);
                    int rise=south && !step ? corner : 0;
                    int cap=Lift+rise;
                    int end=Lift+24-(north ? corner : 0);
                    int rim=1+Fleck(u/4,y)%2;
                    for (int j=cap;j<end;j++)
                    {
                        int v=24*(Zone.Height-y)+j;
                        int n=Fleck(u,v);
                        int c=n%11==0 ? 0x759333 : n%7==0 ? 0x597a22 : n%5==1 ? 0x688828 : 0x63842a;
                        if (n%83==0) c=0x9fb441;
                        if (edge<4 && !side) c=n%3==1 ? Blade : Lip;
                        if (n%53==0) c=0x535f1a;
                        if (edge<rim && !side) c=edge==0 ? Root : east ? Lip : Blade;
                        if (north && j>=end-4) c=j==end-1 ? Root : j==end-2 ? Lip : n%2==0 ? Sun : Blade;
                        if (south && !step && j<cap+2) c=j==cap ? Lip : (n%4==0 ? Sun : Blade);
                        Dot(i,j,c);
                    }
                    if (k%23==1 && i>=2 && i<14 && edge>=4 && !step)
                    {
                        int at=cap+4+k%8;
                        Fill(i,at,1,3,Lip);
                        Dot(i-1,at+1,Blade); Dot(i+1,at+1,Sun);
                        Dot(i,at+3,k%3==1 ? 0xf8db8a : Blade);
                    }
                    if (north && k%4==1) Fill(i,end-3,1,3,Blade);
                    if (!south) continue;
                    if (step)
                    {
                        FlightColumn(i,0,Lift);
                        continue;
                    }
                    int toe=rise+2+k%2;
                    // Soil, roots and irregular fieldstones. Keep the extra
                    // contact shadow strictly below the physical cut.
                    Fill(i,rise,1,toe-rise,0x19200f,118);
                    Fill(i,toe,1,cap-toe,Soil);
                    for(int j=toe+1;j<cap;j++)
                    {
                        int v=j-rise, n=Fleck(u,j);
                        int b=(u+(v<9 ? 6 : 0))/9;
                        int seam=Fleck(b,3)%3+8;
                        int r=(u+(v<9 ? 6 : 0))%9;
                        int c=v<seam ? 0x735237 : 0x966035;
                        bool stone=Fleck(b,v<9 ? 1 : 2)%3!=1;
                        if(stone && r>0 && v!=seam)
                        {
                            c=v<6 ? 0x655138 : v==seam-1 || v==14 ? 0xc29960 :
                                r<3 ? 0xaa875c : 0x876746;
                            if(n%11==0)c=0x715034;
                        }
                        else if (n%7==0)c=0x533321;
                        if (v==seam || r==0) c=0x49351e;
                        if (edge==0) c=Root;
                        Dot(i,j,c);
                    }
                    int fringe=2+Fleck(u/3,y)%3+k%3;
                    Fill(i,cap-fringe,1,fringe,Root);
                    Fill(i,cap-fringe+1,1,fringe-1,k%3==0 ? 0x5e7719 : Lip);
                    if(k%5==0) Fill(i,cap-3,1,4,Blade);
                    if(k%4==0) Dot(i,toe+1,Blade);
                }
                if (side)
                    for(int i=0;i<8;i++) for(int j=0;j<16;j++)
                        Dot(i,Lift+3+j,Fleck(i,j)%4==1 ? 0xafa041 : 0x938233);
                if(step && south)
                    for(int j=0;j<12;j++)for(int i=2;i<14;i++)
                        if(Fleck(i,j)%13>=j) Dot(i,Lift+j,Fleck(i,j)%4==0 ? 0x9f9138 : 0xa79936);
            }

            void FlightColumn(int i,int startY,int height)
            {
                for(int j=0;j<height;j++)
                {
                    int c=(j%6) switch { 0=>Root, 1=>Bark, 2=>0x996332, 3=>0xc18e4d, 4=>0xdfb16a, _=>0xf8d88a };
                    if(i==0 || i==15)c=Root;
                    if(i==1 || i==14)c=j%6==0 ? Soil : Ochre;
                    if((i==3 || i==12) && j%6==4)c=Soil;
                    Dot(i,startY+j,c);
                }
            }

            internal void FieldSteps(bool west)
            {
                if (!west)
                {
                    Fill(0,3,16,6,Root,107);
                    for(int i=0;i<16;i++) FlightColumn(i,6,18);
                    return;
                }
                for(int i=0;i<16;i++)
                {
                    int top=4+i/4*5;
                    int slope=2+i;
                    Fill(i,slope-2,1,5,Root,135);
                    Fill(i,slope,1,top+4-slope,Soil);
                    Fill(i,slope+1,1,top+3-slope,Ochre);
                    if(i%4==0 && i>0) Fill(i,top-5,1,7,Bark);
                    Fill(i,top,1,19,Root);
                    Fill(i,top+1,1,17,(i%4) switch { 0=>Bark, 1=>Ochre, 2=>0xe6b668, _=>0xf3d390 });
                    if(i%4==2) { Dot(i,top+3,Soil); Dot(i,top+15,Soil); }
                }
            }

            internal void Grain(int frame)
            {
                int state=frame/2;
                int half=frame%2;
                for(int j=0;j<24;j++) for(int i=0;i<16;i++)
                {
                    int u=half*16+i, n=Fleck(u,j);
                    if(u==0 || u==31) { Dot(i,j,n%3==0 ? Lip : 0x78651e);continue; }
                    int c=n%7==0 ? 0x976830 : u%5==1 ? 0x623f21 : 0x805a2b;
                    if(n%13==0) c=0xa67c38;
                    if(u%5==2 && n%4!=0) c=0x966c31;
                    Dot(i,j,c);
                }
                if(state==0)
                {
                    // Worked soil and a few green shoots in the empty drills.
                    for(int i=2;i<16;i+=5) for(int j=0;j<24;j+=4)
                    {
                        int n=Fleck(i+16*half,j);
                        int h=j+n%3;
                        if(n%3==0) continue;
                        Dot(i,h,Soil); Dot(i+1,h+1,0xc59540);
                        if(n%4==0) { Dot(i,h+1,Lip); Dot(i-1,h+2,Blade); Dot(i+1,h+2,Sun); }
                    }
                    return;
                }
                for(int j=18;j>=0;j-=6) for(int i=2;i<16;i+=5)
                {
                    int seed=Fleck(i+16*half,j);
                    int baseY=j+(seed%3);
                    if(state==2)
                    {
                        Fill(i,baseY,1,3,Straw);
                        Fill(i-1,baseY,1,2,0xc28433);
                        Dot(i+1,baseY+1,0xffd070);
                        if(seed%3==0) Fill(i-2,baseY+4,3,1,0xd9a646);
                        continue;
                    }
                    // Bending ears and a dark under-leaf make even a single
                    // uncut patch visible at the ordinary one-pixel zoom.
                    int h=8+seed%4, ear=baseY+h;
                    Fill(i-1,baseY,2,h,Root);
                    Fill(i,baseY,1,h,Straw);
                    Dot(i+1,baseY+2,Blade); Dot(i+2,baseY+3,Sun);
                    Dot(i-2,baseY+3,Lip); Dot(i-2,baseY+4,Blade);
                    Fill(i-1,ear-4,3,5,0x7b4113);
                    Fill(i,ear-4,1,5,0xffdd52);
                    Dot(i-1,ear-3,0xffbb21); Dot(i+1,ear-2,0xd87c0c);
                    Dot(i-1,ear-1,0xffe478); Dot(i+1,ear,0xffba23);
                    Dot(i,ear+1,0xfff4ad); Dot(i+1,ear+2,0xffe799);
                }
            }
        }
    }
}
