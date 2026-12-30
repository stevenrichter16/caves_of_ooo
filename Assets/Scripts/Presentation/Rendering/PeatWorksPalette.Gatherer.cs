namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int GathererRoll=LamplightEnd, GathererLetter=GathererRoll+2,
            StumpAnvil=GathererLetter+1, DroppedHammer=StumpAnvil+1, GathererEnd=DroppedHammer+1;

        private sealed partial class Painter
        {
            // A raised head roll, two leather straps and the dull green underside
            // of the blanket. The second version has windfall caught at the foot.
            void DrawGatherer()
            {
                int cloth=dusk?0x87514b:0xb15c37, crease=dusk?0x442933:0x5a2e25;
                int light=dusk?0xc5815b:0xeaa259, hem=dusk?0xc3af88:0xf4cf83;
                int moss=dusk?0x426053:0x737943, pale=dusk?0x789971:0xadb45e;
                for (int v=0;v<2;v++)
                {
                    Start(GathererRoll+v,v);
                    Span(1,20,14,Ink,120);
                    Span(2,21,12,Ink,73);
                    Rect(2,9,12,12,Ink);
                    Rect(1,12,14,7,Ink);
                    Rect(3,11,10,9,crease);
                    Rect(2,13,12,5,cloth);
                    Span(3,12,10,cloth);
                    Stroke(3,13,7,15,light);
                    Span(3,16,9,crease);
                    Span(2,17,11,moss);
                    Span(4,18,9,moss);
                    Span(4,17,5,pale);
                    for(int x=3;x<=11;x+=3) Dot(x,19,hem);
                    Rect(0,6,16,5,Ink);
                    Rect(2,5,12,7,Ink);
                    Rect(1,7,14,3,crease);
                    Rect(2,6,11,4,cloth);
                    Span(2,6,10,light);
                    Span(3,7,4,hem);
                    Span(12,7,2,light);
                    Dot(12,8,crease); Dot(12,9,light);
                    for(int x=3;x<=9;x+=6)
                    {
                        Rect(x,6,2,5,crease);
                        Dot(x,6,moss);
                        Dot(x,9,hem); Dot(x+1,10,cloth);
                    }
                    if(v==0) continue;
                    Stroke(10,19,14,15,Ink,2);
                    Span(12,16,3,moss); Dot(14,15,pale);
                    Span(10,18,3,moss); Dot(10,17,pale); Dot(13,19,moss);
                }

                // The missing corner is cut from the silhouette. The little
                // triangular fold, two ink strokes and wax are all inside it.
                Start(GathererLetter,0);
                int paper=dusk?0xbfae86:0xf3db99, edge=dusk?0x89755d:0xc79258;
                int white=dusk?0xe9d2a1:0xfff2c2;
                Span(2,20,12,Ink,108);
                Rect(2,10,11,10,Ink);
                Rect(3,7,7,5,Ink);
                Span(4,6,5,Ink); Span(9,8,2,Ink); Span(10,9,2,Ink);
                Rect(3,11,9,8,edge);
                Rect(4,8,5,5,paper);
                Rect(3,12,8,6,paper);
                Span(4,7,5,white); Span(4,11,5,white);
                Rect(8,8,1,4,crease); Span(8,11,4,crease);
                Dot(9,9,white); Span(9,10,2,white);
                Span(4,13,6,crease); Span(4,15,4,crease);
                Rect(9,16,3,3,crease); Span(9,16,2,0xb3382d); Dot(10,17,0xf07145);

                // A short horn over a pinched waist, on a piece of the old
                // grove. Keep the space under the horn clear of the moss.
                Field(StumpAnvil,
                    ".....#########..",
                    ".####HHHHHHHHH#.",
                    "#IIHHHIIIIIIGI#.",
                    ".#GGGIIIIIIIGG#.",
                    "..#SSSSGSSSSSG#.",
                    "...##SGGSSSS##..",
                    ".....##GSS##....",
                    ".....#GGGGG#....",
                    "....#IIIIIII#...",
                    "..##SSSSSSSSS#..",
                    ".#WWWWWWWWWfWW#.",
                    "..#bbbbbbbbdb#..",
                    ".#fdWdddddddd#..",
                    "#gggWddbddddd#..",
                    ".##Wddbdddddgg#.",
                    "...###########..");
                // A loose two-handed weapon. The square face, copper eye and
                // intact grip read separately from the stationary block.
                Field(DroppedHammer,
                    "....###..##.....",
                    "...#HHH##Yb####.",
                    "...#IGGII#HHIH#.",
                    "...#GSGGGYIIIG#.",
                    "...#GSSGGbGGGG#.",
                    "...#SSSSS#SGGS#.",
                    "....####bbSSSS#.",
                    ".......#Yd####..",
                    ".......#Wd#.....",
                    "......#cb#......",
                    "......#Wb#......",
                    "......#bb#......",
                    ".....#Yd#.......",
                    ".....#Wd#.......",
                    ".....#bd#.......",
                    "....#Ybd#.......",
                    "....#bb#........",
                    ".....##.........");
            }
        }
    }
}
