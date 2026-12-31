using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int TendedBed = CorbelEnd, CourseCount = 16,
            TendedPocket = TendedBed + 4 * CourseCount, TendedEnd = TendedPocket + 4;
        private sealed partial class Painter
        {
            void DrawCourses()
            {
                for (int mask = 0; mask < 4; ++mask)
                {
                    for (int v = 0; v < CourseCount; ++v)
                    {
                        Start(TendedBed + CourseCount * mask + v, 119 + v);
                        Course(mask, v);
                    }
                    Start(TendedPocket + mask, 13);
                    Course(mask, 15);
                    TurnedPocket();
                }
            }

            // Keep the buckled flap of the old pocket. Its strap has torn,
            // the left edge sinks into the row. Leave soil below the clasp,
            // even when the hood stands immediately south on the upper walk.
            void TurnedPocket()
            {
                int calf=dusk ? 0x633043 : 0x984532;
                int fold=dusk ? 0x923e48 : 0xc06539;
                int lip=dusk ? 0xd77e51 : 0xf8a65c;
                int brass=dusk ? 0xebb972 : 0xffdf87;
                int welt=dusk ? 0x43263b : 0x572734;
                // The left corner of the pouch has sunk into the ground.
                // Carry its weight off the centre line. The torn loop trails
                // into the course on the other side and pins it to the bed.
                Span(3,3,5,Ink); Span(2,4,8,Ink);
                Span(3,4,4,fold); Dot(7,4,lip); Dot(2,5,Ink);
                Span(8,5,4,Ink); Dot(9,5,calf);
                // A tilted flap. The higher seam gives the hood three
                // more rows of uninterrupted soil when the player passes.
                Rect(1,7,10,6,Ink);
                Span(4,6,7,Ink);
                Span(10,6,2,Ink); Rect(11,7,2,4,Ink);
                Span(2,13,4,Ink);
                Span(8,6,3,lip); Span(4,7,4,lip); Span(2,8,2,lip);
                Span(8,7,3,fold); Span(4,8,7,fold); Dot(11,8,calf);
                Span(2,9,4,fold); Span(6,9,3,welt); Span(9,9,3,calf);
                Span(2,10,3,calf); Span(5,10,3,welt); Span(8,10,2,calf);
                Span(2,11,4,calf); Span(6,11,3,welt);
                Span(3,12,3,welt); Dot(2,12,0x767943);
                Span(6,9,2,brass); Span(6,10,2,lip);
                // One loose stitch in the same pale fiber as the sleeve.
                Dot(3,10,lip); Dot(9,8,brass);
                Span(11,11,3,Ink); Span(12,12,3,Ink);
                Span(10,10,2,0x839694); Span(12,11,2,0x5c757b);
                Dot(13,12,0x667842); Dot(14,13,0x898346);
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

                // Carve two low furrows into the strip. There are no end
                // walls inside a run. Give an exposed end a narrowing heel.
                int mud = dusk ? 0x4c3433 : 0x56392f;
                bool fallow = v is 5 or 7 or 11 or 12;
                int from = (joins&1)==0 ? 1 : 0, to = (joins&2)==0 ? 14 : 15;
                for (int x=from; x<=to; ++x)
                {
                    int heel = Max((joins&1)==0 ? 5-x : 0,(joins&2)==0 ? x-10 : 0);
                    int dy = Max(0,heel);
                    int furrow = (v+x/6)%4;
                    for (int y=11+dy; y<=22-dy; ++y)
                    {
                        int c = y==11+dy || y==22-dy ? 0x51432d
                            : y<14 || y==21-dy ? mud
                            : y==16 || y==19 && furrow!=0 ? wet
                            : y==17 && v<5 ? 0x78402e
                            : fallow ? dusk ? 0x28212b : 0x33272a : soil;
                        Dot(x,y,c,c==0x51432d ? (byte)126 : (byte)245);
                    }
                    if (dy==0 && x>0 && x<14 && (x+3*v)%11==0)
                    {
                        Dot(x,19,0x795036); Dot(x+1,19,mud);
                        if(!fallow) Dot(x,20,0x644336);
                    }
                    if (dy==0 && fallow && (x+v)%6<3) Dot(x,21,0x4e4d32);
                }

                // The straw lies across several portions. A slack course
                // dips to the continuous earthen seam instead of repeating
                // one raised bundle on every square.
                int left = (joins&1)==0 ? 4 : 0, right = (joins&2)==0 ? 11 : 15;
                for (int x=left; x<=right; ++x)
                {
                    int k=Min((joins&1)==0 ? x-left : 8,(joins&2)==0 ? right-x : 8);
                    int crest = v switch
                    {
                        0 => x/6, 13 => 1-x/7, 14 => (x+2)/8,
                        2 or 4 or 15 => x<6 ? 1 : 0, _=>2
                    };
                    // Let the tops drift back to a common contour where two
                    // cells touch. Horizontal marks can run across the cut.
                    if (x<2 || x>13) crest=1;
                    int y = 12 + crest + Max(0,2-k);
                    int s = fallow ? stem : v==15 ? soil : v is 3 or 6 ? twine : ochre;
                    Dot(x,y,s);
                    Dot(x,y+1,fallow ? soil : turned);
                    if (k>1 && (x+v)%5!=1) Dot(x,y+2,wet);
                    // Converging fibers follow the fold, never a tile center.
                    if (!fallow && k>1 && v!=15 && v!=1 && x>=1 && x<=14)
                    {
                        Dot(x,y-1,turned);
                        if (v==13 && x<11 || v==2 && x>3) Dot(x,y-2,ochre);
                        if (v==0 && x>6) Dot(x,10,straw);
                        if (v==14 && x<6) Dot(x,11,straw);
                    }
                    if (v is 0 or 2 or 13 or 14)
                    {
                        int strand = y+2+((x+v)/6)%2;
                        Dot(x,strand,turned);
                        if (k>=2 && (v==13 || v==0) && x>4) Dot(x,strand+1,ochre);
                    }
                    if (v==12 && k>0) Span(x,y-2,1,0x485638);
                }
                if (v==0)
                {
                    Stroke(2,14,10,12,turned,2);
                    Span(10,12,5,ochre); Dot(6,12,straw);
                    Stroke(8,14,13,17,soil);
                }
                if (v==2)
                {
                    Span(2,12,6,turned); Span(4,12,7,ochre);
                    Stroke(9,11,12,9,ochre); Span(12,9,2,straw);
                }
                if (v==13)
                {
                    Stroke(4,14,7,10,turned,2); Stroke(4,13,7,10,twine);
                    Stroke(7,10,12,11,ochre); Span(2,12,4,straw);
                    Span(3,16,6,wet); Span(9,15,3,soil);
                }
                if (v==14 || v==15)
                {
                    // Local collapse. Leave a broad dark patch beside it.
                    Span(5,13,7,wet); Span(4,14,9,soil); Span(7,15,5,wet);
                    Stroke(10,13,12,10,v==14 ? ochre : stem);
                    Span(8,14,3,v==14 ? turned : wet);
                    if (v==15) { Stroke(8,16,13,17,stem); Dot(4,14,twine); }
                }
                if (v==4)
                {
                    Stroke(4,12,12,11,ochre,2); Stroke(1,11,8,10,straw);
                    Stroke(6,10,8,15,soil,2); Stroke(6,11,8,14,twine);
                    Dot(8,12,flax); Span(10,16,3,soil);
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
                    if (v is 5 or 11)
                    {
                        Stroke(8,14,8,10,stem); Stroke(8,11,5,8,stem,2);
                        Stroke(8,11,11,9,tip); Dot(5,8,tip); Span(11,8,2,stem);
                        Dot(4,15,twine); Dot(6,17,ochre);
                    }
                    if (v == 11) { Span(8,16,3,twine); Dot(10,15,flax); Dot(11,14,flax); }
                }
                // Continue both depressions under every kind of remnant.
                // Keep the cuff continuous across its two real joins.
                for (int x=0; x<W; x+=W-1)
                {
                    if ((joins & (x==0 ? 1 : 2)) == 0) continue;
                    Span(x,11,1,0x51432d,126);
                    Dot(x,12,mud); Dot(x,13,dusk ? 0x78503e : 0x9e6139);
                    Dot(x,14,turned); Dot(x,15,soil); Dot(x,16,wet);
                    Dot(x,17,soil); Dot(x,18,soil); Dot(x,19,wet);
                    Dot(x,20,soil); Dot(x,21,mud); Dot(x,22,0x51432d,126);
                }
                if (v is >= 8 and <= 10)
                    Sleeves(v - 8, joins, flax, twine);
                // A pale stitch dissolves into the soil before the foot.
                if (v is 0 or 6 or 11 or 14)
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
                    int top = 9 + (u<6 ? 6-u : u>28 ? 3 : u/7%2);
                    int height = u < 27 ? 8 : u < 33 ? 5 : u < 38 ? 3 : 0;
                    if (u < 35)
                    {
                        for (int j=0;j<height;j++)
                            Dot(x,top+j,j == 0 ? hem : j==1 || j==4 ? coat : shadow);
                        if (u >= 14 && u%5 < 2) Dot(x,top+3,twine);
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
