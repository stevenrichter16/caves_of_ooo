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
                bool north=plan.TrySupport(x,y-1,out _);
                bool south=plan.TrySupport(x,y+1,out _);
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
                int rimLight=form switch
                {
                    Bank.Fen => 0x9eb266, Bank.Loam => 0xc09a50,
                    Bank.Shelf => 0xe0a25d, _ => 0xa59446
                };
                int shade=form switch
                {
                    Bank.Fen => 0x183c35, Bank.Loam => 0x452919,
                    Bank.Shelf => 0x522331, _ => 0x2b3f1e
                };
                for (int i=0;i<W;i++)
                {
                    int offset=x*W+i;
                    int rim=Math.Min(west ? W : i,east ? W : W-i-1);
                    int face=FaceColumn(offset-a*W,(b+1-a)*W,pattern,form);
                    // Cut back to the first strand of root, reed or exposed
                    // gill. Leaving the old turf here creates a straight seam.
                    int lip=25;
                    if (floor!=null && !south && !frontStair)
                    {
                        while(lip>Lift+1)
                        {
                            var sample=art[strip+(lip+9)*SheetWidth+face];
                            if (sample.g<=sample.r+12) break;
                            --lip;
                        }
                    }
                    bool join=i<7 && (west && left==UpperSupport.Span || stair && foot.x<x)
                        || i>=W-7 && (east && right==UpperSupport.Span || stair && foot.x>x);
                    int wave=Math.Abs((offset+7*y)%25-12);
                    int nick=form==Bank.Shelf ? wave*wave/33 :
                        form==Bank.Loam ? Fleck(offset/7,y)%2 : Fleck(offset/6,y)%3;
                    int cut=north || join || floor==null ? 0 : Math.Max(nick,Math.Max(0,5-rim));
                    // Only trim the back of an exposed shoulder. Preserve
                    // the full width of every stair and bridge entrance.
                    for(int j=frontStair ? Lift+5 : 2;j<Lift+26;j++)
                    {
                        int k=start+Stride*j+i;
                        var p=pixels[k];
                        int far=Lift+23-j-cut;
                        if (cut>0 && far<0) { pixels[k]=default; continue; }
                        if (j>=Lift+24 || p.a==0) continue;
                        if (join && j>=Lift+2 && j<Lift+19 && p.g<=p.r) continue;
                        if (!south && !frontStair && j<lip)
                        {
                            if (p.a<255 || rim==0) continue;
                            var v=art[strip+(j+10)*SheetWidth+face];
                            int t=Math.Min(8,lip-j+5);
                            if (rim<3) t=Math.Min(5,t);
                            pixels[k]=MixBank(p,v,t);
                            continue;
                        }
                        if(j<Lift || floor==null) continue;
                        int row=y*24+Lift+23-j;
                        int inset=0;
                        if (!join && rim<6 && j>Lift+4)
                        {
                            int curve=Math.Abs((row+7*x)%22-11);
                            inset=form==Bank.Shelf ? curve*curve/41 : form==Bank.Loam ? 0 : curve/10;
                            if (rim<inset) { pixels[k]=default; continue; }
                        }
                        if (p.a<255) continue;
                        int d=Math.Min(rim-inset,north ? W : far);
                        if(!south && !frontStair) d=Math.Min(d,j-lip+1);
                        var material=floor.Sample(offset,row);
                        p=Glaze(material,shade,2);
                        if (floor.WorkStrip(row))
                            p=Glaze(p,0x382b20,4);
                        // A narrow bevel and occasional moss along the broken
                        // edges. Keep the actual treads and bridge contacts.
                        if(d<=0) p=Glaze(p,0x101711,7);
                        else if(d==1) p=Glaze(p,shade,5);
                        else if(d==2 || d==3 && Fleck(offset/3,row/3)%4==1) p=Glaze(p,rimLight,4);
                        // A short scuffed landing on the walked side of
                        // the tread, never a second set of painted steps.
                        if ((stair || join) && d>1)
                        {
                            int depth=frontStair ? j-Lift-5 :
                                (i<7 && join || stair && foot.x<x ? i : W-1-i);
                            int across=frontStair ? Math.Abs(i-8) : Math.Abs(j-Lift-11);
                            int wear=8-depth-across/2+Fleck(offset/3,row/2)%3;
                            if(wear>0) p=Glaze(p,0x96733f,Math.Min(5,wear));
                        }
                        pixels[k]=p;
                    }
                }
            }

            static Color32 Glaze(Color32 p,int color,int k) => MixBank(p,
                new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255),k);

            static Color32 MixBank(Color32 p,Color32 q,int k) => new(
                (byte)((p.r*(8-k)+q.r*k)/8),(byte)((p.g*(8-k)+q.g*k)/8),
                (byte)((p.b*(8-k)+q.b*k)/8),p.a);
        }
    }
}
