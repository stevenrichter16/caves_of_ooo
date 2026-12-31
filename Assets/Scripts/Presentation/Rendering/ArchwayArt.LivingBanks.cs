using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Order in Tools/Live16x24/Grovelands/pack-banks.cjs. These are
        // materials, not new layouts. The old moss tiles still own the mask,
        // the landing joints, both stair orientations and all hidden cheeks.
        enum Bank { Spring, Fen, Shelf, Loam, None }

        static Bank FormationBank(Zone zone)
        {
            // The Cinderhold supply yard uses spring supports too.
            if (zone.HasSupplyYard) return Bank.None;
            return zone.HasSpringwell ? Bank.Spring : zone.HasMossreach ? Bank.Fen :
                zone.HasSporewalk ? Bank.Shelf : zone.HasLoamyard ? Bank.Loam : Bank.None;
        }

        // Low treads sort below someone standing on them. Only the portion
        // protruding into the row behind must sort above the base of a tree.
        internal readonly Tile WestHead, EastHead;

        readonly partial struct Painter
        {
            internal void StairHead(Color32[] atlas,bool west) =>
                BlitAtlas(atlas,west ? PlatformTile.WestStair : PlatformTile.EastStair,y0:24);

            static bool FrontRun(UpperLevelLayout layout,int x,int y) =>
                layout.TrySupport(x,y,out var kind) && kind==UpperSupport.Solid &&
                !layout.TrySupport(x,y+1,out _) &&
                (!layout.TryStair(x,y,out var foot) || foot.y==y);

            // Cut a single structure across the run, instead of restarting a
            // root or rib cage on every tile. Reflect the little return strip
            // on long faces. A flight or a hole separates two independent runs.
            static int FaceColumn(int pos,int length,int pattern, Bank bank)
            {
                if ((pattern&1)!=0) pos=length-1-pos;
                int center = bank==Bank.Fen ? 37 : bank==Bank.Spring ? 31 :
                    bank==Bank.Shelf ? 22 : 12;
                if (length<=32 && (pattern&4)!=0)
                    return 112 + (48-length)/2 + pos;
                if (length<=112)
                {
                    int offset = ((pattern&2)!=0 && length<=32) ? 112-length :
                        Math.Max(0,Math.Min(112-length,center-length/2));
                    return offset+pos;
                }
                int lead = ((pattern>>1)%3)*(length-112)/2;
                int p = pos-lead;
                if (p>=0 && p<112) return p;
                int side = (p<0 ? -1-p : p-112)%96;
                return 112 + (side<48 ? side : 95-side);
            }

            internal void DressBank(Color32[] art, Bank form, GroveSurface floor, UpperLevelLayout plan, int x, int y)
            {
                bool west=plan.TrySupport(x-1,y,out var left);
                bool east=plan.TrySupport(x+1,y,out var right);
                bool north=plan.TrySupport(x,y-1,out var up);
                bool south=plan.TrySupport(x,y+1,out var down);
                if (!north && !south && !west && !east) return;
                bool stair=plan.TryStair(x,y,out var foot);
                bool frontStair=stair && foot.y!=y;
                int a=x,b=x;
                if (!south && !frontStair)
                {
                    while (FrontRun(plan,a-1,y)) --a;
                    while (FrontRun(plan,b+1,y)) ++b;
                }
                int pattern = (a*73 ^ y*137 ^ b*11) & 255;
                // The 160x144 sheet is four 36px strips. Its first 24 rows
                // are the exposed face and the final 12 rows are turf.
                int strip=(SheetHeight-36*((int)form+1))*SheetWidth;
                int edgeTone=form switch
                {
                    Bank.Fen => 0x618154, Bank.Loam => 0xa48849,
                    Bank.Shelf => 0xac7d48, _ => 0x95a64b
                };
                int soil=form switch
                {
                    Bank.Fen => 0x204d3a, Bank.Loam => 0x73522e,
                    Bank.Shelf => 0x533d33, _ => 0x365327
                };
                bool fromLeft=(west && left==UpperSupport.Span) || (stair && foot.x<x);
                bool fromRight=(east && right==UpperSupport.Span) || (stair && foot.x>x);
                bool landing=stair || fromLeft || fromRight ||
                    (north && up==UpperSupport.Span) || (south && down==UpperSupport.Span);
                for (int i=0;i<W;i++)
                {
                    int offset=x*W+i;
                    int rim=Math.Min(west ? W : i,east ? W : W-i-1);
                    int face=FaceColumn(offset-a*W,(b+1-a)*W,pattern,form);
                    int curl=Fleck(offset/3,y)%3;
                    int lip=26+curl;
                    int grain=(int)(3*Math.Sin(offset*.072)+1.7*Math.Cos(offset*.16));
                    int sideDepth=Math.Max(fromLeft ? W-1-i : 0,fromRight ? i : 0);
                    bool join=i<7 && fromLeft || i>=W-7 && fromRight;
                    // The front stair has moss above its last tread.
                    for(int j=frontStair ? Lift+5 : 2;j<Lift+24;j++)
                    {
                        int k=start+Stride*j+i;
                        var p=pixels[k];
                        if (p.a<255 || rim==0) continue;
                        if (join && j>=Lift+2 && j<Lift+19 && p.g<=p.r) continue;
                        if (!south && !frontStair && j<26)
                        {
                            var v=art[strip+(j+10)*SheetWidth+face];
                            int t=Math.Min(8,lip-j);
                            if (rim<3) t=Math.Min(5,t);
                            pixels[k]=MixBank(p,v,t);
                            continue;
                        }
                        if(j<Lift) continue;
                        int row=y*24+Lift+23-j;
                        int n=Fleck(offset,row);
                        int patch=Fleck((offset+row/4+n%4)/11,(row+grain+n%3)/6);
                        int d=Math.Min(rim,north ? W : Lift+23-j);
                        int u=(offset+y*37)%SheetWidth;
                        p=MixBank(p,art[strip+(j%12)*SheetWidth+u],d<2 ? 1 : 4);
                        // Keep large areas quiet. Scuff the bank ends and
                        // carry irregular bands of peat under the working rows.
                        if(d>=2)
                        {
                            int wear=form==Bank.Loam ? 3+(patch%3) : patch%4;
                            if(form==Bank.Loam && row%24>=12+grain && row%24<=18+grain)
                                wear+=1;
                            if (d<=3 || !south && j<=lip+1) wear++;
                            Glaze(ref p,soil,Math.Min(6,wear));
                        }
                        int edge=south || frontStair ? d : Math.Min(d,j-21);
                        int across=frontStair ? i-8 : j-Lift-11;
                        int depth=frontStair ? 15-(j-Lift-5) : sideDepth;
                        int approach=depth-across*across/7;
                        if (d>=2 || approach>0)
                        {
                            var cover=GroundCover(p,floor,form,edge,approach,offset,row,patch);
                            p=south || frontStair || j>=30 ? cover : MixBank(p,cover,2*(j-26));
                        }
                        if (d==2+(patch%2) && n%5!=0 || d<5 && n%11==1)
                            Glaze(ref p,edgeTone,3+n%3);
                        if (d>3 && patch%9==4 && n%10<2)
                            Glaze(ref p,edgeTone,2+n%3);
                        if (floor.Regional && !landing && j>=26)
                            GroveRim(ref p,form,floor,offset,row,rim,north,south);
                        pixels[k]=p;
                    }
                }
                if (!landing)
                    BankDetail(form,floor,x,y,west,east,north,south);
            }

            // All turf mixes are eighths. Shift the signed channel difference
            // so the final rounding matches the original integer blend.
            static byte BankChannel(int start,int end,int k) => (byte)(start+(((end-start)*k)>>3));

            static void Glaze(ref Color32 p,int color,int k)
            {
                p.r=BankChannel(p.r,(byte)(color>>16),k);
                p.g=BankChannel(p.g,(byte)(color>>8),k);
                p.b=BankChannel(p.b,(byte)color,k);
            }

            static Color32 MixBank(Color32 p,Color32 q,int k)
            {
                p.r=BankChannel(p.r,q.r,k);
                p.g=BankChannel(p.g,q.g,k);
                p.b=BankChannel(p.b,q.b,k);
                return p;
            }
        }
    }
}
