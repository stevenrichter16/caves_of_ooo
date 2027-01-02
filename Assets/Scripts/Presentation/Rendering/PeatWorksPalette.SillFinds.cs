namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Spare slices at the end of Sill's furnishings, before the shoal.
        internal const int TSteps=TBench, TWitness=TBench+1, TPith=TBench+2,
            TCinder=TBench+3, TWaterRoot=TBench+7;

        private sealed partial class Painter
        {
            void SillFinds()
            {
                Start(TSteps,17156);
                Stairwell();
                Start(TWitness,17157);
                Shadow();
                // Closed field book. A split leather strap, a projecting
                // ribbon and a pale page edge survive at one cell.
                Rect(2,6,10,15,Ink);Rect(3,5,10,15,Ink);
                Rect(3,7,8,12,wood[2]);Rect(4,7,8,10,wood[4]);
                Rect(5,6,7,2,wood[3]);Rect(4,7,1,9,wood[5]);
                Span(5,17,6,wood[0]);Span(4,18,7,wood[6]);
                Span(4,19,7,wood[4]);Span(6,8,4,wood[6]);Span(6,9,4,wood[5]);
                Span(3,12,9,wood[0]);Span(3,13,9,wood[2]);
                Rect(8,11,3,4,wood[0]);Rect(9,12,2,2,Brass);
                Dot(9,12,wood[6]);Rect(6,18,2,4,dusk?0x863947:0xb83237);
                Dot(6,18,wood[5]);
                // This top is the same diameter as the dry stump. The river
                // hides its roots. A short broken wake catches the wet bark.
                Start(TWaterRoot,17159);
                Rect(2,10,12,7,Ink);Rect(3,9,10,9,wood[0]);
                Rect(4,8,8,8,wood[1]);Rect(4,13,2,4,wood[2]);
                Rect(7,14,2,2,wood[3]);Rect(10,12,2,5,wood[2]);
                Rect(3,10,10,3,wood[4]);Rect(4,9,8,5,wood[5]);
                Rect(6,10,5,3,wood[3]);Span(7,11,3,wood[5]);
                Span(5,9,5,wood[6]);Span(4,10,2,wood[6]);
                Span(9,13,2,wood[2]);Dot(11,12,wood[0]);
                int wake=dusk?0x36738a:0x67a89f;
                Span(1,17,6,wake);Span(9,17,6,wake,138);
                Span(4,18,6,0x081925,176);Span(7,20,5,wake,153);
                Start(TPith,17158);
                Shadow();
                // A low broken branch points along the soil. A pair of
                // exposed growth rings sits well below a standing figure.
                Rect(2,12,12,7,Ink);
                Rect(3,10,10,10,wood[0]);Rect(4,9,8,12,wood[0]);
                Stroke(3,16,1,20,Ink,2);Stroke(12,16,15,19,Ink,2);
                Stroke(7,16,6,21,wood[0],2);
                for(int i=0;i<4;i++)
                {
                    int x=3+3*i;
                    Stroke(x,14,x+(i==0?-2:i==3?2:0),18+i%2,wood[2],2);
                    Stroke(x,14,x+(i==0?-2:i==3?2:0),17+i%2,wood[3]);
                }
                Rect(3,12,10,3,wood[4]);Rect(4,11,8,5,wood[5]);
                Rect(6,12,5,3,wood[3]);Span(7,13,3,wood[5]);
                Span(5,11,5,wood[6]);Span(4,12,2,wood[6]);
                Span(9,15,2,wood[2]);Dot(11,14,wood[0]);
                Span(11,16,3,Wattle(2));Dot(11,17,Wattle(4));
                Span(1,19,3,Wattle(2));Dot(2,18,Wattle(4));
                for(int i=0;i<4;i++)
                {
                    Start(TCinder+i,17160+i);
                    for(int n=0;n<24;n++)
                    {
                        int x=N(13),y=5+N(14);
                        Span(x,y,1+N(4),n%2==0?wood[0]:stone[1],114);
                        if(n%4==0)Span(x+1,y+1,2,stone[3],136);
                    }
                }
            }
        }
    }
}
