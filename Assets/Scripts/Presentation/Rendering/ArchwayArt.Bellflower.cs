using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int BellFrames=6, RiverFrames=11;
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
                case "RiverShrine" when meadowIcons.Length==RiverFrames: return meadowIcons[6];
                case "Reeds" when meadowIcons.Length==RiverFrames: return meadowIcons[7];
                case "StrongBox" when meadowIcons.Length==RiverFrames:
                    return meadowIcons[e.GetPart<LockPart>()?.IsLocked==true ? 8 : Full() ? 9 : 10];
                default:return null;
            }
        }

        readonly partial struct Painter
        {
            // Grass, intermittent roots and a broad, softly lit crest turn
            // together at each shoulder. Never border a join inside the bank.
            internal void DrawBellflower(UpperLevelLayout plan,int x,int y,bool lilac)
                => DrawGrassBank(plan,x,y,lilac,-1);
            internal void DrawStubble(UpperLevelLayout plan,int x,int y,int soil)
                => DrawGrassBank(plan,x,y,false,soil);

            internal void DrawWillowBank(UpperLevelLayout plan,int x,int y)
                => DrawGrassBank(plan,x,y,false,-2);

            void DrawGrassBank(UpperLevelLayout plan,int x,int y,bool lilac,int soil)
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
                    int offset=back ? (int)(1.4+1.35*Sin(u*.105+y)) : 0;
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
                        if(soil==-3)
                        {
                            // Thin moss and light flecks of the scraped soil
                            // remain in the last rooted turf before the Blank.
                            int grain=Fleck(u/10,(v+u/7)/6);
                            c=grain%5==0 ? 0x72813b : patch%5==0 ? 0x647b34 : 0x637633;
                            if(n%17==1)c=0x52612e;
                            if(n%37==0)c=0x91a348;
                            if(grain%9==1 && (u/2+v)%6==0)c=n%3==1 ? 0xb0a588 : 0x8b8c53;
                        }
                        else if(soil==-2)
                        {
                            // Water-worn gravel and low sedge on the broad
                            // patches. Leave tread entries and edge lights free.
                            if(patch%4==0) c=n%8==0 ? 0x638735 : 0x507c2c;
                            if(n%47==0) c=0x75953c;
                            if(patch%9==1 && (u/2+v*3)%13==0) c=n%4==0 ? 0xb0ad78 : 0x878e52;
                        }
                        else if(soil>=0)
                        {
                            // Keep cut rows parallel to the field below. The
                            // trampled apron has only a few loose wisps.
                            int lane=(u+patch%3)%8;
                            bool straw=soil==1 ? lane<3 : soil==2 ? lane<2 && patch%3!=0 : false;
                            if(patch%5<3) c=n%8==0 ? 0x698530 : 0x697e29;
                            if(straw && n%3!=0) c=n%5==0 ? 0xd9aa4c : 0xa98b35;
                            if(n%67==0) c=0xc6a344;
                        }
                        else if(n%181==3) c=lilac ? 0xd9aee3 : 0xf2b59a;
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
                        if(north<10 && (nw || ne))
                        {
                            int side=Min(nw ? i : W,ne ? W-1-i : W);
                            edge=Min(edge,(int)Sqrt(side*side+north*north));
                        }
                        if(edge<0) continue;
                        bool flight=steps && foot.y==y && (foot.x<x ? i : W-1-i)<9;
                        if(flight && north>=3 && j>=lip+2)
                            edge=Min(10,Min(edge+7,north+3));
                        if(edge<=9) c=MeadowSlope(edge,n,Fleck(u/3,v/4),c);
                        if(front && j<lip+2 && edge>=4)c=n%3==0 ? 0x779332 : 0x95ae41;
                        if(steps && (foot.y!=y ? j<lip+5+n%4 : flight && (foot.x<x ? i : W-1-i)<5+n%3 && j>lip+1 && north>=3))
                            c=n%4==0 ? 0xab9648 : 0x947a35;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    Fill(i,toe,1,2,0x352a15,52);
                    Fill(i,toe+2,1,3,0x352a15,105);
                    int fringe=5+Fleck(u/3,y)%5;
                    for(int j=4;j<Lift;j++)
                    {
                        int n=Fleck(u,j),streak=Fleck(u/5,y);
                        int c=j<7 ? 0x493c1f : n%4==0 ? 0x936136 : 0x744d2b;
                        if((u+j/4+streak%5)%9==0) c=j<7 ? 0x614925 : 0xaf7a44;
                        if(n%8==1) c=0x614324;
                        if(j>=Lift-fringe)c=j==Lift-fringe ? 0x435220 : n%3==0 ? 0x587220 : 0x475d1a;
                        if(j>=Lift-2)c=n%4==0 ? 0x667e22 : 0x839b2d;
                        if(soil==-3 && j<Lift-fringe)
                        {
                            // Fine chalk courses broken by curving roots.
                            int seam=(j+streak%2)%4;
                            int root=(u+(j/3)+Fleck(u/18,y)%5)%16;
                            c=j<7 ? 0x48392b : seam==0 ? 0x715339 : n%4==0 ? 0xb0976e : 0x967351;
                            if(root==1 || (root==4 && j>8))c=0x59412c;
                            if(root==2)c=j<7 ? 0x6e5335:0xc9945d;
                        }
                        Dot(i,j+toe,c);
                    }
                    if(!steps && d>1 && Fleck(u/3,y)%7==0)
                        Fill(i,lip-fringe-2,1,fringe, i%2==0 ? 0x6f8b20 : 0x405719);
                }
                if(soil==-2 && !steps && front && !l && !r && Fleck(x,y)%3!=0)
                {
                    int a=3+Fleck(x,y)%7;
                    for(int k=0;k<3;k++)
                    {
                        int stem=a+k*2,h=3+Fleck(x*3+k,y)%4;
                        Fill(stem,Lift+1,1,h,0x516728);
                        Fill(stem-1,Lift+3,1,h-2,0x92ae47);
                        Fill(stem,Lift+h,1,2,0xd7c47b);
                    }
                }
                if(soil==-1 && !steps && front && !l && !r && Fleck(x,y)%3!=0)
                {
                    int a=3+Fleck(x,y)%7;
                    MeadowBell(a,Lift+3,lilac);
                    if(a<=7) MeadowBell(a+5,Lift+6,lilac);
                }
            }

            // Grade from the lower grass into the toe and back over the
            // shoulder. Vary where the crest breaks so it never traces a rim.
            static int MeadowSlope(int edge,int fleck,int clump,int turf)
            {
                if(edge==0) return fleck%4==0 ? 0x486625 : 0x425d21;
                if(edge<=2 && clump%7==0) return fleck%3==0 ? 0x866331 : 0x685326;
                int rise=edge+(clump%4==0 ? 1 : clump%4==1 ? -1 : 0);
                if(rise<=2) return fleck%4==0 ? 0x4d6721 : 0x394e1a;
                if(rise<=3) return fleck%3==0 ? 0x637c27 : 0x516a20;
                if(rise==4) return fleck%3==0 ? 0x859e3a : 0x70882d;
                if(rise<=6) return fleck%4==0 ? 0x9fb44a : 0x819d38;
                if(rise==7 || rise==8 && fleck%2==0) return fleck%3==0 ? turf : 0x6b8d2d;
                return turf;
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
                    case 6: OfferingStone();return;
                    case 7: RiverRushes();return;
                    case 8:case 9:case 10: RiverChest(frame);return;
                }
            }
        }
    }
}
