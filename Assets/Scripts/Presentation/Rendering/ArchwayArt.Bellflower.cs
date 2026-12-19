using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int BellFrames=6;
        readonly Tile[] meadowIcons;

        Tile MeadowItem(Entity e)
        {
            bool Full()=>e.GetPart<ContainerPart>()?.Contents.Count>0;
            switch(e.BlueprintName)
            {
                case "TokenDish": return meadowIcons[Full() ? 0 : 1];
                case "Signpost": return meadowIcons[2];
                case "BerryBush": return meadowIcons[3];
                case "Sack": return meadowIcons[Full() ? 4 : 5];
                default:return null;
            }
        }

        readonly partial struct Painter
        {
            // A dark contact line, exposed root band and lit grass crest turn
            // together at each shoulder. Never border a join inside the bank.
            internal void DrawBellflower(UpperLevelLayout plan,int x,int y,bool lilac)
            {
                bool l=!plan.TrySupport(x-1,y,out _),r=!plan.TrySupport(x+1,y,out _);
                bool back=!plan.TrySupport(x,y-1,out _),front=!plan.TrySupport(x,y+1,out _);
                bool steps=plan.TryStair(x,y,out var foot);
                bool nw=!l && !back && !plan.TrySupport(x-1,y-1,out _);
                bool ne=!r && !back && !plan.TrySupport(x+1,y-1,out _);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int d=Min(l ? i : W,r ? W-1-i : W);
                    int curve=d switch {0=>10,1=>8,2=>6,3=>5,4=>4,5 or 6=>3,7 or 8=>2,9 or 10=>1,_=>0};
                    int wave=(int)(1.9+1.8*Sin(u*.134+y));
                    int toe=front && !steps ? curve+wave : 0;
                    int lip=Lift+toe;
                    int crown=Lift+24;
                    int offset=back ? wave/2 : 0;
                    for(int j=lip;j<crown;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v),patch=Fleck(u/7,(v+u/3)/5);
                        int c=(patch%5) switch {0=>0x5b802a,1=>0x5e832d,2=>0x567d26,_=>0x597e28};
                        if(n%17==0) c=0x43681f;
                        if(n%21==0) c=0x799733;
                        if((u+v*3)%5==0 && patch%8==3 && n%5==1)
                        {
                            Dot(i-1,j,0x86a941);
                            c=0x7c9932;
                        }
                        if(n%181==3) c=lilac ? 0xd9aee3 : 0xf2b59a;
                        int north=crown-1-j;
                        int edge=d;
                        if(back)
                        {
                            int far=north-offset;
                            edge=Min(d,far);
                            if(d<11 && far<11)
                            {
                                int a=11-d,b=11-far;
                                edge=11-(int)Round(Sqrt(a*a+b*b));
                            }
                        }
                        // The inside bend wraps a missing diagonal. The short
                        // end of a hill must not leave a bright square gap.
                        if(north<8 && (nw || ne))
                        {
                            int side=Min(nw ? i : W,ne ? W-1-i : W);
                            edge=Min(edge,(int)Sqrt(side*side+north*north));
                        }
                        if(edge<0) continue;
                        bool flight=steps && foot.y==y && (foot.x<x ? i : W-1-i)<9;
                        if(flight && north>=3 && j>=lip+2)
                            edge=Min(10,Min(edge+7,north+3));
                        if(edge<=7) c=MeadowSlope(edge,n,Fleck(u/3,v/4));
                        if(front && j<lip+2 && edge>=4)c=n%3==0 ? 0x7c9824 : 0xaec343;
                        if(steps && (foot.y!=y ? j<lip+5+n%4 : flight && (foot.x<x ? i : W-1-i)<5+n%3 && j>lip+1 && north>=3))
                            c=n%4==0 ? 0xab9648 : 0x947a35;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    Fill(i,toe,1,5,0x20160c,130);
                    int fringe=3+Fleck(u/3,y)%5;
                    for(int j=4;j<Lift;j++)
                    {
                        int n=Fleck(u,j),streak=Fleck(u/5,y);
                        int c=j<7 ? 0x332017 : n%4==0 ? 0x8a5230 : 0x603823;
                        if((u+j/4+streak%5)%9==0) c=j<7 ? 0x472919 : 0xae7042;
                        if(n%8==1) c=0x50311d;
                        if(j>=Lift-fringe)c=j==Lift-fringe ? 0x263b11 : n%3==0 ? 0x4f6d17 : 0x394e13;
                        if(j>=Lift-2)c=n%4==0 ? 0x566c19 : 0x899d20;
                        Dot(i,j+toe,c);
                    }
                    if(!steps && d>1 && Fleck(u/3,y)%7==0)
                        Fill(i,lip-fringe-2,1,fringe, i%2==0 ? 0x6f8b20 : 0x405719);
                }
                if(!steps && front && !l && !r && Fleck(x,y)%3!=0)
                {
                    int a=3+Fleck(x,y)%7;
                    MeadowBell(a,Lift+3,lilac);
                    if(a<=7) MeadowBell(a+5,Lift+6,lilac);
                }
            }

            static int MeadowSlope(int edge,int fleck,int clump)
            {
                if(edge==0) return 0x243214;
                if(edge==1) return fleck%6==0 ? 0x533620 : 0x32251a;
                if(edge==2 && clump%4!=0) return fleck%4==0 ? 0x956239 : 0x674224;
                if(edge<=3) return fleck%3==0 ? 0x556918 : 0x384c12;
                if(edge==4) return clump%3==0 ? 0x849626 : 0x637b17;
                if(edge==5 || edge==6 && clump%3==0) return fleck%4==0 ? 0x9fb32c : 0xbac34d;
                return fleck%3==0 ? 0x718e1c : 0x85a12c;
            }

            void MeadowBell(int a,int b,bool lilac)
            {
                Fill(a-2,b-2,5,3,0x384616);
                Fill(a,b-4,1,4,0x95b440);
                Fill(a-2,b,5,2,lilac ? 0x62396e : 0x812e39);
                Fill(a-1,b+1,3,3,lilac ? 0xb982d2 : 0xe27285);
                Fill(a-1,b+2,2,2,lilac ? 0xf5daf4 : 0xffcec0);
                Dot(a+1,b+1,0xf6c25c);
            }

            internal void MeadowIcon(int frame)
            {
                switch(frame)
                {
                    case 0:case 1:
                        Fill(1,2,14,3,0x271713,143);
                        Fill(3,3,10,4,0x4a241b);
                        Fill(4,4,8,2,0xbf6734);
                        Fill(1,6,14,5,0x45251b);
                        Fill(3,5,10,7,0x64371e);
                        Fill(2,7,12,3,0xe39952);
                        Fill(4,6,8,5,0xf1bb72);
                        Fill(3,8,10,2,0x663319);
                        Fill(5,7,6,3,0x4c251e);
                        if(frame==0)
                        {
                            for(int k=0;k<3;k++)
                            {
                                int y=k==1 ? 10 : 8;
                                Fill(4+3*k,y,3,2,0x996521);
                                Fill(4+3*k,y+1,3,2,0xffce5d);
                                Dot(4+3*k,y+2,0xffefaf);
                            }
                        }
                        return;
                    case 2:
                        Fill(2,1,11,3,0x2d271a,127);
                        Fill(6,2,4,18,0x39241b);
                        Fill(7,3,2,16,0x93502a);
                        Fill(7,3,1,15,0xd4924d);
                        Fill(1,10,14,8,0x40271b);
                        Fill(2,11,12,6,0xaf6934);
                        Fill(2,16,12,1,0xf6c476);
                        Fill(4,13,7,1,0x543023);
                        Fill(9,12,2,3,0x543023);
                        Dot(11,13,0x543023);
                        return;
                    case 3: BerryBriar();return;
                    case 4:case 5:Hessian(frame==4);return;
                }
            }
        }
    }
}
