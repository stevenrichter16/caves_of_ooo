using Brood = CavesOfOoo.Core.ReedNurseryPart.Brood;

namespace CavesOfOoo.Rendering
{
    // Floating spawn, wriggling tails and the split cases at the waterline.
    // All frames share the marsh sheet and its existing light blend.
    internal sealed partial class PeatWorksPalette
    {
        const int Eggs=CapEnd, Tails=Eggs+4, Froglet=Tails+4, Cases=Froglet+4, CutStems=Cases+1, Splash=CutStems+1, NurseryEnd=Splash+5;
        internal static int NurseryFrame(Brood brood,bool splash)=>brood switch
        {
            Brood.Eggs=>Eggs, Brood.Tails=>Tails, Brood.Surfacing or Brood.Ready=>Froglet,
            Brood.Open=>splash ? Splash : Cases, Brood.Stubble=>CutStems, _=>-1
        };

        private sealed partial class Painter
        {
            void DrawNursery()
            {
                int edge=dusk?0x0b1024:0x0d1c23, dark=dusk?0x153440:0x12433c,
                    pool=dusk?0x19606b:0x1a7361, foam=dusk?0x74d1bf:0x8bdec6,
                    pearl=dusk?0xb9fff1:0xedffda, straw=dusk?0xd09c60:0xf2cc75,
                    husk=dusk?0x875552:0xa46030, eye=dusk?0xffca59:0xffe054;
                for(int slot=Eggs;slot<NurseryEnd;slot++)
                {
                    bool cut=slot==CutStems;
                    int pose=slot>=Cases ? 0 : (slot-Eggs)%4;
                    int lean=pose==1?1:pose==3?-1:0;
                    Start(slot,pose);
                    Span(1,21,14,edge,99);Span(3,22,10,edge,79);
                    if(!cut)
                    {
                        Blade(7,19,0,7,g[4],edge);
                        Blade(9,19,14,5,g[5],edge);
                        Blade(11,19,15,11,g[6],edge);
                        Blade(5,19,0,12,g[5],edge);
                        Stroke(4,18,4,7,edge,2);Stroke(4,16,4,7,straw);
                        Stroke(10,17,10+lean,4,edge,2);Stroke(10,16,10+lean,4,straw);
                        Stroke(10+lean,7,11+lean,2,edge,4);
                        Stroke(10+lean,6,11+lean,2,husk,2);
                        Stroke(9+lean,5,10+lean,2,straw);
                        Dot(11+lean,1,pearl);
                        Stroke(4,9,3+lean,5,edge,3);
                        Stroke(4,8,3+lean,5,husk,2);Dot(3+lean,5,straw);
                    }
                    Span(0,18,16,dark);Span(1,19,14,dark);Span(3,20,10,dark);
                    Span(2,18,12,pool);Span(4,19,8,pool);
                    Span(1+pose,20,3,foam);Span(12-pose,17,3,foam);
                    if(cut)
                    {
                        for(int x=3;x<=12;x+=3)
                        {
                            int y=13+x%4;
                            Stroke(x,19,x-1,y,edge,3);
                            Stroke(x,18,x-1,y,husk);
                            Span(x-2,y,2,straw);
                        }
                        continue;
                    }
                    void Egg(int x,int y,bool open)
                    {
                        Rect(x-1,y-1,3,3,edge);Span(x-1,y,3,foam);
                        Span(x-1,y-1,2,pearl);Dot(x,y+1,pool);
                        if(!open)Dot(x,y,edge);
                        else {Dot(x,y-1,dark);Dot(x-1,y-1,pool);}
                    }
                    if(slot==Cases || slot>=Splash)
                    {
                        Egg(4,17,true);Egg(8,18,true);
                        Blade(12,18,8,11,g[5],edge);
                        if(slot>=Splash)
                        {
                            int t=slot-Splash;
                            int lift=6-(t-2)*(t-2);
                            Span(5-t,18,2+t,foam);Span(9,19,2+t,pearl);
                            Dot(6-t,16-lift,pearl);Dot(10+t,17-lift,foam);
                            Span(8+t/2,15-lift,2,pearl);
                            Dot(6-t,17-lift,foam);
                        }
                    }
                    else if(slot<Tails)
                    {
                        int bob=pose==2?1:0;
                        Egg(4,14+bob,false);Egg(8,13,false);
                        Egg(11,15-bob,false);Egg(6,17,false);Egg(10,18,false);
                        Dot(3+pose,11,foam);
                    }
                    else if(slot<Froglet)
                    {
                        // Opposing motions, each flick precedes the head.
                        int flick=pose==0?-1:pose==2?1:0;
                        void Fry(int x,int y,int dir)
                        {
                            Stroke(x-dir,y,x-dir*4,y-flick*dir,pearl,2);
                            Stroke(x-dir,y,x-dir*4,y-flick*dir,edge);
                            Span(x-1,y-2,3,foam);Rect(x-1,y-1,3,3,edge);
                            Dot(x+dir,y-1,eye);Dot(x-dir,y+1,pool);
                        }
                        Span(1,14,13,dark);Rect(2,15,12,3,pool);
                        Fry(7+lean,14,1);Fry(7-lean,18,-1);
                    }
                    else
                    {
                        int y=pose==2?14:15;
                        Rect(4,y,8,4,edge);Rect(5,y,6,3,g[5]);
                        Span(6,y+2,4,straw);
                        foreach(int x in new[]{5,10})
                        {
                            Rect(x-1,y-2,3,3,edge);Dot(x,y-1,eye);
                            Span(x-1,y+3,2,g[6]);
                        }
                    }
                }
            }
        }
    }
}
