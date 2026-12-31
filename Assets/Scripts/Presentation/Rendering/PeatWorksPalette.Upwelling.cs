namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int SourceBed=TendedEnd, RisingWater=SourceBed+1,
            StillWater=RisingWater+SpringFrames, SeepEnd=StillWater+1;

        private sealed partial class Painter
        {
            void DrawUpwelling()
            {
                Start(SourceBed,23);
                MossCarpet(40);
                // The open bowl is low enough to walk across. Its filament
                // roots turn twice, breaking the dark eye into the turf.
                for(int r=0;r<13;r++)
                {
                    int inset=r switch { 0 or 12=>5, 1 or 11=>3, 2 or 10=>2, 3 or 9=>1, _=>0 };
                    Span(inset,r+8,16-2*inset,dusk ? 0x1a3536 : 0x1f423b);
                    if(r>0 && r<12)
                        Span(inset+1,r+8,14-2*inset,dusk ? 0x164559 : 0x16565b);
                }
                Stroke(2,11,4,8,0x535537);
                Stroke(12,18,13,22,0x365038);
                Stroke(4,18,2,21,0x515337); Dot(2,20,0x759052);
                for (int i=0;i<=SpringFrames;i++)
                {
                    Start(RisingWater+i,23);
                    Upwelling(i);
                }
            }

            void Upwelling(int phase)
            {
                bool full=phase<SpringFrames;
                int ink=dusk ? 0x0a172a : 0x11252f, fiber=dusk ? 0x698691 : 0x859584;
                int chalk=dusk ? 0xb1c9ce : 0xdbd69c, salt=dusk ? 0xc2e7ee : 0xfff4d0;
                int bowl=dusk ? 0x0b3b5a : 0x114762;
                int blue=full ? dusk ? 0x125b84 : 0x126d87 : 0x295269;
                int sky=full ? dusk ? 0x4aadbe : 0x47bec2 : 0x486d79;
                int foam=full ? dusk ? 0x94deed : 0xa0f2dc : 0x769699;
                // Unbalanced rear thread and long, pale root in the bank.
                Stroke(1,13,4,6,ink,2); Stroke(4,6,3,4,ink,2);
                Stroke(2,11,5,7,fiber); Stroke(4,9,4,5,chalk);
                Stroke(4,7,7,4,fiber); Dot(7,4,chalk); Dot(3,4,salt);
                Stroke(3,9,1,8,chalk); Dot(1,7,fiber);
                Span(4,9,7,ink); Span(6,8,4,fiber);
                Span(3,10,10,ink);
                Span(2,11,12,ink); Rect(1,12,14,5,ink);
                Span(2,17,11,ink); Span(4,18,7,ink);
                Span(5,10,5,bowl); Span(4,11,8,bowl); Span(3,12,10,blue);
                Span(2,13,12,blue); Span(3,14,11,bowl);
                Span(2,15,11,blue); Span(4,16,8,sky); Span(5,17,5,blue);
                Span(5,12,5,ink); Span(7,13,4,bowl); Span(7,14,3,blue);
                // Forward fringe on the right sinks through the water.
                Stroke(13,16,11,19,fiber,2);
                Stroke(14,14,11,18,chalk); Stroke(11,18,11,21,fiber);
                Stroke(10,18,7,20,fiber); Span(7,19,3,chalk);
                Dot(14,11,chalk); Dot(13,12,fiber); Span(11,11,2,fiber);
                Stroke(14,11,15,8,fiber); Dot(15,9,chalk);
                Stroke(5,18,2,15,fiber); Span(2,15,2,chalk);
                Stroke(4,17,2,19,fiber); Dot(3,18,salt);
                Span(2,13,2,sky); Dot(3,12,foam); Dot(11,16,foam);
                if(!full)
                {
                    Span(4,14,3,sky); Span(8,16,3,sky);
                    return;
                }
                // Water wells up through one fork, folds outwards, then
                // settles. The ground, mouth and heel stay completely still.
                if (phase==0) { Dot(7,13,sky); Dot(8,14,foam); }
                if (phase==1)
                {
                    Span(7,12,2,foam); Span(7,13,3,sky);
                    Dot(7,11,salt); Dot(8,10,blue);
                }
                if (phase==2)
                {
                    Span(7,10,2,sky); Span(7,11,2,foam);
                    Dot(7,9,salt); Dot(8,8,sky); Span(6,14,4,sky);
                }
                if (phase==3)
                {
                    Span(6,12,3,sky); Dot(7,9,foam); Dot(8,7,sky);
                    Span(6,14,4,foam); Span(9,13,2,sky);
                }
                if (phase==4)
                {
                    Span(4,12,3,sky); Span(9,12,2,foam);
                    Dot(4,13,foam); Dot(11,13,sky);
                    Span(6,15,4,foam); Span(8,16,3,sky);
                }
                if (phase==5)
                {
                    Span(4,11,2,sky); Span(9,11,2,blue); Dot(12,13,foam);
                    Span(4,15,2,foam); Span(7,16,3,foam);
                }
            }
        }
    }
}
