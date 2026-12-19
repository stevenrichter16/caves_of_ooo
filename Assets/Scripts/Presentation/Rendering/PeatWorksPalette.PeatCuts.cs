namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private const int CutPatterns=4, CutEnd=ReedEnd+5*CutPatterns;
        internal static int CutFrame(int stage,int variant)
            => ReedEnd+(stage-1)*CutPatterns+variant%CutPatterns;

        private sealed partial class Painter
        {
            // A split through the root mat, then an undercut with stringy
            // roots and slabs on the ground. Preserve the bank on both sides.
            void DrawPeatCuts()
            {
                for (int stage=1;stage<=5;stage++)
                for (int v=0;v<CutPatterns;v++)
                {
                    Start(CutFrame(stage,v),v+191);
                    int middle=7+(v&1), lean=v<2 ? -1 : 1;
                    int lo=stage==1 ? 4 : 1, hi=stage<3 ? 10+stage*3 : 21;
                    for (int y=lo;y<=hi;y++)
                    {
                        int spine=middle+lean*((y/3)%3-1);
                        int reach=stage;
                        int width=y<6 ? reach : y>=17 ? reach-1 : reach+1;
                        int left=System.Math.Max(1,spine-width-N(2));
                        int right=System.Math.Min(14,spine+width+N(2));
                        Span(left,y,right-left+1,soil[0]);
                        if (stage>=3 && y>5 && y<16)
                            Span(left+1,y,right-left-1,Ink);
                        Dot(left,y,soil[y<8 ? 6 : 4]);
                        Dot(right,y,soil[2]);
                        if (y%4==2) Span(left-1,y,2,soil[5]);
                    }

                    // Torn roots catch the light at the upper lip.
                    int fiber=dusk ? 0xf3b676 : 0xffdb80;
                    Stroke(middle-2,lo,middle+1,lo+3,fiber);
                    Stroke(middle+1,lo+3,middle+lean,lo+6,soil[5]);
                    if (stage>=2)
                    {
                        Span(middle-stage,2,stage+1,g[6]);
                        Stroke(middle-stage,3,middle-1,6,soil[5]);
                        Stroke(middle+2,6,middle+lean,11,fiber);
                        Stroke(middle+lean,10,middle+3*lean,13,soil[5]);
                    }
                    if (stage>=3)
                    {
                        Stroke(middle-4,9,middle-2,13,soil[6]);
                        Stroke(middle-2,13,middle-3,16,soil[4]);
                        for (int i=0;i<stage-1;i++)
                        {
                            int x=2+i*3+N(2),y=18+N(4);
                            Span(x-1,y+2,5,soil[0]);
                            Rect(x,y,3,2,soil[3]);
                            Span(x,y,2,soil[6]);
                        }
                    }
                    if (stage==5)
                    {
                        // The last sliver is still impassable. Show daylight
                        // above the rubble without erasing the low sill.
                        for (int y=0;y<13;y++)
                        {
                            int x=middle-3+(y/3)%2;
                            Span(x,y,6-y/4,g[2]);
                            Dot(x+1,y,g[N(3)+1]);
                            Dot(x-1,y,soil[5]);
                        }
                    }
                }
            }
        }
    }
}
