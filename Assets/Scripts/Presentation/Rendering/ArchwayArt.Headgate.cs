using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly Tile loadedSack,emptySack,briar;

        readonly partial struct Painter
        {
            // Hazel hurdles hold back the turf on the exposed face only.
            // Scuffed earth and straw are level with the grass on the top.
            internal void DrawHeadgate(UpperLevelLayout layout,int x,int y,bool packing,bool clover=false)
            {
                bool west=!layout.TrySupport(x-1,y,out _), east=!layout.TrySupport(x+1,y,out _);
                bool back=!layout.TrySupport(x,y-1,out _), front=!layout.TrySupport(x,y+1,out _);
                bool stair=layout.TryStair(x,y,out var foot);
                bool flank=stair && foot.y==y;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i, side=Min(west ? i : W,east ? W-1-i : W);
                    int round=side switch {0=>10,1=>7,2=>5,3 or 4=>3,5 or 6=>2,7 or 8=>1,_=>0};
                    int toe=front && !stair ? round+Fleck(u/4,y)%2 : 0;
                    int end=Lift+24-(back ? round : 0);
                    for(int j=Lift+toe;j<end;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int margin=Min(side,Min(front ? j-Lift-toe : 24,back ? end-j-1 : 24));
                        bool worn=packing && (margin>4+Fleck(u/4,v/3)%6 || flank && j>Lift+6 && j<Lift+17);
                        int c=worn ? (n%7==0 ? 0xba924e : n%5==1 ? 0x966330 : 0xab7b40)
                            : n%7==0 ? 0x79912c : n%11==0 ? 0x536621 : 0x658327;
                        if(worn && n%19==0) c=0x775127;
                        if(margin<2 && !flank) c=n%4==1 ? 0xa1ac3d : margin==0 ? 0x384e16 : 0x819b30;
                        Dot(i,j,c);
                        if(margin>3 && n%163==0)
                        {
                            Fill(i-1,j,3,1,worn ? 0xd6aa50 : 0x415c17);
                            Dot(i-1,j+1,worn ? 0xf0c86b : 0x8caf3b);
                        }
                    }
                    // Small clusters just inside the verge. Leave the stair
                    // landings and the worn centre of the bank unmarked.
                    if(clover && !stair && i>=3 && i<=W-4 && (back || front) && Fleck(u/2,y)%5==0 && i%2==0)
                    {
                        int stem=back ? end-9 : Lift+toe+3;
                        int petal=Fleck(u,y)%3==0 ? 0xf0e1ad : 0xd89899;
                        Fill(i,stem,1,4,0x37511d);
                        Fill(i-2,stem+1,2,1,0xaaba49);
                        Dot(i+1,stem+2,0x435c1e);
                        Fill(i-1,stem+3,3,2,petal);
                        Dot(i,stem+5,0xfbf0d4);
                        Dot(i,stem+3,0xad5e44);
                    }
                    if(!front) continue;
                    int peg=(u+2)%13;
                    Fill(i,toe,1,4,0x1b170c,149);
                    int grass=Fleck(u/2,y)%4;
                    for(int j=3;j<Lift;j++)
                    {
                        int w=Fleck(u,j);
                        int c=j<6 ? 0x382519 : w%4==0 ? 0x634324 : 0x51361d;
                        if(j>=6 && j<=14)
                        {
                            int weave=(j+(peg<4 ? 1 : 0))%4;
                            c=weave==0 ? 0x392414 : weave==1 ? 0x6d3e1e : weave==2 ? 0x9b642b : 0xbf8a45;
                        }
                        if(peg<=2) c=peg==0 ? 0x402417 : peg==1 ? 0xc28b42 : 0x7f4b28;
                        if(j>=Lift-2-grass) c=w%3==0 ? 0x728322 : 0x405417;
                        Dot(i,j+toe,c);
                    }
                }
            }

            // A low, spreading bush. The harvest consumes this plant, so
            // nothing remains on the bank once the berries are gathered.
            internal void BerryBriar()
            {
                Fill(1,1,14,3,0x1e2813,132);
                Fill(5,3,6,5,0x4b2c17);
                Fill(6,3,2,6,0x946031);
                for(int j=5;j<=19;j++)
                for(int i=0;i<W;i++)
                {
                    int d=Min((i-5)*(i-5)+(j-10)*(j-10),
                        Min((i-10)*(i-10)+(j-10)*(j-10),(i-8)*(i-8)+(j-14)*(j-14)));
                    int n=Fleck(i,j);
                    if(d>29+n%6) continue;
                    int c=d>21 || j<=6 ? 0x1e3419 : n%4==1 ? 0x4c771d : n%3==0 ? 0x627f18 : 0x2a5415;
                    if(j>=12 && d<=23 && n%4==0)c=0x95ac30;
                    Dot(i,j,c);
                }
                Berry(3,11); Berry(8,15); Berry(11,9); Berry(6,8);
            }

            void Berry(int x,int y)
            {
                Fill(x-1,y-1,4,3,0x192439);
                Fill(x,y,2,2,0x5898c0);
                Dot(x,y+1,0xbce7e7);
            }

            internal void Hessian(bool full)
            {
                Fill(2,0,13,3,0x281708,115);
                int top=full ? 13 : 7;
                for(int j=1;j<=top;j++)
                {
                    int inset=j==1 ? 4 : j<3 ? 2 : j==top ? 5 : j>top-3 ? 3 : 1;
                    for(int i=inset;i<16-inset;i++)
                    {
                        int c=i==inset || i==15-inset || j==1 ? 0x382219 :
                            i>=11 || j<4 ? 0x85522b : i==4 || (i+j*3)%9==0 ? 0xf3d296 : 0xd2a263;
                        if(j==5 && i>inset && i<15-inset)c=i%3==0 ? 0x704728 : 0x9d6233;
                        Dot(i,j,c);
                    }
                }
                if(full)
                {
                    Fill(5,12,6,5,0x4b2714);
                    Fill(6,14,4,3,0xe7bf74);
                    Fill(4,16,3,2,0xa36a35);
                    Fill(10,16,2,2,0xae733b);
                    Fill(5,12,6,1,0x815228);
                }
                else
                {
                    Fill(3,6,10,3,0x613617);
                    Fill(4,7,8,1,0x321e16);
                    Fill(5,6,7,1,0xe0b97b);
                }
            }
        }
    }
}
