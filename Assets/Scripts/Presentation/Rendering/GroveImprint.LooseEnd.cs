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
            for (int j=0;j<Height;j+=3)
            {
                int centre = 42*W+(int)(67*Sin(j*.0065+.12));
                int weight = Min(153,24+Min(j,Height-j));
                Patch(centre,j,12+N(6),6,0xb5804c,weight/2);
                for (int k=-1;k<=1;k+=2)
                {
                    int u=centre+k*11+N(3)-1;
                    if (N(6)==0) continue;
                    Patch(u,j,3,5,0x684332,weight+27);
                    Dash(u+1,j,2+N(2),0xd4a36c,weight);
                    if (N(7)==1) Dash(u-2,j-2,3,0x543421,weight);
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
