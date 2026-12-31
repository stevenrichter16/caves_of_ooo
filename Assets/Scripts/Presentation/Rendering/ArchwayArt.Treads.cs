using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Coordinates are native pixels, measured from the front left
            // of the upper surface. A missing diagonal continues the edge's
            // weathering around its corner without a straight tile seam.
            readonly struct TreadWear
            {
                readonly int x0,y0,seed,dx,dy;
                readonly bool dune,salt,shore;
                readonly bool west,east,front,back,nw,ne,sw,se;

                internal TreadWear(UpperLevelLayout plan,int x,int y,int oxide,bool dune,bool salt,bool shore)
                {
                    this.dune=dune;
                    this.salt=salt;
                    this.shore=shore;
                    x0=16*x+oxide;
                    y0=24*y+23;
                    seed=Fleck(x0,y0);
                    bool top=plan.TryStair(x,y,out var foot);
                    dx=top ? foot.x-x : 0;
                    dy=top ? foot.y-y : 0;
                    bool Drop(int u,int v)=>!plan.TrySupport(x+u,y+v,out _);
                    west=Drop(-1,0); east=Drop(1,0);
                    front=Drop(0,1); back=Drop(0,-1);
                    nw=Drop(-1,-1); ne=Drop(1,-1);
                    sw=Drop(-1,1); se=Drop(1,1);
                }

                // Keep the surface quiet beyond a small, fixed distance.
                // Chamfer the return at a corner rather than rounding the land.
                int Margin(int i,int j)
                {
                    int r=15-i,b=23-j;
                    int d=Math.Min(Math.Min(west?i:16,east?r:16),Math.Min(front?j:16,back?b:16));
                    if(nw)d=Math.Min(d,i+b+1);
                    if(ne)d=Math.Min(d,r+b+1);
                    if(sw)d=Math.Min(d,i+j+1);
                    if(se)d=Math.Min(d,r+j+1);
                    return d;
                }

                internal int ColorAt(int i,int j,int ground)
                {
                    int u=x0+i,v=y0-j;
                    int n=Fleck(u,v);
                    // Abrasion broadens as people step off the top tread.
                    // No tracks, paired marks or artificial drop on the path.
                    if(dx!=0 || dy!=0)
                    {
                        int along=dx!=0 ? (dx<0 ? i : 15-i)-7 : j-9;
                        int across=dx!=0 ? j-7 : i-8;
                        if(along>=0 && along<13)
                        {
                            int bias=(((seed&3)-1)*along)/7;
                            int distance=Math.Abs(across-bias);
                            int wear=20-6*distance+along-4*Math.Max(0,along-5)
                                +(Fleck(u/3,v/2)%7)-n%8;
                            // Chalk grinds into a low, broad patch just past the
                            // nose. A long taper here can resemble a standing vein.
                            if(salt && dy>0)
                                wear+=2*distance-6*Math.Max(0,along-2);
                            if(wear>0)
                            {
                                if(dune)return wear>10 ? 0xe4995e : 0xecaa68;
                                if(salt)return wear>10 ? (shore ? 0xc89687 : 0xd5a290) : 0xe3baa2;
                                return wear>10 ? 0xe8965f : 0xe08a55;
                            }
                        }
                    }

                    int d=Margin(i,j);
                    if(d>=13)return ground;
                    // A thin veil of blown ochre ends in little wind combs.
                    // No crest, cast shadow or highlight on the level sand.
                    if(dune)
                    {
                        int dust=Stain(u,v+u/8,19,5)-10*d;
                        if(dust<59)return ground;
                        if(dust>110 && Fleck((u+v/2)/3,v)%13==0)return 0xf5b971;
                        return dust>102 ? 0xe69b60 : 0xeca666;
                    }
                    // Broken rectangular flakes pick out the working margin.
                    // The waterline on the shore has a cooler, darker deposit.
                    if(salt)
                    {
                        int grain=Stain(u,v,11,8)-d*9;
                        if(grain<73)return ground;
                        int a=(u+v/3)%17,b=(v+u/5)%11;
                        if(a<4 && b<3)return shore ? 0xe8d2bd : 0xffead0;
                        if(a<5 && b==3)return shore ? 0xb68882 : 0xca9690;
                        return grain>108 ? (shore ? 0xe1c3ab : 0xf6dcc1) : ground;
                    }
                    // Wind-polished iron oxide is dark at the rim. A broken
                    // orange underlayer shows through in narrow, slanting chips.
                    int iron=Stain(u+v/2,v,12,9)-10*d+Fleck(u/3,v/2)%27;
                    if(iron<56)return ground;
                    int chip=Fleck((u+v)/5,v/2);
                    if(iron>91 && chip%9==0)return 0xf4aa65;
                    if(iron>126)return chip%5==0 ? 0xa54c40 : 0xb05a45;
                    return iron>86 ? 0xbd6247 : 0xca704d;
                }
            }
        }
    }
}
