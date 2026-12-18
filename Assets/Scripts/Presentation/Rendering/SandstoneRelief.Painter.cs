using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SandstoneRelief
    {
        // Paint at game resolution from the upper left. The floor crosses cell
        // seams. The darker foundation is shared by stone, timber and quartz.
        sealed partial class Painter
        {
            readonly Color32[] pixels;
            int slot;
            static readonly Color32 Ink=C(0x191721), Deep=C(0x302432), Clay=C(0x764537),
                Rust=C(0x9a5841), Sun=C(0xd48753), EdgeLight=C(0xffce80);

            internal Painter(Color32[] ink) => pixels=ink;
            static Color32 C(int hex,int alpha=255)
                => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)alpha);

            void Dot(int x,int y,Color32 color)
            {
                if((uint)x<W && (uint)y<H)
                    pixels[(slot/Columns*H+H-1-y)*Width+slot%Columns*W+x]=color;
            }

            void Run(int x,int y,int len,Color32 color)
            {
                for(int i=0;i<len;i++) Dot(x+i,y,color);
            }

            void Foot(int center,int y,int r)
            {
                Run(center-r-1,y,2*r+3,C(0x211828,96));
                Run(center-r,y,2*r+1,C(0x211828,176));
                Run(center-r+1,y+1,2*r-1,C(0x211828,85));
            }

            internal void Draw(Sheet sheet)
            {
                if(sheet==Sheet.Pools) { DrawPools(); return; }
                bool limestone=sheet==Sheet.Limestone, shale=sheet==Sheet.Shale;
                for(slot=Floor;slot<Beds;slot++)
                    if(shale) ShaleFloor(slot%12*W,slot/12*H);
                    else if(limestone) Chalk(slot%12*W,slot/12*H); else Silt(slot%12*W,slot/12*H);
                // Four quiet variants share the local rock's midtones.
                int tone=shale ? 0x2b3549 : limestone ? 0x374247 : 0x553c36;
                for(slot=Backing;slot<ExtraFaces;slot++)
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                    Dot(x,y,C(tone+0x010101*(Salt(slot*W+x/3,y)%6)));
                DrawCourse(Beds,sheet);
                DrawCourse(Mason,sheet);
                if(limestone) DrawCourse(ExtraFaces,sheet);
                for(slot=Piles;slot<Needle;slot++) Scatter(slot-Piles);
                for(slot=Needle;slot<Up;slot++)
                    if(limestone) Flowstone(slot-Needle); else Spire(slot-Needle);
                slot=Up;Ladder();
                slot=Down;Descent();
                for(slot=Quartz;slot<Traveler;slot++) Seam(slot-Quartz);
                PeatWorksFigures.Draw(pixels,Width,Traveler,0,0);
                for(slot=Shadow;slot<MemoryRock;slot++) Shade(slot-Shadow);
                slot=Box;Strongbox();
                for(slot=Vent;slot<Stalker;slot++) FrostMouth(slot-Vent);
                slot=Stalker;PaleStalker();
                slot=Cache;
                if(limestone) { OrePocket(); return; }
                Ore();
                if(shale) return;
                for(slot=MemoryRock;slot<=MemoryFloor;slot++)
                    for(int y=0;y<H;y++)
                        Run(0,y,W,slot==MemoryFloor ? C(0x221d27)
                            : y<5 ? C(0x443340) : y==5 ? C(0x50393e) : y>20 ? C(0x181721) : C(0x362937));
            }

            void DrawCourse(int start,Sheet sheet)
            {
                for(int i=0;i<WallFrames;i++)
                {
                    slot=start+i;
                    int mask=i%Masks, variant=(i/Masks)%Faces, damage=i/(Masks*Faces);
                    if(start==Mason) Blocks(mask,variant);
                    else if(sheet==Sheet.Limestone) FlutedFace(mask,variant+(start==ExtraFaces?2:0));
                    else if(sheet==Sheet.Shale) ShaleFace(mask,variant);
                    else Cliff(mask,variant);
                    if(damage>0) Crack(variant,damage);
                }
            }

            void Silt(int ox,int oy)
            {
                // Broad, looping swathes of red sand interrupt the cool silt.
                // Short pale flakes sit along the grain, well below the contrast
                // of anything the player can collect.
                const float turn=2*Mathf.PI;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int i=ox+x,j=oy+y;
                    float u=i*turn/(12*W),v=j*turn/(12*H);
                    float wave=Mathf.Sin(2*u+3*v)+.65f*Mathf.Sin(3*u-4*v)+.45f*Mathf.Sin(u+7*v);
                    int grain=Salt(i/3,j)%23;
                    float k=wave+.12f*(grain%3);
                    int d=(int)(k*2.2f)*3+((grain==3 || grain==8)?3:0);
                    int spot=Salt(i/6,j/2);
                    if(spot%39==5 && i%6<=1+spot%4)
                        d+=j%2==0 ? -9 : 8;
                    if(Salt(i,j)%79<2) d+=7;
                    int silt=k<-.6f ? 6 : 0;
                    Dot(x,y,new Color32((byte)(99+d-silt),(byte)(70+d/2),(byte)(62-d/4+silt),255));
                }
            }

            void Shade(int mask)
            {
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int a=0;
                    if((mask&North)!=0) a=130-y*17+Salt(x,3)%16;
                    if((mask&East)!=0) a=Mathf.Max(a,62-(15-x)*14);
                    if((mask&West)!=0) a=Mathf.Max(a,115-x*23);
                    if((mask&South)!=0) a=Mathf.Max(a,50-(23-y)*16);
                    if(a>0) Dot(x,y,C(0x100f20,a));
                }
            }

            void Cliff(int m,int v)
            {
                bool down=(m&South)!=0;
                for(int x=0;x<W;x++)
                {
                    int ridge=(x+v*4)/5;
                    int lip=down ? 22 : 7+(ridge==1 ? 2 : ridge==2 ? -1 : 0);
                    int l=(m&West)==0 ? 1 : 0, r=(m&East)==0 ? 1 : 0;
                    for(int y=0;y<H;y++)
                    {
                        int f=y-lip;
                        int s=(y+x/7+v)%8;
                        bool edge=x<l || x>=W-r;
                        var color=Ink;
                        if(y==0 && (m&North)==0 || edge) color=Ink;
                        else if(f<0 || down)
                        {
                            color=Salt(x/4,y/3+v*5)%5==1 ? C(0x514051) : C(0x463445);
                            if(x==l && l==1 || y==1 && (m&North)==0) color=C(0x88554d);
                            if(x==14 && r==1) color=Deep;
                            if(Salt(x,y+39*v)%23==2) color=C(0x70505a);
                            if(down && x<3 && l==1 && y%7>1) color=x==1?Rust:Clay;
                            if(down && x>11 && r==1) color=x==12?Clay:Deep;
                        }
                        else if(y>=22) color=Ink;
                        else if(f==0) color=Sun;
                        else if(f==1) color=Rust;
                        else if(f==2 || f==7 || f>=12) color=Deep;
                        else if(x==14 && r==1 || (ridge==1 && f>7)) color=C(0x482c34);
                        else if(f==3 || f==8) color=f==3 ? C(0xb56344) : C(0x894432);
                        else color=f<7 ? Clay : C(0x603836);
                        if(!edge && f>=4 && !down && s==1 && f<12) color=C(0x55303a);
                        Dot(x,y,color);
                    }
                }
                if(!down)
                {
                    Run(2+v*7,7+v,3,C(0xeb9f61));
                    Run(9-v*5,12,3,Rust);
                    Run(8-v*4,20,4,C(0x392634));
                    Dot(2+7*v,16,Sun);
                }
            }

            void Blocks(int m,int v)
            {
                bool left=(m&West)==0,right=(m&East)==0;
                int lo=left?1:0,hi=right?14:15;
                for(int y=0;y<H;y++)
                {
                    Run(0,y,W,Ink);
                    if(y==0 && (m&North)==0 || y>21 && (m&South)==0) continue;
                    int row=y<7 ? 0 : (y-7)/5+1;
                    int cut=row==0 ? y : (y-7)%5;
                    int joint=row%2==0 ? 10 : 3;
                    for(int x=lo;x<=hi;x++)
                    {
                        if(cut==(row==0?6:4) || x==joint) continue;
                        bool lit=cut==0 || x==joint+1 || x==1 && left;
                        int alt=(v+row+(x>joint?1:0))%2;
                        Color32 c=row==0 ? (alt==0 ? C(0x67525b) : C(0x796269))
                            : alt==0 ? C(0x503d48) : C(0x604752);
                        if(lit) c=row==0 ? C(0x9e7d71) : C(0x916b60);
                        if(y==5) c=C(0xcd9265);
                        if(x==hi && right || row>0 && cut==3) c=Deep;
                        if(Salt(x+v*10,y)%31==4) c=C(0x48323a);
                        Dot(x,y,c);
                    }
                }
                Run(2+v,2,4,C(0x96807d));
                Run(7+v*2,4,2,C(0x46363f));
                if((m&South)==0) Run(0,23,W,C(0x241b23));
            }

            // The same seam persists from the first chip to the last blow.
            // Mirror it between faces. Even a failing wall still fills its cell.
            void Crack(int v,int damage)
            {
                int X(int x) => v==0 ? x : W-1-x;
                void Cut(int x,int y,int width,Color32 rim)
                {
                    for(int i=0;i<width;i++) Dot(X(x+i),y,Ink);
                    Dot(X(x+width),y,rim);
                }

                // Hairline across the cap.
                for(int y=1;y<=9;y++)
                    Cut(y<4?6:y<6?7:y<8?6:5,y,1,Sun);
                if(damage<2) return;

                // A fork splits off the upper corner and runs down the face.
                for(int i=0;i<7;i++)
                {
                    int y=6-i/2;
                    Dot(X(7+i),y+1,Sun);
                    Dot(X(7+i),y,Ink);
                }
                for(int y=10;y<=14;y++) Cut(5+(y-9)/2,y,1,Sun);
                if(damage<3) return;

                // A through-crack reaches the footing. A second course shears.
                for(int y=14;y<=21;y++)
                    Cut(y<16?8:y<19?7:8+(y-19)/2,y,2,Sun);
                for(int i=0;i<6;i++)
                {
                    int y=12+i/2;
                    Dot(X(6-i),y+1,Rust);
                    Dot(X(6-i),y,Ink);
                }
                Cut(5,9,2,EdgeLight);Cut(5,10,2,Sun);Cut(6,11,2,Sun);
                if(damage<4) return;

                // The cap chips away. Rubble gathers on the ground below it.
                for(int y=0;y<6;y++)
                    Cut(4+y/2,y,6-y/2,Clay);
                for(int y=7;y<=15;y++)
                    Cut(5+(y-7)/3,y,y<12?3:2,y%3==0?EdgeLight:Rust);
                Fragment(X(4),22,1,true);
                Fragment(X(10),22,0,false);
                if(damage<5) return;

                // Only the shoulders hold. Leave a dark, ragged interior
                // rather than revealing the floor or the space beyond.
                for(int y=2;y<=19;y++)
                {
                    int left=y<7 ? 4 : y<12 ? 3 : 5;
                    int right=y<5 ? 11 : y<14 ? 12 : 10;
                    Cut(left,y,right-left,Deep);
                    Dot(X(left-1),y,y%5==1?Sun:Clay);
                    if(y%4==1) Dot(X(right),y,Rust);
                }
                Fragment(X(9),14,1,false);
                Fragment(X(10),20,2,true);
                Fragment(X(5),21,2,false);
                Fragment(X(8),23,1,true);
                Run(1,22,2,Rust);Run(12,22,3,Clay);
            }

            void Fragment(int x,int y,int size,bool amber)
            {
                int w=size+2;
                Run(x-w,y,2*w+1,C(0x221924,155));
                for(int i=1;i<=size+2;i++)
                {
                    int r=w-(i+1)/2;
                    Run(x-r,y-i,2*r+1,Deep);
                    Run(x-r+1,y-i,2*r-1,amber?Clay:C(0x624550));
                    Run(x-r+1,y-i,r,amber?Rust:C(0x856165));
                    if(i==size+2) Run(x-r+1,y-i,r+1,amber?Sun:C(0xaa8171));
                }
            }

            void Scatter(int n)
            {
                int x=4+(n*3)%8, y=14+(n*2)%5;
                Foot(7,18,5);
                if(n==2 || n==6)
                {
                    Fragment(6,16,3,false);
                    Fragment(11,18,n==2?1:0,true);
                    Run(5,12,4,C(0xba9080));Run(4,14,4,Deep);
                }
                else if(n==3 || n==7)
                {
                    Fragment(3,17,0,true);
                    Fragment(9,13,n==3?1:0,false);
                    Run(8,19,5,Deep);Run(9,18,3,Rust);
                }
                else
                {
                    Fragment(x,y,n%3,n%2==0);
                    Fragment(x<8?11:4,17+n%2,n%2,n%3!=1);
                    Fragment(6+n%3,19,0,false);
                }
                Run(1+n%3,20,2,Clay);Dot(2+n%3,19,Sun);
                Dot(13,15+n%4,Sun);Dot(13,16+n%4,Deep);
                Dot(x-1,10,Clay);
            }

            void Strongbox()
            {
                // All accepted chest bodies share this face, even a disguise.
                Foot(7,21,6);
                Run(2,9,12,Ink);
                for(int y=10;y<=20;y++)
                {
                    Run(1,y,14,Ink);
                    if(y==14 || y==20) continue;
                    Run(2,y,12,y==10?Sun:y==11 || y==15 ? Rust:y>=18 ? C(0x563139):Clay);
                    for(int x=3;x<=11;x+=8)
                    {
                        Dot(x,y,Deep);
                        Dot(x+1,y,y==10 || y==15?C(0xbac1a1):C(0x748079));
                    }
                }
                Run(6,13,4,Ink);Run(6,15,4,Ink);Run(7,16,2,Ink);
                Run(7,13,2,EdgeLight);Run(7,14,2,Sun);Dot(7,15,Sun);
                Run(5,10,6,EdgeLight);Run(5,18,5,Deep);
            }

            void Ore()
            {
                Foot(8,20,7);
                Fragment(8,19,5,false);Fragment(12,20,0,false);
                Run(4,14,5,Deep);Run(7,15,6,Deep);
                Run(4,13,3,Sun);Dot(6,13,EdgeLight);Run(7,14,2,Sun);
                Run(10,15,2,EdgeLight);Dot(5,17,Sun);Dot(6,17,EdgeLight);
            }

            void Spire(int v)
            {
                int c=7+v;
                Foot(8,21,7);
                Fragment(4,18,1,true);
                for(int y=0;y<19;y++)
                {
                    int r=1+y/5;
                    int x=c+(y<6?1:0);
                    Run(x-r,2+y,2*r+1,Ink);
                    Run(x-r+1,2+y,2*r-1,Clay);
                    Run(x,2+y,r-1,Deep);
                    Dot(x-r+1,y+2,y<5 ? EdgeLight : Sun);
                    if(y>11) Dot(x-1,2+y,Rust);
                }
                Dot(c+1,1,Ink);
                Fragment(11,21,1,false);
                Run(2,20,3,Deep);
            }

            void Ladder()
            {
                Foot(8,21,7);
                Run(3,1,10,Ink);
                for(int y=2;y<21;y++)
                {
                    Run(2,y,12,Ink);
                    Run(4,y,8,y<9 ? C(0x1d2e35) : Deep);
                    if(y%4==0)
                    {
                        Run(4,y,8,Sun);Run(5,y,4,EdgeLight);
                        Run(4,y+1,8,Clay);Run(4,y+2,8,Ink);
                    }
                    foreach(int x in new[]{2,11})
                    {
                        Dot(x,y,C(0x211920));
                        Dot(x+1,y,y%9<2?C(0x85aba0):C(0xc78547));
                        Dot(x+2,y,y%9<2?C(0x385861):C(0x77402b));
                    }
                }
                Run(1,21,4,Ink);Run(11,21,4,Ink);
                Run(2,20,2,Sun);Run(12,20,2,Sun);
                Run(4,1,8,C(0x74ad9b));Run(6,0,5,C(0x405f58));
            }

            void Descent()
            {
                Foot(7,20,7);
                for(int y=5;y<=20;y++)
                {
                    int x=1+(y-5)/5;
                    Run(x,y,16-x*2,Ink);
                    Dot(x,y,Sun);Dot(15-x,y,Clay);
                    if(y%4==1 && y<17)
                    {
                        Run(x+1,y,14-x*2,y==5 ? EdgeLight : Sun);
                        Run(x+1,y+1,14-x*2,y==5 ? Rust : Clay);
                    }
                }
                Fragment(3,21,0,false);Fragment(12,21,0,false);
            }

            void Seam(int v)
            {
                Foot(8,20,7);
                Fragment(6,19,3,false);
                Fragment(12,20,1,true);
                Crystal(10-v*4,5,12,1);
                Crystal(4+v*6,10,8,-1);
                Fragment(7,21,1,false);
                Crystal(10+v,14,5,1);
                Run(4,18,3,C(0x489389));
                Dot(7,18,C(0xb6ffcf));
            }

            void Crystal(int x,int y,int height,int slope)
            {
                for(int i=0;i<height;i++)
                {
                    int c=x+slope*(height-i)/4;
                    int r=i==0 ? 1 : 2;
                    Run(c-r,y+i,r*2+1,Ink);
                    Dot(c,y+i,i<3?C(0xd6ffe0):C(0x42d7ac));
                    if(i>0)
                    {
                        Dot(c-1,y+i,i<height/2?C(0x86ffcd):C(0x43a38b));
                        Dot(c+1,y+i,C(0x226271));
                    }
                }
            }
        }
    }
}
