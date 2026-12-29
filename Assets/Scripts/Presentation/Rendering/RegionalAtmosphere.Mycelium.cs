using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // A short, forked pulse beneath the soil. Store the route at paint
        // time, never look up a world cell on the presentation clock.
        readonly List<(int start, int end, int length, uint seed, float power)> runners = new();
        readonly List<(int x, int y, int distance, bool fork)> hyphae = new();

        void ConnectMycelium()
        {
            runners.Clear();
            hyphae.Clear();
            // Columns are in row order. Give each one at most one outward
            // thread to a neighbour whose light overlaps its own.
            for (int i = 0; i < columns.Count; ++i)
            {
                var a = columns[i];
                if (a.cell.Level != WalkLevel.Ground) continue;
                int other = -1, best = 21;
                for (int j = i+1; j < columns.Count; ++j)
                {
                    var b = columns[j];
                    int dy = b.cell.Y-a.cell.Y, dx = b.cell.X-a.cell.X;
                    if (dy > 4) break;
                    if (b.cell.Level != WalkLevel.Ground || Mathf.Abs(dx) > 4) continue;
                    int d = dx*dx+dy*dy;
                    int radius = Mathf.Min(a.lamp.Radius,3) + Mathf.Min(b.lamp.Radius,3);
                    if (d >= best || d >= radius*radius) continue;
                    best = d;
                    other = j;
                }
                if (other < 0) continue;
                var to = columns[other];
                int start = hyphae.Count;
                uint seed = Mix(a.seed ^ to.seed);
                int length = TraceRoot(a.cell,to.cell,seed);
                if (length > 0)
                    runners.Add((start,hyphae.Count,length,seed,Mathf.Clamp01(2*Mathf.Min(a.lamp.Intensity,to.lamp.Intensity))));
                else
                    hyphae.RemoveRange(start,hyphae.Count-start);
            }
        }

        bool Soil(int x, int y, Cell a, Cell b)
        {
            if ((uint)x >= Width || (uint)y >= Height) return false;
            x /= W;
            y /= H;
            int i = (Zone.Height-1-y)*Zone.Width+x;
            if (exposure[i].a == 0 || groveLast[i] is GroveSurface.Closed or GroveSurface.Water
                or GroveSurface.Tree or GroveSurface.Elder or GroveSurface.Crown) return false;
            Cell cell = current.GetCell(x,y);
            return cell == a || cell == b || (!cell.BlocksSight() && !current.TileState.ObscuresSight(x,y));
        }

        int TraceRoot(Cell a, Cell b, uint seed)
        {
            int dx = (b.X-a.X)*W, dy = (b.Y-a.Y)*H;
            int length = Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy));
            if (length == 0) return 0;
            int x0 = a.X*W+8, y0 = a.Y*H+20;
            int x = x0, y = y0, bend = 0;
            for (int k=0; k<=length; ++k)
            {
                // Small angular kinks on the short axis, returning to the foot
                // at both ends. Break a blocked thread instead of bridging it.
                if ((k&3)==0) seed = Mix(seed+1);
                int goal = Mathf.Clamp((int)(seed%9)-4, -Mathf.Min(k,length-k), Mathf.Min(k,length-k));
                bend += System.Math.Sign(goal-bend);
                int nx = x0 + dx*k/length + (dy == length ? bend : 0);
                int ny = y0 + dy*k/length + (dy == length ? 0 : bend);
                if ((nx/W != x/W || ny/H != y/H || k == 0) && !Soil(nx,ny,a,b)) return 0;
                if (Mathf.Abs(nx-x)>1 || Mathf.Abs(ny-y)>1)
                {
                    if (!Soil((nx+x)/2,(ny+y)/2,a,b)) return 0;
                    hyphae.Add(((nx+x)/2,(ny+y)/2,k,false));
                }
                x=nx; y=ny;
                hyphae.Add((x,y,k,false));
                if (k%13 != 8 || k+4 >= length) continue;
                int side = (seed&1)==0 ? 1 : -1;
                for (int t=1; t<=5; ++t)
                {
                    int u=x+(dy==length ? side*t : System.Math.Sign(dx)*(t/2));
                    int v=y+(dy==length ? t/2 : side*t);
                    if ((u/W != x/W || v/H != y/H) && !Soil(u,v,a,b)) break;
                    hyphae.Add((u,v,k+t,true));
                }
            }
            return length;
        }

        void DrawMycelium(int tick)
        {
            float night = PeatWorksRelief.LightStep(tick)/(float)PeatWorksRelief.DuskSteps;
            foreach (var link in runners)
            {
                float age = Flight(link.seed,8.8f,out _);
                float head = age*32;
                if (head > link.length+35) continue;
                float power = link.power*(.22f+.78f*night);
                float trail = Mathf.Clamp01((link.length+35-head)/35);
                for (int i=link.start; i<link.end; ++i)
                {
                    var point = hyphae[i];
                    float tail = head-point.distance;
                    if (tail < 0) continue;
                    // A faint trail stays connected to the root until the
                    // leading edge reaches the other end of the thread.
                    float a = power*Mathf.Min(1,tail*.4f)*(.25f*trail+.75f*Mathf.Clamp01(1-tail/35));
                    if (point.fork) a *= .52f;
                    Dot(point.x,point.y,tail<5 ? 0xb3ffd3 : 0x50cf99,R(a*108));
                    if (!point.fork && point.y%H != H-1) Dot(point.x,point.y+1,0x3aad86,R(a*31));
                }
            }
        }
    }
}
