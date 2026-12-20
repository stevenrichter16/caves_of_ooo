namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Sixteen exposed-edge masks, three long-face variants, two outcrops,
        // the mouth and the petal overlay fill the final atlas row.
        internal const int LampRim=HaywaterEnd, LampSteps=LampRim+21, PetalDrift=LampSteps+1, LamplightEnd=PetalDrift+1;

        private sealed partial class Painter
        {
            void DrawLamplight()
            {
                int seam=dusk?0x483338:0x724339, ledge=dusk?0x89554a:0xb4774c;
                int sand=dusk?0xb47a58:0xe3aa69, edge=dusk?0xd69b68:0xffd68e;
                int moss=dusk?0x274744:0x435f36, fern=dusk?0x408574:0x86a951;
                for (int i=0;i<21;i++)
                {
                    Start(LampRim+i,4710+i);
                    int mask=i<16?i:i<19?10:0;
                    bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                    // Run strata straight through joined ends. Vertical rock
                    // ribs and the shoulders turn down only at exposed faces.
                    Shadow();
                    for (int x=0;x<16;x++)
                    {
                        int inset=!w&&x<4?4-x:!e&&x>11?x-11:0;
                        int crest=n?0:4+inset+((x+i)%7==2?1:0);
                        int toe=s?23:20-inset/2;
                        for(int y=crest;y<=toe;y++)
                        {
                            int color=y==crest&&!n||y==toe&&!s||inset==4?Ink:
                                inset==3?seam:!s&&y>=17?seam:!s&&y==16?ledge:
                                !s&&y==15?seam:!s&&y>=12?ledge:
                                !s&&y==11?edge:!s&&y==10?sand:
                                y==crest+1&&!n?fern:moss;
                            if (color==moss && (s || n))
                            {
                                if (x==1 || x==14) color=seam;
                                else if (x==2 || x==13) color=ledge;
                                else if (x==3 || x==12) color=sand;
                            }
                            if (color==moss && N(8)==0) color=fern;
                            if (color==ledge && N(8)==0) color=sand;
                            Dot(x,y,color);
                        }
                    }
                    if (s)
                    {
                        for(int y=11;y<24;y+=5)
                        {
                            Span(3,y,3,ledge); Span(10,y+1,3,ledge);
                            Dot(5,y-1,sand); Dot(11,y,edge); Dot(7,y+1,fern);
                        }
                    }
                    int u=4+i*3%7;
                    if(!s)
                    {
                        Rect(u,13,1,3,seam); Dot(u-1,12,sand); Span(u-1,17,3,ledge);
                        Span(3,13,2,sand); Dot(12,15,ledge);
                    }
                    Span(u-1,7,4,fern); Dot(u,6,fern); Span(3,9,2,fern);
                    if (i==19 || i==16 || i==3 || i==9 || i==0 || i==5)
                    {
                        Rect(u,3,1,5,seam); Rect(u-1,2,3,3,0x985525);
                        Span(u-1,3,2,0xffcb53); Dot(u,2,0xfff6ac);
                        Dot(u+3,5,0xffd45a); Dot(u+2,6,0xc88031);
                    }
                }
                // Petal litter lies outside the central foot and item area.
                Start(PetalDrift,4771);
                int pink=dusk?0xb97ca1:0xe894b1, cream=dusk?0xd8abc4:0xffded1;
                Span(1,19,3,soil[2]); Dot(2,18,pink); Dot(3,17,cream);
                Span(11,21,3,soil[2]); Dot(11,20,cream); Span(12,20,2,pink);
                Dot(6,22,pink); Dot(14,15,cream);

                Start(LampSteps,4770);
                Shadow();
                Rect(1,5,14,16,Ink); Rect(3,3,10,18,Ink);
                Rect(2,6,12,13,seam); Span(3,4,10,ledge); Span(4,4,8,sand);
                Rect(3,6,10,11,Ink);
                for(int j=0;j<4;j++)
                {
                    int y=9+3*j;
                    Span(5-j,y,6+2*j,j==0?seam:j==1?ledge:j==2?sand:edge);
                    Span(5-j,y+1,6+2*j,j<2?seam:ledge);
                }
                for(int x=2;x<=13;x+=11)
                {
                    Rect(x-1,3,3,6,Ink); Rect(x,4,1,4,0xffbe38);
                    Dot(x,4,0xfff3a3); Rect(x,10,1,5,sand);
                }
            }
        }
    }
}
