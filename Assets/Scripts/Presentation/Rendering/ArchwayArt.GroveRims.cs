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
                // Leave air between colonies. Split each pair at a different
                // point and put its oldest curl a little off centre.
                int along=(across ? u : v)+origin%89;
                int local=along%89;
                int split=29+Fleck(along/89,line+43)%32;
                int length=local<split ? split : 89-split;
                int group=2*(along/89)+(local<split ? 0 : 1);
                if (local>=split) local-=split;
                int node=Fleck(group,line+floor.Variant);
                int x=local-length/2+node%7-3;
                if ((node&16)!=0) x=-x;
                if (form!=Bank.Loam && (node%6==1 || local<2 || local>=length-1)) return;
                int grain=Fleck(u/3,v/2);
                switch (form)
                {
                    case Bank.Spring:
                    {
                        // A dark root rising through velvet, splitting once,
                        // with a pale, short thread on the outer turn.
                        int reach=Math.Min(length/2-1,12+node%12);
                        if (x<=-reach || x>=reach-2) return;
                        int rise=3+node%3;
                        int bend=x<0 ? rise+1+(x+2)/4 : rise+1+x*x/44;
                        int r=d-bend;
                        if (r is 1 or 2 && x<9) Glaze(ref p,0x112d20,6);
                        if (r==0 || r==-1 && x<6) Glaze(ref p,0x806738,6);
                        if (r==0 && x>-12 && x<4 && grain%7!=0) Glaze(ref p,0xc9ab60,6);
                        // Split off toward the outside of the lip. Grow a
                        // tiny, lighter pair of leaves inside the crook.
                        if (x>=-4 && x<11)
                        {
                            int splitRoot=d-rise+(x+4)/3;
                            if (splitRoot==0) Glaze(ref p,0xa58742,6);
                            if (splitRoot==1 && x>0) Glaze(ref p,0x1b361f,5);
                        }
                        if (node%3!=1 && x is >=-9 and <=-3)
                        {
                            int k=Math.Abs(x+6);
                            if(d==rise+2+k/2 && k>0) Glaze(ref p,0xa3b835,6);
                            if(d==rise+3+k/2 && k<3) Glaze(ref p,0x566e21,7);
                        }
                        break;
                    }
                    case Bank.Fen:
                    {
                        // Damp slate. Small pale return at the dry end. No
                        // blue highlights that could be read as standing water.
                        int k=Math.Abs(x+3-d/2);
                        if (k>Math.Min(length/2,10+node%13) || d>8) return;
                        int facet=d+k/(5+node%6)+(node%3-1);
                        if (facet is 4 or 5 or 6)
                            Glaze(ref p,facet==6 ? 0x163c32 : 0x426854,6);
                        if (k<10 && facet==4) Glaze(ref p,0x7a9e73,5);
                        if (k<6 && facet==8) Glaze(ref p,0x607f57,4);
                        int crack=x+7-d/2;
                        if (d>2 && d<8 && crack==0) Glaze(ref p,0x112b24,6);
                        if (d>4 && d<7 && crack==1) Glaze(ref p,0x8ca98d,6);
                        if (k<6 && facet==4 && x<1) Glaze(ref p,0xa5ba8c,6);
                        break;
                    }
                    case Bank.Shelf:
                    {
                        // Blunt thumb of the same mass as the face. A dark
                        // fold, an ivory-edged top and an older ear beside it.
                        int k=x+3, r=x-9-node%4;
                        int ear=4+(node>>2)%6;
                        int cap=ear-k*k/(k<0 ? 11+node%13 : 7+node%7);
                        int bud=length<36 || node%3==0 ? 0 : 3+node%4-r*r/9;
                        int fold=Math.Max(cap,bud);
                        if (fold<2 || d>fold+1) return;
                        int depth=fold-d;
                        int ink=depth switch
                        {
                            -1 => 0x482238, 0 => cap>=bud && k>-7 && k<3 ? 0xe09c50 : 0xb96535,
                            1 or 2 => 0x9c4531, _ => 0x593449
                        };
                        Glaze(ref p,ink,depth is -1 or 0 ? 6 : 5);
                        if (depth==3 && ear>=7 && k is >-6 and <2)
                            Glaze(ref p,0xc46c39,4);
                        break;
                    }
                    case Bank.Loam:
                    {
                        // Human spacing, lost at one end. A few lines of
                        // buried straw return beside the real working row.
                        if (!across || floor.WorkRow==v/24 && d>=7 || local<node%5 || local>=length-2) return;
                        int cut=d+(grain%8==1 ? 1 : 0);
                        if (cut>5 && (node%4==1 || local<8 || x>7+node%9)) return;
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
