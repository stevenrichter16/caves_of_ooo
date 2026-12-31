namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // A pale rolled bolster at the left, a frayed indigo hem and a
        // little turned-back corner. Keep the curl and hem beyond the boots.
        internal void SpreadBedding()
        {
            Clear();
            const int hide=0x713942,russet=0xb35b42,ochre=0xd58951,wool=0xffe3ac;
            Row(3,13,10,Hair);
            Rect(2,14,12,7,Hair);
            Rect(3,15,11,5,hide);
            Row(3,21,11,Hair);
            Row(5,22,7,Hair);
            Row(5,21,7,hide);
            Row(13,14,2,Hair);
            Rect(14,15,1,6,Hair);
            Rect(5,14,8,6,russet);
            Row(6,14,6,ochre);
            Row(5,15,4,ochre);
            Row(6,16,4,hide);
            Row(9,17,4,ochre);
            P(12,15,Knot);Row(13,15,1,ochre);P(13,16,hide);
            // A double selvedge sags by one pixel in the middle.
            Rect(4,18,10,2,Fold);
            Row(6,19,5,Selvedge);Row(11,18,3,Slate);
            P(12,18,wool); P(9,19,Hemp);P(5,18,Knot);
            Row(5,20,6,Fold);Row(11,20,3,hide);
            P(13,21,Hemp); P(14,21,hide);
            // The cylindrical head sits across the short axis. The open
            // spiral at the near end distinguishes it from a stack of bricks.
            Rect(1,12,4,9,Hair);Rect(0,13,6,7,Hair);
            Row(2,12,2,Knot);Rect(1,13,4,5,Hemp);
            Rect(1,13,2,5,wool);Rect(4,14,1,4,Rebound);
            Row(1,15,4,russet);P(1,15,ochre);P(2,15,Hemp);
            Row(1,17,4,hide);
            Row(1,18,4,Knot);Row(1,19,4,Knot);
            P(2,19,hide);P(3,19,Rebound);P(4,19,hide);P(1,18,wool);
            Row(2,20,2,Hemp);
        }

        // Sun on the roof slab, two stone brackets beneath it. On the
        // next row the same two brackets terminate in the shade.
        internal void WaysideCap(int joins)
        {
            Ashlar(joins,1,false);
            Rect(1,12,14,11,0x4b3449);
            Rect(2,13,12,5,0x75505a);Row(5,13,8,0x92555a);
            Row(1,11,14,Joint);Row(1,12,13,0xd48157);
            Row(2,17,12,0x593a4c);Row(3,18,10,0x392a43);
            Rect(4,19,8,4,0x554564);Row(5,19,5,0x6a5169);
            for(int x=0;x<=12;x+=12)
            {
                Rect(x,13,4,10,Joint); Rect(x+1,14,2,8,Pressed);
                Rect(x,13,4,3,0xa15347); Row(x,13,4,JointLight);
                Rect(x+1,16,2,3,CutFace);P(x+1,16,Adobe);
                Row(x,20,4,0x664455);Row(x+1,21,2,0x88606a);
            }
            // Rough lintel, pegged at both ends. Carry the warm edge
            // across the dark stone so it reads as an overhead return.
            Row(0,14,16,Joint);Row(0,15,16,JointLight);Row(0,16,16,CutFace);
            Row(1,17,14,Pressed);Row(3,16,6,Adobe);
            for(int x=1;x<=12;x+=11)
            {
                Rect(x,13,3,6,Pressed);Rect(x+1,13,1,5,Hemp);
                Row(x,17,3,Knot);Row(x,16,2,Bleach);
            }
        }

        // This entire tile grants relief. Leave the edge cool right to
        // ground level, even with a traveler obscuring the middle. The
        // warm grit at the opening catches a few last flecks of sunlight.
        internal void WaysideLee(int surface)
        {
            Clear();
            int rim=surface==4 ? 0xc6a890 : 0xba8062;
            int turn=surface==4 ? 0xa38b8a : 0x936d6a;
            int shade=surface==4 ? 0x816e7a : 0x795e65;
            const int deep=0x503943;
            Rect(0,0,16,24,shade);
            // The cool soffit fits under the disclosed masonry. The two
            // little chiseled returns show beside an occupied footprint.
            Rect(0,0,16,5,0x36293f);
            Row(0,0,16,0x533847);
            Row(1,1,14,0x554564);
            Row(1,2,14,0x463556); Row(3,3,10,0x564667);
            Row(0,5,5,deep);Row(3,6,4,deep);
            Row(9,5,7,deep);Row(12,6,3,deep);
            Row(1,7,3,turn);P(3,6,rim);Row(10,8,3,turn);
            WearThrough(surface,false);
            for(int k=0;k<2;k++)
            {
                int x=k*14;
                Rect(x,1,2,11,deep);Row(x,2,2,0xd19975);
                Rect(x+k,3,1,7,0x986963);
                Row(x,10,2,0x6b4a51);Row(x,11,2,0xc0876b);
            }
            Row(0,16,2,turn);Row(14,17,2,turn);
            Row(0,17,1,rim);Row(13,18,3,turn);
            Row(0,18,4,turn);
            Rect(0,19,16,5,turn);
            Row(4,19,8,shade);Row(7,20,3,shade);
            Row(0,20,2,rim);Row(13,21,3,rim);
            Row(0,22,5,rim);Row(3,21,3,rim);
            Row(9,22,7,rim);Row(0,23,16,rim);
            Row(2,22,2,Hemp);P(14,22,Knot);P(9,23,Hemp);
            P(2,15,rim);Row(11,16,2,turn);
            // Ragged diagonal edge of the shade. Plain sand shows
            // through a little farther on the open side of the return.
            for(int x=9;x<16;x++)
            {
                int y=23-(x-8);
                Rect(x,y,1,24-y,rim);
                if(x>10)Rect(x,y+2,1,22-y,surface==4?0xd4b69f:0xb8887c);
            }
            P(13,20,Hemp);Row(7,22,4,rim);Row(12,17,2,turn);
        }
    }
}
