using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SandstoneRelief
    {
        sealed partial class Painter
        {
            // Deep reflection, body, shallow edge, light and mineral deposit.
            readonly struct Wash
            {
                internal readonly Color32 Dark,Mid,Edge,Spark,Rim;
                internal Wash(int dark,int mid,int edge,int spark,int rim)
                {
                    Dark=C(dark); Mid=C(mid); Edge=C(edge); Spark=C(spark); Rim=C(rim);
                }
            }

            static Wash Colors(Liquid kind) => kind switch
            {
                Liquid.Brine => new Wash(0x122e42,0x185971,0x34a9ac,0xc0fff1,0xffe3b8),
                Liquid.Water => new Wash(0x162c4b,0x25587a,0x4789b8,0xa6d5ec,0xba7851),
                Liquid.Tar => new Wash(0x0b0d1b,0x21172e,0x734478,0x9be8db,0xb48bba),
                Liquid.Acid => new Wash(0x263430,0x56692e,0xa7bf39,0xedfc82,0xccc35d),
                Liquid.Mire => new Wash(0x202320,0x3d4329,0x69703c,0xbdac61,0x95663c),
                Liquid.Bath => new Wash(0x284468,0x357d9b,0x62bbc1,0xd5ffef,0xbeb5a5),
                _ => new Wash(0x292647,0x4a4785,0x8772b7,0xe0ccff,0xc88ca1)
            };

            void DrawPools()
            {
                for(slot=0;slot<Trace;slot++)
                {
                    int band=slot/(Masks*Faces);
                    BasinFace((Liquid)(band/Levels),band%Levels,(slot/Masks)%Faces,slot%Masks);
                }
                for(slot=Trace;slot<=Dry;slot++)
                    BasinFace((Liquid)(slot-Trace),Levels,0,0);
            }

            void BasinFace(Liquid kind,int depth,int v,int mask)
            {
                var wash=Colors(kind);
                bool salt=kind==Liquid.Brine, tar=kind==Liquid.Tar;
                bool top=(mask&North)==0, bottom=(mask&South)==0;
                bool left=(mask&West)==0, right=(mask&East)==0;
                bool channel=!left && !right;
                // Different silhouettes for the two ends and the long open
                // middle. Salt accumulates at the corners, away from the flow.
                int grain=v+(left?2:0)+(right?4:0);
                bool drained=depth==Levels;
                int drop=depth*2;
                // The undercut has a lit sandstone cap, dark wet strata and
                // a narrow reflected line. Open edges continue into the next cell.
                for(int x=0;x<W;x++)
                {
                    int edge=left && x<4 ? 4-x : right && x>11 ? x-11 : 0;
                    int n=Salt(x/3,grain+5)%3;
                    int cap=top ? 1+(n==0?1:0)+edge/2 : -10;
                    if(tar && top) cap+=(left?1:0)+edge/2;
                    int start=top ? cap+4+drop : -1;
                    int end=bottom ? H-3-(Salt((x+1)/4,grain)%3==1?1:0)-edge/2-depth : H+1;
                    for(int y=0;y<H;y++)
                    {
                        int step=Salt(y/4,2+v)%4==0?1:0;
                        int side=(left && x<8?x:right?15-x:20)-step;
                        int grit=Salt(x+grain*W,y);
                        Color32 col;
                        if(y<cap || y>end+1 || side<0)
                            col=tar ? (grit%6==1?C(0x464e64):C(0x303951)) : grit%6==1?Clay:C(0x663c32);
                        else if(y==cap || y==end+1 || side==0)
                            col=grit%11==0 ? wash.Rim : tar ? (grit%3==0 ? C(0xa07c81) : C(0x675171))
                                : grit%3==0 ? Sun : Rust;
                        else if(y<start)
                        {
                            int dy=y-cap;
                            col=tar ? (dy==1 ? C(0x44334a) : wash.Dark) : dy==1 ? (n==0?Clay:Rust) : dy==2 || (depth>0 && dy==4) ?
                                (grit%4==0?Clay:C(0x523038)) : dy>=5 && grit%5==0?C(0x434353):Deep;
                        }
                        else if(drained)
                            col=grit%11==0?Clay:grit%5==0?C(0x36262d):C(0x49303a);
                        else if(side==1 || y==end)
                            col=grit%4==0 ? wash.Mid : wash.Edge;
                        else if((top && y<=start+n) || side==2 || (bottom && y==end-1))
                            col=wash.Dark;
                        else
                        {
                            int streak=Salt(x/4+grain*3,y);
                            col=streak%19==1?wash.Edge:streak%8==0?wash.Dark:wash.Mid;
                        }
                        Dot(x,y,col);
                    }
                }

                if(drained)
                {
                    if(kind!=Liquid.Count)
                    {
                        Run(3,14,7,wash.Dark); Run(5,15,8,wash.Mid);
                        Run(6,15,3,wash.Edge); Run(4,17,3,wash.Mid); Dot(11,13,wash.Mid);
                    }
                    Run(8,16,2,Clay); Run(9,17,2,Deep); Dot(4,13,Rust);
                    return;
                }

                // Different reflections also distinguish the liquids in low light.
                int h=top ? 9+drop : 5;
                int a=4+v*3;
                if(tar)
                {
                    // One offset eddy at the inlet. Carry the reflection
                    // across the join instead of repeating identical rings.
                    if(left)
                    {
                        Run(4,h,5,wash.Edge); Run(5,h,3,C(0xd28c88));
                        Run(2,h+1,2,wash.Edge); Dot(3,h+1,wash.Spark);
                        Run(8,h+2,3,C(0x565181)); Dot(9,h+1,wash.Edge);
                        Run(4,h+3,5,C(0x477489)); Run(5,h+3,2,wash.Spark);
                    }
                    if(!right)
                    {
                        Run(12,h,4,C(0x4d7391));Run(14,h+1,2,wash.Edge);
                    }
                    if(!left)
                    {
                        Run(0,h,4,C(0x4d7391)); Run(0,h+1,6,wash.Edge);
                        Run(3,h,2,wash.Spark); Run(5,h-1,3,C(0xcb835e));
                        Run(9,h-2,3,wash.Edge); Dot(10,h-3,wash.Spark);
                    }
                    if(depth<2) { Run(a,h+5,4,wash.Edge); Dot(a+2,h+5,C(0xe0986b)); }
                }
                else if(kind==Liquid.Acid)
                {
                    Run(a,h,2,wash.Spark);Dot(a-1,h+1,wash.Edge);Dot(a+2,h+1,wash.Edge);
                    Run(a,h+2,2,wash.Dark); Dot(a+4,h+3,wash.Spark);Dot(a+5,h+1,wash.Edge);
                }
                else if(kind==Liquid.Bath || kind==Liquid.Memory)
                {
                    Run(a,h,5,wash.Edge);Run(a+1,h,2,wash.Spark);
                    Dot(a-1,h+1,wash.Edge);Dot(a+5,h+1,wash.Edge);Run(a,h+2,5,wash.Edge);
                    Run(a-2,h+3,4,wash.Spark);
                    if(kind==Liquid.Memory) Run(a+3,h+3,3,wash.Spark);
                }
                else if(kind==Liquid.Mire)
                {
                    Run(a,h,3,wash.Dark);Run(a+1,h,2,wash.Spark);
                    Dot(a+5,h+1,wash.Edge);Run(a+3,h+3,2,wash.Dark);
                }
                else if(channel)
                {
                    // A longer broken reflection in the middle of the water.
                    Run(3,h+2,6,wash.Dark);Run(7,h+1,6,wash.Edge);
                    Run(10,h+1,2,wash.Spark); Dot(14,h,wash.Edge);
                    Run(1,h+4,5,wash.Edge); Dot(0,h+4,wash.Spark);
                }
                else if(right && !left)
                {
                    Run(1,h+3,6,wash.Edge);Run(3,h+3,2,wash.Spark);
                    Run(8,h+2,3,wash.Edge);Dot(10,h+2,wash.Spark);
                    Run(3,h-1,3,wash.Dark);
                }
                else
                {
                    Run(a-2,h,6,wash.Edge);Run(a,h,2,wash.Spark);
                    Dot(a+4,h-1,wash.Edge);Run(9-v*5,h+3,kind==Liquid.Water?5:3,wash.Edge);
                    Dot(10-v*5,h+3,wash.Spark);
                    if(!bottom || depth==0) Run(a+2,17,3,wash.Edge);
                }
                if(!top) Run(5+v,1,3,wash.Edge);
                if(!bottom) Run(4+v*3,21,5,wash.Edge);
                if(salt && top && !channel)
                {
                    int k=right?11:4;
                    Run(k-2,2,5,C(0xc49672));Run(k,1,3,wash.Rim);
                    Dot(k+1,0,C(0xfff3ca)); Dot(k-2,1,wash.Rim);
                    if(left) { Run(k+3,2,3,wash.Rim); Dot(k+5,1,C(0xfff3ca)); }
                }
                if(salt && bottom && !left)
                {
                    int k=right?11:4;
                    Run(k-2,22-depth,6,C(0xce9360));Run(k,21-depth,3,wash.Rim);
                    Dot(k-1,20-depth,C(0xffefbc)); Dot(k-2,21-depth,wash.Rim);
                }
            }
        }
    }
}
