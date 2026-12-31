namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // These twenty frames fit in the spare row space after the tracks.
        // Like ordinary cattails they share day, twilight and night pages.
        private const int Plume=FootpathEnd, ClumpCount=10, Sedge=Plume+ClumpCount, ReedEnd=Sedge+ClumpCount;
        internal static int ReedFrame(int form,int pattern) => form switch
        {
            1 => Plume+pattern%ClumpCount,
            2 => Sedge+pattern%ClumpCount,
            _ => Rush+pattern%RushCount
        };

        private sealed partial class Painter
        {
            void DrawReedMaze()
            {
                for (int i=0; i<ClumpCount; i++)
                {
                    Start(Plume+i,i+83);
                    ReedClump(i,true);
                    Start(Sedge+i,i+107);
                    ReedClump(i,false);
                }
            }

            // Marks from the authored forms only. Ordinary untied clumps,
            // nursery eggs, empty cases and stubble keep their own bodies.
            // Lay down the shadow and free blades, then the standing stalk,
            // then the two bent leaves that cross the foot.
            void ReedClump(int variant,bool tall)
            {
                // Unequal roots break the straight garden rows. Some clumps
                // lean into their neighbour, others turn a few long blades
                // down over the matted, waterlogged leaves at their base.
                int anchor=variant switch {1 or 6=>4, 3 or 7=>11, 8 or 5=>9, _=>6};
                int baseY=tall ? 19+N(4) : 16+N(7);
                int wind=anchor<8 ? 1 : -1;
                bool swept=variant==3 || variant==4 || variant==8;
                int shade=dusk ? 0x0a1928 : 0x152224;
                int edge=dusk ? 0x468979 : 0x92a950;
                int mint=dusk ? 0x6f9b94 : 0xbec574;
                int fold=dusk ? 0x0e3639 : 0x374d27;
                int reed=dusk ? 0x206153 : 0x657d39;
                Span(2,baseY-1,11,shade,109);
                Span(anchor-6,baseY,12,shade,140);
                Span(3,baseY+1,11,shade,93);
                Stroke(anchor-2,baseY,anchor-3,baseY-6,shade,5);
                int tawny=dusk ? 0x916954 : 0xc69d57;
                int straw=dusk ? 0x574950 : 0x876035;
                int leaves=swept ? 4 : variant==2 || variant==9 ? 7 : 5;
                for(int leaf=0;leaf<leaves;leaf++)
                {
                    int tip=swept ? anchor+wind*(4+N(7)) :
                        leaf switch {0=>N(4),1=>12+N(4),2=>4+N(2),3=>9+N(3),_=>anchor+wind*N(4)};
                    int length=tall ? (leaf==2 ? 12 : 8)+N(6) : swept ? 7+N(4) :
                        variant%3==2 ? 10+N(5) : (leaf==4 ? 7 : 4)+N(6);
                    bool worn=variant==6 || variant==9 || swept && leaf==0;
                    int ridge=worn ? (leaf==3 ? tawny : straw) : leaf==4 ? mint : leaf==1 ? reed : edge;
                    Blade(anchor+N(5)-2,baseY-1,tip,length,ridge,shade);
                }
                if (tall)
                {
                    int ears=variant==1 || variant==5 || variant==8 ? 2 : 1;
                    for(int i=0;i<ears;i++)
                    {
                        int lean=i==0 ? wind : -wind;
                        int x=anchor+lean*(2+N(2));
                        int top=i==0 ? (swept ? 4+N(3) : 1+N(3)) : 5+N(4);
                        int length=i==0 ? 6+N(2) : 5;
                        int warm=dusk ? 0x87514b : 0xb45730;
                        int cap=dusk ? 0xbb8364 : 0xf19b4b;
                        int red=dusk ? 0x4c3243 : 0x7d3826;
                        Stroke(anchor-1,baseY,x-1,top+length,shade,3);
                        Stroke(anchor,baseY-3,x,top+length-1,dusk ? 0x707550 : 0xaf914d);
                        for(int h=0;h<length;h++)
                        {
                            int y=top+h, u=x+lean*(h<2 ? 2 : h<4 ? 1 : 0);
                            Span(u-1,y,3,shade);
                            if (h==0) { Dot(u,y,cap); continue; }
                            int d=(h%3==1 && h<length-1) ? -lean : lean;
                            Span(u-1,y,2,red);
                            Dot(u-1,y,h<3 ? cap : warm);
                            if (h<length-2)
                            {
                                Dot(u,y,warm);
                                Dot(u+d*2,y-1,h==2 ? cap : red);
                            }
                            if (h==1 && i==0) Dot(u-1,y-1,dusk ? 0x8eb2a1 : 0xffce79);
                        }
                    }
                }
                else
                {
                    // Low blue folded outer leaf, with a torn ridge and no
                    // pale horizontal ends like the harvested nursery.
                    int reach=anchor+wind*5;
                    int tip=baseY-8-N(5);
                    Stroke(anchor,baseY,reach,tip,shade,3);
                    Stroke(anchor+1,baseY-2,reach+1,tip,dusk ? 0x2b716c : 0x699161);
                    Stroke(reach-wind,tip+3,reach,tip-1,dusk ? 0x68a797 : 0xaabc74);
                }
                if(!swept) Blade(anchor-1,baseY,anchor-wind*5,5+N(5),reed,fold);
                Blade(anchor+1,baseY,anchor+wind*6,3+N(6),variant==6 ? tawny : edge,shade);
                if(!tall && variant%2==0)
                {
                    int s=baseY-1, k=anchor+wind*4;
                    Stroke(anchor,s,k,s-4,shade,3);
                    Stroke(k,s-4,k+wind*4,s-1,shade,2);
                    Stroke(anchor,s,k,s-5,straw);
                    Stroke(k,s-5,k+wind*4,s-2,tawny);
                }
                Span(anchor-4,baseY,6,fold);
                Span(anchor,baseY-1,3,reed);
                Dot(anchor-2,baseY-1,mint);
            }
        }
    }
}
