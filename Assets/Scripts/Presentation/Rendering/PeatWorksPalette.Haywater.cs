namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int HandMill=DollEnd, BreadOven=HandMill+1, HaywaterEnd=BreadOven+1;

        private sealed partial class Painter
        {
            void DrawHaywater()
            {
                Start(HandMill,4141);
                Shadow();
                // Two thick millstones with a dark grinding seam. The
                // offset turning peg sits behind the square feed hole.
                Rect(1,10,14,9,Ink); Rect(2,8,12,12,Ink); Rect(4,7,8,14,Ink);
                Span(2,17,12,stone[2]); Span(3,18,10,stone[3]); Span(5,19,6,stone[4]);
                Span(2,13,12,stone[3]); Span(3,14,10,stone[3]); Span(5,15,6,stone[4]);
                Span(4,16,8,stone[1]); Span(2,14,2,stone[2]); Span(12,14,2,stone[2]);
                Span(4,8,8,stone[4]); Rect(2,10,12,3,stone[4]);
                Span(3,9,10,stone[5]); Span(3,12,10,stone[5]); Span(5,13,6,stone[5]);
                Span(4,10,7,stone[5]); Dot(3,11,stone[3]); Dot(8,14,stone[2]); Dot(5,18,stone[4]);
                Rect(6,9,4,3,stone[1]); Span(7,10,2,Ink); Span(6,12,4,stone[4]);
                Rect(10,4,4,7,wood[0]); Rect(11,5,2,5,wood[3]); Span(11,5,2,wood[6]);
                Rect(11,6,1,3,wood[4]);

                Start(BreadOven,4142);
                Shadow();
                // Terracotta dome and flue. The dark mouth deliberately
                // makes no promise of a flame or an active cooking batch.
                int clay=dusk ? 0x8e4841 : 0xbc5f38, ochre=dusk ? 0xb86a4b : 0xe58c4c;
                int dark=dusk ? 0x542733 : 0x783a29, rim=dusk ? 0xd4906c : 0xffbc72;
                Rect(2,3,5,8,Ink); Rect(3,4,3,5,dark); Rect(3,5,1,3,ochre);
                Rect(1,2,7,3,Ink); Span(2,3,5,clay); Span(3,3,2,rim);
                Rect(1,11,14,10,Ink); Rect(2,9,12,6,Ink); Rect(4,7,8,6,Ink);
                Span(5,7,6,dark); Span(4,8,8,ochre); Span(5,8,4,rim);
                Rect(3,9,10,2,clay); Span(4,9,5,ochre); Span(3,10,3,ochre);
                Rect(2,11,12,8,dark); Rect(2,11,10,5,clay); Span(3,11,7,dark);
                Span(2,12,4,ochre); Dot(4,12,dark); Span(11,12,2,ochre);
                Rect(4,14,8,5,Ink); Rect(5,13,6,4,Ink); Span(6,12,4,rim);
                Span(4,13,2,ochre); Span(10,13,2,ochre);
                Rect(3,14,1,4,ochre); Rect(12,14,1,4,clay);
                Rect(5,15,6,3,soil[0]); Span(6,17,4,soil[2]);
                Span(2,18,12,stone[4]); Span(4,18,8,stone[5]); Span(2,19,12,stone[2]);
            }
        }
    }
}
