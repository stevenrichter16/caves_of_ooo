using System;
using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // A sky seen in pieces. Register it on the *original composition*,
        // never by looking at undisclosed water or today's trees. A lost or
        // frozen tile can cut this sky in half without moving either half.
        // Only a live, visible pool texel can see the drawing (FoliageWind).
        void DrawPools(GrovelandsCompositionPlan p)
        {
            bool reach = p.Site.Layout is GroveLayout.Divide or GroveLayout.Wilderness or GroveLayout.Basin;
            bool folded = p.Site.Layout is GroveLayout.Threshold or GroveLayout.Rupture;
            Clearing = new Vector4(p.FocalX * W + W / 2, p.FocalY * H + H / 2,
                2, reach ? 1 : folded ? 2 : 3);

            // The natural three arms do not touch. Take a bearing from each
            // pool's centre of mass, not the bounding box of all three.
            Span<byte> wet = stackalloc byte[Zone.Width * Zone.Height];
            Span<int> queue = stackalloc int[Zone.Width * Zone.Height];
            var fen = p.Fen;
            for (int i = 0; i < wet.Length; ++i)
                wet[i] = (byte)(fen.Wet(i % Zone.Width, i / Zone.Width) ? 1 : 0);
            int rank = 0;
            for (int x = 0; x < Zone.Width; ++x)
            for (int y = 0; y < Zone.Height; ++y)
            {
                int start = y * Zone.Width + x;
                if (wet[start] == 0) continue;
                wet[start] = 0;
                queue[0] = start;
                int count = 1, sumX = 0, sumY = 0, east = x, north = y, south = y;
                for (int i = 0; i < count; ++i)
                {
                    int cell = queue[i], u = cell % Zone.Width, v = cell / Zone.Width;
                    sumX += u; sumY += v;
                    north = Min(north, v); south = Max(south, v); east = Max(east, u);
                    if (u > 0) Visit(cell - 1, wet, queue, ref count);
                    if (u + 1 < Zone.Width) Visit(cell + 1, wet, queue, ref count);
                    if (v > 0) Visit(cell - Zone.Width, wet, queue, ref count);
                    if (v + 1 < Zone.Height) Visit(cell + Zone.Width, wet, queue, ref count);
                }
                if (count < 16) continue;
                int cx = W * sumX / count + W / 2, cy = H * sumY / count + H / 2;
                int width = (east - x + 1) * W, depth = (south - north + 1) * H;
                bool mirror = rank == 1 || rank == 0 && !reach;
                int side = rank == 1 ? 1 : -1;
                int tip = rank == 1 ? 1 : -1;
                int scale = mirror ? 121 : 68;
                int shift = reach ? width / 6 : width / 15;
                WaterLight(cx - side * shift, cy, width * scale / 100, depth, side);
                if (rank == 1 && !folded && !reach)
                    HangingCrowns(cx,cy,width,depth,p.LongSide);
                else if (rank == 1) InvertedTree(cx, cy, width, depth, reach);
                else if (mirror || rank == 2 && !reach)
                    HangingGarden(cx, cy, width, depth, side, tip);
                rank++;
            }
        }

        static void Visit(int cell, Span<byte> wet, Span<int> queue, ref int count)
        {
            if (wet[cell] == 0) return;
            wet[cell] = 0;
            queue[count++] = cell;
        }

        // Low half of the mask: sheets of skylight, overlapped like torn
        // paper. The shiver of a bright edge lives on the surface, not here.
        void WaterLight(int cx, int cy, int width, int depth, int side)
        {
            int rx = width * 2 / 3, ry = depth * 4 / 5;
            for (int j = -ry; j <= ry; ++j)
            {
                int y = cy + j;
                if ((uint)y >= Height) continue;
                float fy = j / (float)ry;
                float slope = side * (.55f * j + 7 * Mathf.Sin(.047f * j));
                int left = Max(0, cx - rx), right = Min(Width - 1, cx + rx);
                for (int x = left; x <= right; ++x)
                {
                    float dx = (x - cx + slope) / rx;
                    float blend = 1 - dx * dx - fy * fy;
                    if (blend <= 0) continue;
                    int value = (int)(101 * blend * blend + 17 * blend);
                    int k = y * Width + x;
                    if (branches[k] < value) branches[k] = (byte)value;
                }
            }
            for (int i = 0; i < 42; ++i)
            {
                int y = cy + N(ry * 3 / 2) - ry * 3 / 4;
                int x = cx + N(rx) - N(rx) - side * (y - cy) / 2;
                if ((uint)y >= Height || (uint)x >= Width) continue;
                int k = y * Width + x;
                if (branches[k] <= 20 || branches[k] >= 128) continue;
                int delta = N(24) - 12;
                int len = Min(N(21) + 6, Width - x);
                for (int j = 0; j < len && branches[k+j] < 128; ++j)
                    branches[k+j] = (byte)Clamp(branches[k+j] + delta, 0, 126);
            }
        }

        // Across the quieter inlet only a cropped frond is close enough
        // to see. The long tooth and the two empty intervals distinguish it
        // from a second trunk and echo the split crown on the moss.
        void HangingGarden(int cx, int cy, int width, int depth, int side, int tip)
        {
            float sx = side * Min(width, 360) * .01f, sy = tip * Min(depth, 218) * .01f;
            Vector2 P(float x, float y) => new Vector2(cx+x*sx, cy+y*sy);
            var root = P(9,64);
            var bend = P(-5,12);
            var end = P(-44,-8);
            Blade(root,bend,new Vector2(-6*sx,0),11,7,4,255);
            Blade(bend,end,new Vector2(-sx,-7*sy),4,2,0,255);
            for (int j=0; j<14; ++j)
            {
                if (j is 5 or 11) continue;
                float t = j/14f;
                var pin = Vector2.Lerp(bend,end,t) + new Vector2(-sx,-7*sy)*(4*t*(1-t));
                int lean = (j&1)==0 ? -1 : 1;
                int length = j==2 ? 32 : 10 + N(10);
                var leaf = pin + new Vector2(-(5+N(6))*sx, lean*length*(1-.64f*t)*sy);
                Blade(pin,leaf,new Vector2(2*sx,0),1,4.1f-2.8f*t,0,255);
                if (j==2 || j==7)
                    Blade(Vector2.Lerp(pin,leaf,.46f),leaf+new Vector2(-4*sx,3*sy),
                        new Vector2(-sx,0),1,2,0,255);
            }
            Blade(P(-1,24),P(28,13),new Vector2(0,-7*sy),4,2,0,255);
            Blade(P(9,15),P(17,-13),new Vector2(1,1),2,3,0,255);
        }

        // In the tall inlets put the canopy to one side. A few pendent
        // fronds recall the immense hand over the spring. Only their ends
        // enter the water, leaving a broad, uninterrupted return of the sky.
        void HangingCrowns(int cx, int cy, int width, int depth, int side)
        {
            float sx=Min(340,width)*.01f*side, sy=Min(depth,215)*.01f;
            Vector2 P(float x,float y) => new Vector2(cx+x*sx,cy+y*sy);
            for (int i=0;i<3;i++)
            {
                var a=P(16+i*10,-62);
                var b=i==0 ? P(-21-N(7),3+N(8)) : i==1 ? P(3,34) : P(27,13);
                var curve=new Vector2((i==2 ? 5 : -5)*sx,7*sy);
                Vector2 At(float f)=>Vector2.LerpUnclamped(a,b,f)+curve*(4*f*(1-f));
                Blade(a,b,curve,i==0 ? 12 : 8,5,1,255);
                int n=i==1 ? 11 : 8;
                for(int j=1;j<n;j++)
                for(int sign=-1;sign<=1;sign+=2)
                {
                    if (N(8)==0) continue;
                    float t=(j+(sign>0 ? .32f : 0))/n;
                    var u=At(t);
                    var axis=(At(t+.05f)-u).normalized;
                    var across=new Vector2(-axis.y,axis.x)*sign;
                    float r=(24+N(19))*(1-.65f*t*t);
                    var v=u+across*r+axis*(r*(t+.34f));
                    Blade(u,v,axis*(-.16f*r),1.4f,2.7f+N(3),0,255);
                    if ((j+i)%3==0)
                        Blade((u+v)*.5f,v+axis*8,across*3,1,1.7f,0,255);
                }
                Blade(At(.94f),b+(b-At(.92f))*.85f,curve*.07f,2,3,0,255);
            }
        }

        // Draw the fork, then the thin branch that answers it, then the
        // hanging ends in open air. No replicated trees or implied footing.
        void InvertedTree(int cx, int cy, int width, int depth, bool reach)
        {
            int height = Min(depth, 186);
            // North is the far bank. Invert the crown into the open
            // water and let the highest leaves hang towards the traveler.
            float sx = Min(width, 384) * (reach ? .0092f : .0085f), sy = -height * .01f;
            Vector2 P(float x, float y) => new Vector2(cx + x * sx, cy + y * sy);
            float size = reach ? .65f : .78f;
            void Fork(Vector2 a, Vector2 b, float start, float end, float dx, float dy)
            {
                Blade(a, b, new Vector2(dx*sx, dy*sy), start * size, (start*.58f + end*.42f) * size,
                    end * size, 255);
            }
            var basePoint = P(reach ? 43 : -12, 66);
            var heart = P(reach ? 18 : 1, reach ? 5 : -2);
            var elbow = P(reach ? -5 : -14, reach ? -5 : -12);
            var split = P(-21, -19);
            if (reach)
                Fork(basePoint,heart,16,9,3,-5);
            else
            {
                var knee=P(-7,21);
                Fork(basePoint,knee,15,11,2,0);
                Fork(knee,heart,11,8,-1,-3);
                Fork(knee,P(-19,8),5,2,0,-2);
                Fork(P(-19,8),P(-34,14),2.5f,.2f,1,-3);
            }
            Fork(heart, elbow, 12, 6, 1, 2);
            Fork(elbow, split, 7, 3, -1, 0);
            Fork(split, P(-37, -36), 4, .3f, 1, -2);
            Fork(split, P(-21, -57), 3, .2f, -2, 1);
            Fork(elbow, P(-43, -16), 4.5f, .4f, 0, 3);
            Fork(P(-31, -10), P(-39, 0), 1.9f, .3f, 0, -1);
            var arm = P(reach ? 8 : 15, -10);
            Fork(heart, arm, 9, 5, 1, -2);
            Fork(arm, P(33, -31), 6, 1, 0, 2);
            Fork(P(28, -27), P(32, -44), 2, .4f, 1, -1);
            Fork(arm, P(reach ? -2 : 24, -60), 4, 1, -2, 0);
            Fork(P(30, -29), P(46, -24), 2.5f, .3f, 1, -1);
            if (reach)
            {
                Fork(elbow, P(-21, 9), 5, 3, 0, 1);
                Fork(P(-21, 9), P(-32, 25), 4, 0, -2, -1);
                Fork(P(-18, 6), P(-37, 6), 3, .4f, 0, 2);
            }
            else
            {
                // One low branch almost doubled back on itself. The tip
                // stops inside the swimming light, well short of the shore.
                Fork(arm,P(27,7),4,2,1,-2);
                Fork(P(27,7),P(36,-3),2.4f,0,0,-2);
                Fork(P(27,7),P(39,14),2,0,0,1);
                var crook=P(-3,-29);
                Fork(heart,crook,6,4,2,-3);
                Fork(crook,P(8,-45),4,.2f,-1,-3);
                Fork(crook,P(-13,-38),3,0,1,-2);
                Fork(P(-5,-32),P(-9,-54),2,0,1,1);
            }
            // Torn leaf clusters gather at a fork or hang in the current.
            for (int j = 0; j < (reach ? 5 : 8); ++j)
            {
                var twig = j switch
                {
                    0 => split, 1 => P(-34, -11), 2 => arm,
                    3 => P(29,-28), 4 => reach ? P(-21,9) : P(28,7),
                    5 => P(-3,-29), 6 => P(-11,-37), _ => P(16,-17)
                };
                float lean = (j % 2 == 0 ? 5 : -5) * sx;
                var end = twig + new Vector2(lean, (.7f + N(6) * .1f) * 17 * sy);
                Fork(twig, end, 2.1f, .3f, 0, -1);
                for (int n = 0; n < 6; ++n)
                {
                    var root = Vector2.Lerp(twig, end, n * .18f);
                    var leaf = root + new Vector2(lean * .25f + (n % 2 == 0 ? -7 : 7), (3 + N(9)) * sy);
                    Blade(root, leaf, new Vector2(.5f,1.2f), .8f, 1.4f + .5f * N(4), 0, 255);
                }
            }
        }
    }
}
