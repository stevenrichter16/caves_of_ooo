namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Deck=VineEnd, DeckVariants=5;
        private const int DeckEnd=Deck+16*DeckVariants;

        // End caps, joined boards and three vanishing planks share the remaining
        // space on the current day/night page. The tide cannot touch this apron.
        internal static int ApronFrame(int mask,int damage=0)
            => Apron+damage*4+((mask&2)!=0 ? 1 : 0)+((mask&8)!=0 ? 2 : 0);

        private sealed partial class Painter
        {
            void DrawAprons()
            {
                for (int damage=0; damage<=5; damage++)
                for (int ends=0; ends<4; ends++)
                {
                    Start(Apron+damage*4+ends,ends+471);
                    bool east=(ends&1)!=0, west=(ends&2)!=0;
                    int mid=dusk ? 0x504537 : 0x9a653f;
                    int light=dusk ? 0x827459 : 0xcd985e;
                    int heart=dusk ? 0x675b44 : 0xb87f4d;
                    int worn=dusk ? 0xa09476 : 0xe6b576;
                    int split=dusk ? 0xcc9556 : 0xffce75;
                    int rim=dusk ? 0x312829 : 0x603924;
                    Span(0,21,16,Ink,102);
                    Span(0,22,16,Ink,62);
                    Rect(0,3,16,3,rim);
                    Rect(0,15,16,6,rim);
                    Span(0,19,16,Ink);
                    for(int i=0;i<16;i++)
                    {
                        // Carry the rub towards the stair. Keep the two
                        // central boards under their original fracture.
                        int plank=i/4;
                        int rub=8+(ends*5+plank*7)%4;
                        int loss=0;
                        if (i>=4 && i<8 && damage>=2) loss=(damage-1)*3+N(3);
                        if (i>=8 && i<12 && damage>=4) loss=(damage-3)*4+N(3);
                        for(int j=1;j<18;j++)
                        {
                            if (j>=18-loss && j<16) continue;
                            bool lane=System.Math.Abs(j-rub)<5;
                            int c=i%4==0 ? rim : i%4==1 ? light : lane ? heart : mid;
                            if (i%4==1 && lane && (plank+ends)%3!=2) c=worn;
                            if (i%4==3 && N(9)==0) c=rim;
                            if (i%4==2 && j>=5 && j<=7 && ends==plank) c=light;
                            if (j==17-loss && loss!=0) c=split;
                            if (j==1 || j==17) c=Ink;
                            if ((i==0 && !west) || (i==15 && !east)) c=rim;
                            Dot(i,j,c);
                        }
                        if (i%4==2) { Dot(i,4,Ink); Dot(i,16,Ink); }
                    }
                    if (!west) { Rect(0,1,2,17,rim); Span(0,2,2,light); }
                    if (!east) { Rect(14,1,2,17,rim); Span(14,2,2,light); }
                    if (damage>0)
                    {
                        Rect(8,6,1,5,Ink); Rect(9,5,1,3,split);
                        Rect(7,10,1,3,Ink); Dot(6,11,split);
                        Span(9,20,4,light);
                    }
                    if (damage>=3) { Rect(12,3,1,6,Ink); Rect(11,8,1,3,split); }
                }
            }

            void DrawDeck()
            {
                for(int v=0;v<DeckVariants;v++)
                for(int mask=0;mask<16;mask++)
                {
                    Start(Deck+v*16+mask,v+39);
                    Trestle(mask,v);
                }
            }

            // The path bends up and down one cell at a time. Carry the same
            // boards across the whole width, with a fascia only at exposed edges.
            void Trestle(int mask,int v)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int l=w?0:1,r=e?16:15,t=n?0:2,b=s?24:18;
                // Wet timber has a cool grey cast. Reserve the honey colors
                // for the bindings and the traveler's coat.
                int shade=dusk ? 0x2c2838 : 0x453837;
                int pale=dusk ? 0x82615b : 0xb08565;
                int dark=dusk ? 0x423342 : 0x67504b;
                int mid=dusk ? 0x52434f : 0x846556;
                Rect(l,t,r-l,b-t,shade);
                for(int i=0;i<4;i++)
                {
                    int x=4*i;
                    int color=N(4)==0 ? dark : mid;
                    for(int y=t;y<b;y++)
                    {
                        int a=y==t && !n ? pale : color;
                        if(x>=l) Dot(x,y,shade);
                        Span(x+1,y,3,a);
                        if(N(5)==0 || !n && y<5) Dot(x+1,y,pale);
                        if(N(7)==0) Dot(x+3,y,dark);
                    }
                    if(!n) Dot(x+2,t+2,Ink);
                    if(!s) Dot(x+2,b-2,Ink);
                    if(n && s)
                    {
                        int line=5+N(15);
                        Span(x+1,line,3,shade);Dot(x+2,line+1,pale);
                    }
                }
                if(!n)
                {
                    Span(l,1,r-l,Ink);
                    Span(l,4,r-l,wood[3]);Span(l,5,r-l,wood[1]);
                    if(v==2) Span(5,3,6,Teal);
                }
                if(!s)
                {
                    Span(l,14,r-l,shade);
                    Span(l,17,r-l,wood[4]);
                    Rect(l,18,r-l,4,Ink);
                    Span(l,19,r-l,wood[2]);
                    Span(l,22,r-l,Ink,116);
                    if(v==2) Span(6,16,4,Teal);
                }
                if(!e) Rect(14,t,2,b-t,wood[0]);
                if(!w) Rect(0,t,2,b-t,wood[0]);
                // Low rope bindings on the perimeter, never in the walking lane.
                if(v==0 || !w || !e)
                {
                    int x=!e?11:1;
                    if(!n) Lashing(x,0);
                    if(!s) Lashing(x,15);
                }
            }

            void Lashing(int x,int y)
            {
                Rect(x,y,4,8,Ink);Rect(x+1,y+1,2,6,wood[3]);
                Span(x+1,y+1,2,wood[6]);Span(x,y+3,4,Teal);
                Span(x,y+4,4,0x134d50);Dot(x+1,y+3,0x90cfaa);
            }
        }
    }
}
