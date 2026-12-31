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

        // This entire tile grants relief. Leave the edge cool right to
        // ground level, even with a traveler obscuring the middle. The
        // warm grit at the opening catches a few last flecks of sunlight.
        internal void WaysideLee(int surface)
        {
            Clear();
            int rim=surface==4 ? 0xc2a7a4 : 0xac7770;
            int turn=surface==4 ? 0xa091a1 : 0x86677a;
            int shade=surface==4 ? 0x796d8c : 0x695675;
            const int deep=0x49394f;
            Rect(0,0,16,24,shade);
            Rect(0,0,16,4,deep);
            Row(0,4,5,deep);Row(3,5,4,deep);
            Row(9,4,7,deep);Row(12,5,3,deep);
            Row(1,7,3,turn);P(3,6,rim);Row(10,8,3,turn);
            WearThrough(surface,false);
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
        }
    }
}
