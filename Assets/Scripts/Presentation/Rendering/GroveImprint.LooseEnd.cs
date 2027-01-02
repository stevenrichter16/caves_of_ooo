using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        void DrawLooseEnd(GrovelandsCompositionPlan p)
        {
            GreatFan = default;
            if (shelves != null) System.Array.Clear(shelves,0,shelves.Length);
            // A long opening between the workrooms and the racks. Keep
            // directional leaves on the outside, dapple the flattened grass.
            Clearing = new Vector4(692,283,3,3);
            Canopy = new byte[Zone.Width*Zone.Height];
            RayFilter = .57f;
            for (int y=0;y<Zone.Height;y++)
            for (int x=0;x<Zone.Width;x++)
            {
                double v = 1.5*(y-12);
                double west = Clamp((24-x+.35*v)*.08,0,1);
                double edge = Clamp((Max(Abs(v)*1.83,Abs(x-41))-26)*.09,0,1);
                double cover = 12 + 46*west + (35+90*p.Canopy(x,y))*edge;
                Canopy[(Zone.Height-y-1)*Zone.Width+x] = (byte)Clamp(cover,0,210);
            }
            DrawRoof(p, fold:true);

            // A single pair of wheel marks. The cart stops at the bobbins.
            // These are traces of traffic, never the seam itself.
            int Track(int j) => 42*W+(int)(67*Sin(j*.0065+.12));
            for (int j=0;j<Height;j+=7)
                Patch(Track(j),j,15+N(6),9,0xd88e57,140+N(60));
            for (int j=0;j<Height;j++)
            {
                int centre = Track(j);
                int weight = Min(235,84+Min(j,Height-j)*3);
                for (int k=-1;k<=1;k+=2)
                {
                    int u=centre+k*11+N(3)-1;
                    if (N(15)==0) continue;
                    Dash(u-2,j,6,0x5c453c,weight);
                    Dash(u-1,j,3+N(3),N(8)==0 ? 0xb98352 : 0xf8be85,weight);
                    if (N(4)==1) Mark(u-4+N(10),j,0xf8c978,231);
                }
            }
            for (int row=5;row<=20;row+=5)
            {
                for (int j=0;j<72;j++)
                {
                    int x = j<42 ? 9*W + N(12*W) : 59*W + N(12*W);
                    int y = (row+1)*H+N(19)-5;
                    Patch(x,y,17,8,0xce924c,84+N(57));
                    if (j%4==0) Litter(x,y,4,Leaf);
                }
            }
        }
    }
}
