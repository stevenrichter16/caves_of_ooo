using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // These are stains on the original working yard. They survive
            // a missing pump, like the track outside a ruined linen wall.
            void CutYard()
            {
                Start(Archive.Tread,17726,9,5);
                int width=9*W, height=5*H;
                int peat=dusk?0x383437:0x594934;
                int pale=dusk?0x4b4954:0x856343;
                int damp=dusk?0x242630:0x392e27;
                int iron=Stipple(Tea(6),DockStone(4),8);
                for(int x=0;x<width;x++)
                for(int y=0;y<height;y++)
                {
                    int u=x-width/2,v=y-height/2-6;
                    int edge=Math.Min(Math.Min(x,width-1-x),Math.Min(y,height-1-y));
                    int c=Stipple(peat,pale,N(3));
                    int arc=u*u+(v*3/2)*(v*3/2);
                    if(arc<2256+N(486))c=Stipple(peat,damp,4+N(4));
                    if(arc<1056)c=Stipple(peat,damp,8+N(6));
                    if(arc<676)c=Stipple(peat,damp,13+N(6));
                    if(edge<6)c=Stipple(peat,c,edge*4);
                    Dot(x,y,c);
                }
                for(int i=0;i<194;i++)
                {
                    int x=N(width-9)+1,y=N(height-3)+1;
                    Span(x,y,1+N(4),Stipple(peat,i%3==1?pale:damp,4+N(10)));
                }
                // Water is carried down to the survey line as well as up to
                // storage. Leave a deep dark scar along one side of the run.
                for(int i=0;i<48;i++)
                {
                    int y=25+N(87),x=80+(y-52)/4+N(7);
                    Span(x,y,2+N(3),Stipple(peat,damp,8+N(9)));
                    if(i%5==0)Span(x+1,y-1,3,iron);
                }
                // Three broken courses of broad flags settle into the mud.
                for(int row=0;row<3;row++)
                {
                    int y=54+row*9;
                    for(int j=0;j<5;j++)
                    {
                        int i=j-2;
                        if(row==0 && i==-2 || row==2 && i==2)continue;
                        int dx=width/2+i*12+(row==1?3:0)-6;
                        int v=y+N(3);
                        int c=Stipple(DockStone(4),Tea(5),7+N(8));
                        if(j==0 || j==4)c=Stipple(c,damp,8);
                        for(int t=0;t<9;t++)
                        {
                            int a=dx+(t==0 || t==8?2:0),w=t==0 || t==8?8:11;
                            Span(a,v+t,w,t==0?Stipple(c,Flax(7),11):t==8?damp:c);
                        }
                        Span(dx+2,v+2,3,iron);Span(dx+6,v+6,4,Stipple(c,damp,6));
                        if(j==2)continue;
                        if(N(3)==1)Span(dx+2,v,4,Stipple(damp,Tea(3),6));
                    }
                }
                for(int i=0;i<49;i++)
                {
                    int x=(i%2==0?26:103)+N(12),y=54+N(25);
                    int length=1+N(6);
                    Span(x,y,length,Stipple(peat,damp,10+N(12)));
                    if(i%4==0)Span(x+2,y-1,length,iron);
                }
            }

            void CutEnds()
            {
                // Three broad capped boards are flush with both shores of
                // the main run. Use a separate drawing at either end.
                for(int j=0;j<2;j++)
                {
                    Start(Archive.Nose+j*3,21437+j,3);
                    int a=j==0?1:0;
                    Rect(0,a,48,23,Ink);
                    for(int n=0;n<4;n++)
                    {
                        int y=a+n*6;
                        int c=Stipple(Flax(3),Flax(6),7+N(6));
                        Rect(1,y+1,46,4,c);Span(1,y+1,46,Flax(5));
                        Span(2+N(18),y+3,10+N(12),Stipple(c,Flax(3),11));
                        Dot(3,y+3,Flax(1));Dot(44,y+3,Flax(1));
                    }
                    int v=j==0?3:13;
                    for(int i=0;i<2;i++)
                    {
                        int u=i==0?0:44;
                        Rect(u,v,4,10,Tea(1));Rect(u+1,v+1,2,8,Tea(5));
                        Span(u,v,4,Tea(6));Span(u+1,v+3,2,Flax(1));
                        Dot(u+1,v+2,Flax(7));Dot(u+1,v+7,Flax(6));
                    }
                }
            }
        }
    }
}
