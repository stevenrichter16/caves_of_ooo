using System;
using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly Tile ration;
        readonly partial struct Painter
        {
            const int Mortar=0x6c3526, Brick=0xb7653f, Rim=0xf3b568, SandLight=0xffd88c;

            internal void DrawPortico(Zone z,int x,int y)
            {
                var plan=z.UpperLayout;
                bool front=!plan.TrySupport(x,y+1,out _), rear=!plan.TrySupport(x,y-1,out _);
                bool west=!plan.TrySupport(x-1,y,out _), east=!plan.TrySupport(x+1,y,out _);
                bool stair=plan.TryStair(x,y,out var foot), side=stair && y==foot.y;
                bool shade=z.GetCell(x,y,WalkLevel.Upper).IsInterior;
                // The surviving mosaic is set into the paving, never a loose object.
                int axis=0;
                while(plan.TrySupport(x-axis-1,y,out _)) axis++;
                int row=0;
                while(plan.TrySupport(x,y-row-1,out _)) row++;
                bool twin=plan.Count==30;
                int bay=0;
                if(shade)
                    while(z.GetCell(x-bay-1,y,WalkLevel.Upper)?.IsInterior==true) bay++;

                for(int i=0;i<W;i++)
                {
                    int edge=Math.Min(west ? i : W,east ? 15-i : W);
                    int bend=front && !stair ? edge switch {0=>5,1=>3,2=>2,3=>1,_=>0} : 0;
                    int u=x*W+i;
                    for(int j=Lift+bend;j<Lift+24;j++)
                    {
                        int v=24*y+Lift+23-j;
                        int stone=(u+9*(v/8))%19;
                        int n=Fleck(u,v);
                        int c=(Fleck((u+9*(v/8))/19,v/8)%3) switch
                        {
                            0=>0xd8975c,1=>0xe2a466,_=>0xd99c61
                        };
                        if(stone==0 || v%8==0) c=0xc08451;
                        else if(v%8==1 || n%53==0) c=0xefb477;
                        else if(n%23==0) c=0xcc8955;
                        if(!shade && (row==1 || row==2))
                        {
                            int a=axis*16+i-(twin ? 63 : 47),b=24*(2-row)+j-Lift-23;
                            int r=a*a+b*b*2;
                            int wear=Fleck((a+40)/4,(b+40)/4);
                            if(r<579 && wear%7!=0 && n%11!=0)
                            {
                                int step=Math.Abs(a)+Math.Abs(2*b);
                                if(r>478) c=r>540 ? 0xb87348 : 0xf3bd75;
                                else if(r>387) c=n%4==0 ? 0xc88558 : 0xa65d3c;
                                else if(step<17 || Math.Abs(a)<3 || Math.Abs(b)<2)
                                    c=r<59 ? 0xe5a45c : step<13 ? 0xba6340 : 0xedbe80;
                                if(stone==0 || v%8==0) c=0xb67c52;
                            }
                        }
                        if(shade)
                        {
                            c=stone==0 || v%8==0 ? 0x714137 : n%9==0 ? 0x96523e : 0x885044;
                            if(j==Lift+1) c=0xb56741;
                            if(j==Lift+2) c=(i%4)<2 ? 0xe79856 : 0x664538;
                            if(j>33 && (bay%3==0 && i<7 || bay%3==2 && i>=9)) c=0x5c3934;
                        }
                        if(edge<3 && !side) c=edge==0 ? Mortar : edge==1 ? SandLight : Brick;
                        if(front && j-Lift-bend<3 && !stair)
                            c=j-Lift-bend==2 ? SandLight : u%12==0 ? Brick : Rim;
                        if(rear && j>39 && !shade) c=j==41 ? Mortar : Rim;
                        Dot(i,j,c);
                    }
                    if(shade) Vault(bay%3*W+i,i);
                    else if(rear && edge<8)
                    {
                        // Snapped returns with a lower missing course on the outside.
                        int h=44+(edge>2 ? 6 : 1)+(east ? 5 : 0);
                        Fill(i,35,1,h-35,Mortar);
                        for(int j=36;j<h;j++)
                            Dot(i,j,edge==0 || edge==7 || j%5==0 ? Mortar : j>=h-2 ? Rim : Brick);
                        Dot(i,h-1,edge==0 ? Mortar : SandLight);
                    }
                    if(!front) continue;
                    if(stair && !side) { CourtTreads(i,0); continue; }
                    Fill(i,bend,1,5,0x48231c,158);
                    for(int j=3;j<Lift;j++)
                    {
                        int f=(u+j/5*6)%13;
                        int c=j<6 ? 0x8f442d : j<11 ? 0xad5431 : Brick;
                        if(f==0 || j%5==0 || edge==0) c=Mortar;
                        else if(j%5==4) c=j>10 ? 0xdf8851 : 0xc36a42;
                        else if(Fleck(u,j)%17==0) c=0x99452c;
                        if(j==17) c=u%12==0 ? Mortar : 0xc67b49;
                        Dot(i,j+bend,c);
                    }
                }
            }

            // A bay spans three shaded cells. Stones taper towards the opening.
            void Vault(int u,int i)
            {
                int d=Math.Min(u,47-u);
                int dx=23-d;
                int rise=(int)Math.Sqrt(Math.Max(0,20*20-dx*dx));
                int crown=(int)Math.Sqrt(24*24-dx*dx);
                if(d<5)
                {
                    for(int j=35;j<48;j++)
                        Dot(i,j,d==0 || d==4 || j%6==0 ? Mortar : d==1 ? Rim : Brick);
                    Fill(i,33,1,3,Mortar);
                    Dot(i,35,d==0 ? Mortar : Rim);
                }
                if(d<7)
                {
                    Fill(i,44,1,5,Mortar);
                    Fill(i,45,1,2,d==0 || d==6 ? Brick : Rim);
                    Dot(i,47,SandLight);
                }
                int inner=46+rise*3/4,outer=51+crown*3/4;
                for(int j=inner;j<=outer;j++)
                {
                    int cut=(int)(Math.Atan2(j-46,dx+.5)*27);
                    int c=j==outer || j==inner ? Mortar : j==inner+1 ? 0x91432b :
                        j==outer-1 ? SandLight : j>=outer-3 ? Rim :
                        cut%6==0 ? 0x974c32 : (cut/6)%2==0 ? 0xdb8550 : 0xc67146;
                    if(d>=20 && j>=60) c=d==20 ? Mortar : d==21 ? Rim : 0x9a4a32;
                    Dot(i,j,c);
                }
                if(d>=20)
                {
                    Fill(i,68,1,3,d==20 ? Mortar : Rim);
                    Dot(i,70,Mortar);
                    if(d>=22) Fill(i,63,1,3,0x85b7a2);
                }
            }

            internal void TravelRation()
            {
                // The sun-dried strips are folded together under a straw tie.
                Fill(2,4,12,3,0x412321,145);
                for(int i=0;i<3;i++)
                {
                    int y=6+i*3,x=i==1 ? 3 : 2;
                    Fill(x,y,11,4,0x49251f);
                    Fill(x+1,y+1,9,2,0xba4422);
                    Fill(x+2,y+2,7,1,0xff9255);
                    Dot(x+1,y+1,0xf7c37d);
                }
                Fill(7,6,3,10,0x763925);
                Fill(7,6,1,10,0xe5a34c);
                Fill(8,7,1,9,0xffe5a0);
                Fill(6,15,5,2,0xf5c877);
                Dot(5,17,SandLight);Dot(11,17,SandLight);
            }

            void CourtTreads(int i,int offset)
            {
                for(int j=0;j<18;j++)
                {
                    int c=(j%9) switch {0=>Mortar,1 or 2=>0x94442d,3=>Brick,4=>Rim,5=>SandLight,_=>0xd18a50};
                    if((i+j/9*6)%13==0 && j%9>=6) c=Brick;
                    Dot(i,offset+j,i==0 || i==15 ? Mortar : c);
                }
            }

            internal void PorticoSteps(bool across,bool fromWest)
            {
                if(!across)
                {
                    Fill(0,3,16,4,0x48231c,124);
                    for(int i=0;i<W;i++) CourtTreads(i,6);
                    return;
                }
                for(int i=0;i<W;i++)
                {
                    int x=fromWest ? i : 15-i,y=2+i/4*5;
                    Fill(x,0,1,4,0x48231c,140);
                    Fill(x,3,1,y+21,Mortar);
                    Fill(x,4,1,y,i%4==0 ? Mortar : Brick);
                    Fill(x,y+2,1,20,(i%4) switch {0=>Mortar,1=>Brick,2=>Rim,_=>SandLight});
                    if(i%4!=0) Dot(x,y+(i/4%2==0 ? 8 : 15),Brick);
                    Dot(x,y+22,Rim);
                }
            }
        }
    }
}
