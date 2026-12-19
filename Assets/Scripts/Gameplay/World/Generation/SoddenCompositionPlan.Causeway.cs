using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public sealed partial class SoddenCompositionPlan
    {
        internal readonly struct Crossing
        {
            public readonly int Left, Right, Row;
            internal Crossing(int left, int right, int row)
            {
                Left = left;
                Right = right;
                Row = row;
            }
        }

        internal List<Crossing> Crossings { get; private set; }

        // The steam seam and the existing pump intake have their own shore geometry.
        private bool WorkingCauseway => Formation == Formation.Causeway
            && IsWildernessZone(ZoneID) && !SoddenDistrictPlan.IsSupportedZone(ZoneID)
            && ZoneID != CausewaySteamSeam.Surface && ZoneID != "Overworld.19.7.0";

        // A high change of bank takes a long flight across the broad arm.
        // On level reaches the two channels separate a dry island from both shores.
        private void ComposeCauseway()
        {
            Crossings = new List<Crossing>(2);
            int Offset(int salt) => Hash(worldX, worldY, salt) % 3 - 1;
            bool westHigh = WestY < EastY;
            bool broad = Math.Abs(WestY - EastY) >= 5;
            int west = Math.Clamp(WestY, 9, 15), east = Math.Clamp(EastY, 9, 15);
            if (!broad || westHigh)
                Crossings.Add(new Crossing((broad ? 10 : 14) + Offset(133), 32 + Offset(135), west));
            if (!broad || !westHigh)
                Crossings.Add(new Crossing(48 + Offset(137), (broad ? 69 : 65) + Offset(139),
                    broad ? east : west >= 12 ? 9 + Offset(141) : 15 + Offset(141)));

            // Keep a longer dry alternative round the heads of the channels.
            // Passing under the raised route remains possible in the water.
            for (int x = 0; x < Zone.Width; x++)
            for (int y = 0; y < Zone.Height; y++)
            {
                if (x < 2 || y < 2 || x >= Zone.Width-2 || y >= Zone.Height-2 ||
                    Math.Abs(x-40) <= 2 || (x >= 34 && x <= 46 && IsIsland(x,y)))
                {
                    approach[x,y] = true;
                    continue;
                }
                foreach (var span in Crossings)
                {
                    int dy = Math.Abs(span.Row-y);
                    if (dy <= 1 && x >= span.Left-4 && x <= span.Right+4
                        && (x <= span.Left || x >= span.Right))
                    {
                        approach[x,y] = true;
                        // Ordinary short aprons are removable. Their footing is dry.
                        if (dy == 0 && (x == span.Left-2 || x == span.Left-3
                            || x == span.Right+2 || x == span.Right+3))
                            objects[x,y] = "Duckboard";
                        continue;
                    }
                    double t = (y-12) / 10.8;
                    double bend = Math.Sin(y*.54 + phase)*2.4;
                    int inset = (int)Math.Round((span.Right-span.Left)*.48*(1-Math.Sqrt(1-t*t)));
                    int l = span.Left+1+inset+(int)Math.Round(bend);
                    int r = span.Right-1-inset+(int)Math.Round(bend+Math.Sin(y*.92));
                    if (dy <= 2) { l = span.Left+1; r = span.Right-1; }
                    if (x >= l && x <= r)
                    {
                        wet[x,y] = true;
                        objects[x,y] = "MirePool";
                    }
                }
                // Smaller backwaters break up the quiet side of the long crossing.
                if (broad && !approach[x,y] && (westHigh ? x > 47 : x < 33))
                {
                    int u = westHigh ? x : 79-x;
                    double Distance(int cx,int cy,int w,int h)
                        => Math.Pow((u-cx)/(double)w,2) + Math.Pow((y-cy)/(double)h,2);
                    if (Math.Min(Distance(57,7+Offset(143),8,4),Distance(66,17+Offset(145),9,4))
                        < 1 + (Roll(x/2,y/2,147)-50)*.004)
                    {
                        wet[x,y] = true;
                        objects[x,y] = "MirePool";
                    }
                }
            }
            // Tufts follow the irregular margins, leaving the landings legible.
            for (int y = 2; y < Zone.Height-2; y++)
            for (int x = 2; x < Zone.Width-2; x++)
            {
                if (approach[x,y] || objects[x,y]!=null) continue;
                bool edge = wet[x-1,y] || wet[x+1,y] || wet[x,y-1] || wet[x,y+1];
                bool near = wet[x-2,y] || wet[x+2,y] || wet[x,y-2] || wet[x,y+2];
                if (Roll(x,y,149) < (edge ? 65 : near ? 32 : 0)) objects[x,y] = "Reeds";
            }
        }
    }
}
