using System;
using static System.Math;

namespace CavesOfOoo.Core
{
    public sealed partial class GrovelandsCompositionPlan
    {
        internal const int ElderClearance = 4;
        internal readonly (int x,int y)? Elder;
        float[] groves;
        bool[] vines;

        // Put a single real, non-fruiting tree in a break on the forest side
        // of the lane. No tall foreground trunk on a road, across the choir
        // or over a stand of mushrooms. Never pick a replacement after felling.
        (int x,int y)? FindElder()
        {
            (int x,int y)? best = null;
            int score = int.MinValue;
            for (int x = 7; x < Zone.Width-7; x++)
            for (int y = 6; y <= 15; y++)
            {
                if (IsReserved(x,y) || FruitingBoughPart.FruitingSite(Seed,WorldX,WorldY,x,y)) continue;
                if (Fen != null && Fen.Distance(x,y)<3 || Wall != null && Wall.Distance(x,y)<3) continue;
                int rank = Roll(x,y,397)%11 - 2*Abs(x-FlankX) - 4*Abs(y-10);
                if (rank<=score) continue;
                bool clear = true;
                for (int j=0;j<=y && clear;j++)
                for (int i=x-1;i<=x+1;i++)
                    if (IsApproach(i,j) || Wall?.Distance(i,j)==0 ||
                        Spring?.Columns.Contains((i,j))==true || Fen?.Shelves.Contains((i,j))==true)
                    {
                        clear=false;
                        break;
                    }
                if (!clear) continue;
                score=rank;
                best=(x,y);
            }
            return best;
        }

        // Large interlocking masses first. Local noise can break a fringe
        // but cannot fill the opening between two stands. The last row and
        // column are shared corners used when the floor tiles are selected.
        void GroupCanopy(byte[] route)
        {
            const int w = Zone.Width, h = Zone.Height, stride = w+1;
            groves = new float[stride*(h+1)];
            int side = LongSide, face = Facing, far = FlankX;
            int near = FocalX-side*16;
            void Stand(int x,int offset,int rx,int ry)
            {
                int y = Clamp(route[Clamp(x,0,w-1)]+face*offset,2,h-3);
                for (int j=Max(0,y-2*ry);j<=Min(h,y+2*ry);j++)
                for (int i=Max(0,x-2*rx);i<=Min(w,x+2*rx);i++)
                {
                    float a=(i-x)/(float)rx, b=(j-y)/(float)ry;
                    int k = j*stride+i;
                    groves[k]=Max(groves[k],.99f-.34f*(a*a+b*b));
                }
            }

            switch (Site.Layout)
            {
                case GroveLayout.Cathedral:
                    // Two long, high walls framing a lit nave.
                    for (int s=-1;s<=1;s+=2)
                    {
                        Stand(FocalX-7,8*s,13,6);
                        Stand(FocalX+9,8*s,12,6);
                    }
                    Stand(far+side*7,4,9,5);
                    break;
                case GroveLayout.Corridor:
                    Stand(near,5,17,6); Stand(near,-6,14,7);
                    Stand(far,-5,18,6); Stand(far,5,14,6);
                    Stand(FocalX,-7,10,5);
                    break;
                case GroveLayout.Basin:
                    Stand(FocalX,-8,20,6); Stand(FocalX,8,12,5);
                    Stand(near,-5,10,7); Stand(far-side*5,5,9,8);
                    break;
                case GroveLayout.Archipelago:
                    for (int i=0;i<6;i++)
                        Stand(7+i*13+copseShift,i%2==0 ? -5 : 6,7,5);
                    Stand(far,4,6,4);
                    break;
                case GroveLayout.Crescent:
                    Stand(near,4,11,6); Stand(near,-4,11,7);
                    Stand(FocalX,-7,16,7); Stand(far-side*7,-6,12,5);
                    break;
                case GroveLayout.Divide:
                    Stand(FocalX+side*7,-5,8,9); Stand(FocalX-side*4,6,8,8);
                    Stand(far,6,13,5); Stand(near,-7,15,6);
                    break;
                case GroveLayout.Overgrowth:
                    for (int i=0;i<5;i++)
                    {
                        Stand(6+i*17,6,9,6);
                        Stand(12+i*16,-6,8,6);
                    }
                    break;
                case GroveLayout.Monument:
                    Stand(near,-5,13,6); Stand(near,6,11,7);
                    Stand(FocalX,7,14,6); Stand(far+side*11,-6,11,5);
                    break;
                case GroveLayout.Threshold:
                    Stand(near,-4,17,7); Stand(near,4,17,7);
                    Stand(FocalX,-6,10,6); Stand(far+side*12,7,9,4);
                    break;
                case GroveLayout.Rupture:
                    Stand(FocalX-side*8,-4,15,9); Stand(FocalX+side*9,5,14,9);
                    Stand(far+side*8,-6,11,6);
                    break;
                case GroveLayout.Procession:
                    for (int i=0;i<4;i++)
                    {
                        int x=FocalX+side*(i*14-16);
                        Stand(x,6,6+i,5); Stand(x+3,-7,6+i,5);
                    }
                    break;
                default:
                    for (int i=0;i<6;i++)
                        Stand(6+i*13+copseShift,Roll(i,1,406)%2==0 ? 6 : -6,7+Roll(i,2,407)%6,4+Roll(i,3,408)%4);
                    break;
            }

            for (int y=0;y<=h;y++)
            for (int x=0;x<=w;x++)
            {
                int index = y*stride+x;
                double field = Growth(x,y);
                double cover = Max(.23+.5*field,groves[index]+.22*(field-.5));
                // Fade to the exact same continuous field on both sides of a
                // border. Shared portals are cut afterwards, in both chunks.
                double mix = Min(1,Min(Min(x,w-x)/7.0,Min(y,h-y)/4.0));
                double edge = .16+field*.84;
                groves[index]=(float)(edge + (cover-edge)*mix);
            }
            VineBreaks();
        }

        // Opaque vine screens read best in short strokes with a visible
        // end to walk around. An independent roll on every cell can trap
        // the camera inside a little box even beside a clear main path.
        void VineBreaks()
        {
            const int w = Zone.Width, h = Zone.Height;
            vines = new bool[w*h];
            var gap = new bool[w*h];
            for (int y=2;y<h-2;y++)
            for (int x=2;x<w-2;x++)
            {
                if (gap[x+y*w] || Canopy(x,y)<.7 || Roll(x,y,31)>=22) continue;
                bool up=Roll(x,y,412)<31;
                int dx=up ? 0 : 1, dy=up ? 1 : 0;
                int length=3+Roll(x,y,413)%5, count=0;
                for (;count<length;count++)
                {
                    int i=x+dx*count, j=y+dy*count;
                    if (i>=w-2 || j>=h-2 || gap[i+j*w] || Canopy(i,j)<.6 ||
                        IsApproach(i,j) || NearTrack(i,j,1)) break;
                    // Give a traveler just over the boundary a glimpse of
                    // the turn ahead. Leave the closer cover deeper inside.
                    if (Formation==Formation.Grove && (i<14 || i>=w-14 || j<6 || j>=h-6) &&
                        NearTrack(i,j,2)) break;
                }
                if (count<2) continue;
                for (int k=0;k<count;k++)
                {
                    int i=x+dx*k, j=y+dy*k;
                    vines[i+j*w]=true;
                    for (int a=i-1;a<=i+1;a++)
                    for (int b=j-1;b<=j+1;b++) gap[a+b*w]=true;
                }
            }

            bool NearTrack(int x,int y,int d) => IsApproach(x-d,y) || IsApproach(x+d,y) ||
                IsApproach(x,y-d) || IsApproach(x,y+d);
        }
    }
}
