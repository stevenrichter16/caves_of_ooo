using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // Centre in native pixels. The ends flatten as the road clears the
        // two frontages. No owner, hazard or extra movement cost on moss.
        static int SweepCentre(int u) => 300 - (Clamp(u,120,1176)-648)*3/8;

        void DrawBroadstep(GrovelandsCompositionPlan p)
        {
            GreatFan = default;
            if (shelves != null) System.Array.Clear(shelves,0,shelves.Length);
            Clearing = new Vector4(648,300,3,3);
            Canopy = new byte[Zone.Width*Zone.Height];
            RayFilter = .44f;
            for (int x=0;x<Zone.Width;x++)
            for (int y=0;y<Zone.Height;y++)
            {
                int d = Abs(y*H+H/2-SweepCentre(x*W+W/2));
                double close = Clamp((d-42)*.006,0,1);
                Canopy[(Zone.Height-y-1)*Zone.Width+x] = (byte)(6+close*(125+52*p.Canopy(x,y)));
            }
            DrawRoof(p,fold:true);
            for (int u=0;u<Width;u++)
            {
                int v = SweepCentre(u);
                for (int j=-148;j<=148;j++)
                    Mark(u,v+j,0xc9cc68, (int)(186*Clamp((134-Abs(j))*.015,0,1)));
            }
            // Three cuts in one pull. Keep the widths blunt and the
            // spacing mechanically even at the end of the stroke.
            foreach (int u in new[]{66,288,491,743,943,1154})
            {
                int v = SweepCentre(u)+N(28)-14;
                for (int i=0;i<100;i++)
                for (int t=-1;t<=1;t++)
                {
                    int j = (int)(t*i*.28);
                    int x = u+i-50+j/3;
                    int y = v-3*(i-50)/8+j;
                    for (int k=-7;k<=7;k++)
                        Mark(x,y+k,0x2b2d1e,225);
                }
            }
        }
    }
}
