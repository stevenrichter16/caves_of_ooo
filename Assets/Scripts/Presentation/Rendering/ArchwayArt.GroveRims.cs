using System;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Read the *top* without the siding. Work inward in whole pixels
            // from an exposed edge. Along it we use the map coordinate so a
            // fold crosses the cut at x=15 without restarting in the next cell.
            static void GroveRim(ref Color32 p, Bank form, GroveSurface floor, int u, int v,
                int side, bool north, bool south)
            {
                int y=v%24, front=south ? 24 : 15-y, back=north ? 24 : y;
                int d=Math.Min(side,Math.Min(front,back));
                if (d<1 || d>10) return;
                bool across=d!=side;
                int line=across ? v/24+(d==front ? 93 : 0) : 45+u/W;
                int origin=Fleck(line,17*floor.Variant);
                int along=(across ? u : v)+origin%37;
                int node=Fleck(along/43,line+floor.Variant);
                int x=along%43-19-node%8;
                int grain=Fleck(u/3,v/2);
                switch (form)
                {
                    case Bank.Spring:
                    {
                        // A dark root rising through velvet, splitting once,
                        // with a pale, short thread on the outer turn.
                        int reach=13+node%7;
                        if (Math.Abs(x)>=reach) return;
                        int r=d-3-(reach*reach-x*x)/72;
                        if (r==1 || r==2) Glaze(ref p,0x193323,5);
                        if (r==0 || r==-1) Glaze(ref p,0x838240,5);
                        if (r==0 && x>-9 && x<4) Glaze(ref p,0xc2ba72,5);
                        if (x>=3 && x<14 && r==x/3 && node%3!=1) Glaze(ref p,0x93924d,6);
                        break;
                    }
                    case Bank.Fen:
                    {
                        // Damp slate. Small pale return at the dry end. No
                        // blue highlights that could be read as standing water.
                        int k=Math.Abs(x+3-d/2);
                        if (k>16 || d>8 || node%9==4) return;
                        int facet=(d+k/7+(node&1));
                        if (facet is 4 or 5 or 6)
                            Glaze(ref p,facet==6 ? 0x163c32 : 0x426854,6);
                        if (k<10 && facet==4) Glaze(ref p,0x7a9e73,5);
                        if (k<6 && facet==8) Glaze(ref p,0x607f57,4);
                        break;
                    }
                    case Bank.Shelf:
                    {
                        // Blunt thumb of the same mass as the face. A dark
                        // fold, an ivory-edged top and an older ear beside it.
                        int k=Math.Abs(x+6), r=Math.Abs(x-8);
                        int fold=Math.Max(8-k*k/15,5-r*r/12)+(node&1);
                        if (fold<2 || d>fold+1) return;
                        int depth=fold-d;
                        int ink=depth switch
                        {
                            -1 => 0x482238, 0 => k<6 ? 0xe09c50 : 0xb96535,
                            1 or 2 => 0x9c4531, _ => 0x593449
                        };
                        Glaze(ref p,ink,depth is -1 or 0 ? 6 : 5);
                        break;
                    }
                    case Bank.Loam:
                    {
                        // Human spacing, lost at one end. A few lines of
                        // buried straw return beside the real working row.
                        if (!across || floor.WorkRow==v/24 && d>=7 || Math.Abs(x)>19) return;
                        int cut=d+(grain%8==1 ? 1 : 0);
                        if (cut is 3 or 6) Glaze(ref p,0x392323,6);
                        if (cut is 4 or 7 && grain%5!=0) Glaze(ref p,0x965332,4);
                        if (x is > -12 and < -3 && cut==4 && grain%7!=1) Glaze(ref p,0xbe8954,6);
                        break;
                    }
                }
            }
        }
    }
}
