using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int TendedBed = CorbelEnd, TendedEnd = TendedBed + 4 * 12;
        private sealed partial class Painter
        {
            void DrawCourses()
            {
                for (int mask = 0; mask < 4; ++mask)
                for (int v = 0; v < 12; ++v)
                {
                    Start(TendedBed + 12 * mask + v, 119 + v);
                    // Keep the old ground joint and the low curve of the bed.
                    ReturnedSoil(mask, v is 7 or 11 ? 7 : v is 5 or 6 ? 5 : 2);
                    Course(mask, v);
                }
            }

            void Course(int joins, int v)
            {
                int soil = dusk ? 0x33212c : 0x442528;
                int ochre = dusk ? 0x955745 : 0xc77a40;
                int straw = dusk ? 0xc4885e : 0xefa958;
                int turned = dusk ? 0x65353e : 0x964832;
                int wet = dusk ? 0x21212d : 0x33262b;
                int stem = dusk ? 0x47553c : 0x6a7129;
                int tip = dusk ? 0x749553 : 0xb4b344;
                int flax = dusk ? 0xc8b492 : 0xf4db9b;
                int twine = dusk ? 0x908067 : 0xc19c6a;

                // A low, folded bank of straw and leaf. Let the lower edge
                // come away in little pockets. Avoid a hard retaining wall.
                bool fallow = v is 5 or 7 or 11;
                int rise = v is 0 or 1 or 4 ? 5 : v == 2 ? 4 : fallow ? 1 : 3;
                int left = (joins&1) == 0 ? 4 : 1, right = (joins&2) == 0 ? 11 : 14;
                for (int x = left; x <= right; x++)
                {
                    int k = Min(x - left,right - x);
                    int y = 12 - Min(rise, k) + (x+v*3)/5%2;
                    int s = fallow ? stem : v is 3 or 6 ? twine : ochre;
                    for (int j = y; j < 17; ++j)
                        Dot(x,j,j == y ? s : j - y <= 2 ? fallow ? 0x455131 : turned : j == 15 ? soil : wet);
                    if (x%3!=0)
                    {
                        Dot(x,y-1,fallow ? stem : s);
                        Dot(x,y,fallow ? 0x58592e : turned);
                        if (k > 0 && x%4 == 1) Dot(x+1,y-2,fallow ? tip : straw);
                    }
                    if (x%4 == 1) Dot(x,17,turned);
                }
                if (v is 0 or 2 or 4)
                {
                    for (int j = 0; j < 4; ++j)
                    {
                        int x = 2 + j * 3;
                        if (x < left || x > right-1) continue;
                        int y = 11 - N(rise);
                        Stroke(x,y+2,x+2,y,ochre,2);
                        Dot(x+2,y,v == 2 ? twine : straw);
                        Dot(x,y+3,soil);
                    }
                    if (v == 0) { Stroke(6,14,10,11,turned,2); Dot(9,11,straw); }
                    if (v == 4)
                    {
                        Stroke(3,10,8,12,twine); Stroke(7,11,11,10,flax);
                        Stroke(8,11,11,15,twine); Dot(7,13,straw);
                    }
                }
                if (v == 1)
                {
                    // Torn boot mouth. The toe, heel and sole are already
                    // partially buried. Leave the pale buckle to the purse.
                    Rect(3,4,7,3,Ink);
                    Span(4,4,5,ochre);
                    Span(5,5,4,soil);
                    Rect(4,7,6,6,Ink);
                    Rect(5,6,4,6,turned);
                    Span(5,7,3,ochre); Span(5,10,2,ochre);
                    Span(4,12,9,Ink); Span(4,13,10,Ink);
                    Span(5,12,6,turned); Span(10,12,3,ochre);
                    Span(6,14,7,turned); Span(8,15,4,soil);
                    Dot(4,10,twine); Dot(9,9,ochre);
                    Stroke(4,15,8,13,twine);
                    Dot(3,13,stem); Dot(11,15,tip);
                }
                if (v is 3 or 6)
                {
                    // Carapace, side-on. A strip of ochre soil through it
                    // avoids a floating pickup silhouette.
                    for (int j=0; j<(v==6?2:3); ++j)
                    {
                        int x = j*4+2, y = 8 + Abs(j-1) + (v==6 ? 3 : 0);
                        Span(x,y,4,wet); Span(x,y+1,4,dusk ? 0x54656c : 0x58746d);
                        Stroke(x,y+2,x+2,y+6,wet,2);
                        Stroke(x+1,y+2,x+3,y+5,stem,2);
                        Span(x,y+1,2,twine);
                        Dot(x,y+2,flax); Dot(x+1,y+3,twine);
                    }
                    Span(6,14,3,turned); Span(4,15,5,soil);
                }
                if (fallow)
                {
                    // Worn and split open. One living point above the earth.
                    Stroke(4,16,9,13,stem,2);
                    Stroke(6,16,11,16,0x434631);
                    if (v != 7)
                    {
                        Stroke(8,14,8,10,stem); Stroke(8,11,5,8,stem,2);
                        Stroke(8,11,11,9,tip); Dot(5,8,tip); Span(11,8,2,stem);
                        Dot(4,15,twine); Dot(6,17,ochre);
                    }
                    if (v == 11) { Span(8,16,3,twine); Dot(10,15,flax); Dot(11,14,flax); }
                }
                if (v is >= 8 and <= 10)
                    Sleeves(v - 8, joins, flax, twine);
                // Preserve the original seam exactly wherever two materials
                // meet. A pale stitch dissolves into the soil before the foot.
                if (v != 7 && N(3)!=0)
                {
                    Stroke(3,18,7,16,twine); Dot(7,16,flax);
                    Stroke(7,16,11,17,soil); Dot(9,18,ochre);
                }
            }

            void Sleeves(int slice, int joins, int flax, int twine)
            {
                int coat = dusk ? 0x343257 : 0x354470;
                int hem = dusk ? 0x69688a : 0x617bb0;
                int shadow = dusk ? 0x211830 : 0x282341;
                int lo = (joins&1)==0 ? 3 : 0, hi = (joins&2)==0 ? 12 : 15;
                for (int x = lo; x <= hi; ++x)
                {
                    int u = slice*W+x;
                    if (u < 3 || u > 44) continue;
                    int top = 9 + (u<6 ? 6-u : u>28 ? 2 : u/5%2);
                    int height = u < 27 ? 8 : u < 33 ? 5 : u < 38 ? 3 : 0;
                    if (u < 35)
                    {
                        for (int j=0;j<height;j++)
                            Dot(x,top+j,j == 0 ? hem : j==1 || j==4 ? coat : shadow);
                        if (u >= 14 && u%4 < 2) Dot(x,top+3,twine);
                    }
                    if (u < 25) continue;
                    int wave = (u-25)%8;
                    int drape = wave<4 ? wave/2 : (7-wave)/2;
                    Dot(x,9+drape,flax);
                    Dot(x,14-drape,twine);
                    if (u%6==1 && x>1 && x<13)
                    {
                        Stroke(x,10,x+2,13,twine);
                        Stroke(x+2,13,x,16,flax);
                    }
                    if (u is 31 or 35 or 40) Dot(x,8,twine);
                }
                if (slice == 0)
                {
                    Rect(6,7,8,5,coat); Span(7,7,6,hem);
                    Span(8,8,5,shadow); Span(9,9,3,shadow);
                    Stroke(6,8,9,11,twine); Stroke(10,11,13,8,flax);
                    Dot(9,13,twine); Dot(9,15,twine);
                    Stroke(2,14,6,13,hem);
                }
                if (slice == 2)
                {
                    Stroke(5,9,9,7,twine); Span(9,7,3,flax); Dot(12,8,twine);
                    Stroke(8,14,11,16,twine); Span(11,16,3,flax);
                }
            }
        }
    }
}
