using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Each step east advances one pattern, each step south advances a
        // longer stride. Adjacent patches share their edge samples even at wrap.
        private const int South = 17;
        internal static int GrassFrame(int x, int y) => Meadow + (x + y * South) % MeadowCount;

        private sealed partial class Painter
        {
            private readonly int[] turfDay = { 0x375e43,0x486c42,0x59783f,0x66813f,0x748b42,0x829344,0x97a44d };
            private readonly int[] turfNight = { 0x0e3438,0x123e41,0x184745,0x1d524a,0x205e50,0x2b6954,0x387c60 };

            private static int Sample(int index)
            {
                uint n = (uint)(index % MeadowCount);
                n = unchecked((n ^ 0x6193a89du) * 0x7feb352du);
                n = unchecked((n ^ (n >> 16)) * 0x846ca68bu);
                return (int)((n ^ (n >> 13)) & 255) - 128;
            }

            private static int TuftSample(int index, int frequency)
            {
                if (frequency > 1) return Sample(index);
                // Let swathes run several cells across the bank. Only the
                // underlying colour varies this slowly, never the silhouettes.
                return (Sample(index)*2 + Sample(index+1) + Sample(index+MeadowCount-1)
                    + Sample(index+South) + Sample(index+MeadowCount-South))/4;
            }

            private static int Patch(int key, int x, int y, int frequency)
            {
                int ix = x * frequency, iy = y * frequency;
                int a = key * frequency + ix/W + South * (iy/H);
                int u = ix%W, v = iy%H;
                int upper = TuftSample(a,frequency)*(W-u) + TuftSample(a+1,frequency)*u;
                int lower = TuftSample(a+South,frequency)*(W-u) + TuftSample(a+South+1,frequency)*u;
                return (upper*(H-v) + lower*v) / (W*H);
            }

            private void Grass(int key, bool bare=false)
            {
                var turf = dusk ? turfNight : turfDay;
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    // Broad boggy hollows, broken by short wind-swept steps.
                    int tone = 2*Patch(key,x,y,1) + Patch(key,x,y,3)*2/3 + Patch(key,x,y,6)/2;
                    int rough = N(35)-17;
                    Dot(x,y,turf[Math.Clamp((385+tone+rough)/110,0,6)]);
                }
                for (int i=0;i<8;i++)
                {
                    int x=N(W), y=N(H);
                    bool light = N(3)!=0;
                    Span(x,y,1+N(3),turf[light?4:1]);
                    if (i%2==0) Dot(x+1,y-1,turf[light?5:3]);
                }
                if (bare) return;
                int damp = Patch(key,8,12,1);
                int tufts = damp < -22 ? 1+N(3) : N(10)<3 ? 1 : 0;
                for (int i=0;i<tufts;i++)
                {
                    int x=3+N(10), y=6+N(17), leaves=3+N(4);
                    bool bloom = damp > 0 && N(3)==0;
                    Span(x-3,y,6,turf[1]); Span(x-1,y+1,4,turf[2]);
                    bladeRoot=y;
                    for (int k=0;k<leaves;k++)
                    {
                        int dx=N(6)-3, sx=x+dx/2, tx=x+dx+N(3)-1;
                        int height=1+N(damp<0?5:3);
                        Stroke(sx,y,tx,y-height,g[1],2);
                        Stroke(sx,y-1,tx,y-height,turf[4+N(3)]);
                        if (bloom && (k&1)==0)
                        {
                            Span(tx-1,y-height-1,2,dusk?0xb29273:0xe5aa60);
                            Dot(tx,y-height-2,dusk?0xd1c189:0xffefb7);
                        }
                        else if (N(3)==0) Dot(tx,y-height,g[6]);
                    }
                    bladeRoot=-1;
                }
            }

            // A bent blade has a broad, dark root, a narrow ridge and a turned tip.
            private void Blade(int x,int y,int tip,int height,int ridge,int underside)
            {
                // Ink the whole underside first. Repeated strokes over the
                // upper edge would erase the ridge on near-vertical leaves.
                for (int pass=0;pass<2;pass++)
                {
                    int last=x;
                    for (int h=1;h<=height;h++)
                    {
                        int u=x+(tip-x)*h*h/(height*height);
                        if (pass==0) Stroke(last,y-h+1,u,y-h,underside,h*2<height?3:2);
                        else Stroke(last,y-h,u,y-h-1,h*3<height?g[2]:ridge);
                        last=u;
                    }
                }
                Dot(tip,y-height-1,ridge);
            }

            // Uneven fans of short blades beside the taller, interactable rushes.
            private void Sedges(int variant)
            {
                int lean=(variant&1)==0?1:-1;
                int fans=4+N(3);
                for (int i=0;i<fans;i++)
                {
                    int x=i==0?8+N(7):i==1?33+N(7):7+N(35);
                    int y=i<2?34+N(14):27+N(31);
                    int size=2+N(5);
                    Span(x-size,y,2*size,0x0a2326,71);
                    Span(x-size+2,y+1,size,0x0c2724,49);
                    int leaves=2+N(4);
                    for (int j=0;j<leaves;j++)
                    {
                        int baseX=x+N(6)-3, tip=baseX+lean+N(5)-2;
                        int height=2+N(size), bladeY=y+N(3)-1;
                        Stroke(baseX,bladeY,tip,bladeY-height,g[1],2);
                        Stroke(baseX,bladeY-1,tip,bladeY-height,g[3+N(3)]);
                        if (N(5)==0) Dot(tip,bladeY-height-1,g[6]);
                    }
                }
            }

            private void Reeds(int variant)
            {
                int baseX=4+N(8), foot=16+variant*5%6, lean=(variant&1)==0 ? 1 : -1;
                Span(1,foot,14,0x092327,91);
                Span(0,foot+1,16,0x092327,126);
                Span(3,foot+2,12,0x102831,73);
                int spread=variant%4, tips=5+N(4);
                for (int k=0;k<tips;k++)
                {
                    int tip = Math.Clamp(N(16)+lean*spread,0,15);
                    Blade(baseX+N(6)-3,foot-1,tip,4+N(12),g[2+N(4)],g[0]);
                }
                int ears=variant%5==0?1:variant%5==1?3:2;
                for (int k=0;k<ears;k++)
                {
                    int x = ears==1 ? baseX : 3+k*(9/(ears-1));
                    int tip = Math.Clamp(x+N(4)-2+lean*2,1,13);
                    int y = 1+N(4)+(k==variant%ears?0:3+N(4));
                    int root = (baseX+x)/2, length=Math.Min(foot-y-1,3+N(3));
                    Stroke(root,foot,x,y+length,g[0],2);
                    Stroke(root,foot-2,x,y+length-1,g[6]);
                    bool lit=dusk && k==variant%ears;
                    Stroke(x-1,y+length,tip-1,y,soil[1],3);
                    Stroke(x-1,y+length-1,tip-1,y,lit?0x49bc9c:soil[5],2);
                    Stroke(x-1,y+length-2,tip-1,y,lit?0x94ffcb:wood[5]);
                    Dot(tip,y-1,lit?0xe4ffdb:wood[6]);
                    Dot(tip,y,lit?0xe4ffdb:wood[6]);
                }
                for (int k=0;k<4;k++)
                {
                    int side = (k&1)==0 ? 1 : -1;
                    int height=3+N(5+spread);
                    Blade(baseX+side*N(4),foot,Math.Clamp(baseX+side*(2+N(6)),0,15),height,
                        g[4+N(3)],g[1]);
                }
                for (int i=0;i<6;i++)
                {
                    int x=baseX+N(7)-3;
                    Stroke(x,foot+1,x+lean,foot-1-N(3),g[3+N(4)]);
                }
            }
        }
    }
}
