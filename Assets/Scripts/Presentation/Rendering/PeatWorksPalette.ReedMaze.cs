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

            // Pale branched panicles stand above arching leaves. The
            // shorter clump is a fan of folded blue-green blades.
            void ReedClump(int variant,bool tall)
            {
                int foot=15+variant*3%7, root=4+N(8), wind=variant%3==0 ? -1 : 1;
                int shade=dusk ? 0x08242a : 0x1c3524;
                int leaf=dusk ? 0x267267 : 0x4a8657;
                int edge=dusk ? 0x519b85 : 0x98ba6a;
                Span(2,foot-1,12,shade,95);
                Span(0,foot,16,0x091e22,138);
                Span(2,foot+1,12,0x091e22,88);
                for (int i=0; i<6; i++)
                {
                    int tip=(i*3+N(3))%16;
                    Blade(root+N(5)-2,foot,tip,(tall ? 8 : 5)+N(6),i%2==0 ? leaf : g[4],shade);
                }
                if (tall)
                {
                    int heads=variant%4==0 ? 2 : 1;
                    for (int i=0; i<heads; i++)
                    {
                        int x=heads==1 ? root : 4+i*6;
                        int y=foot-8-N(3)+i*2;
                        int lean=i==0 ? wind : -wind;
                        Stroke(root,foot,x,y,shade,2);
                        Stroke(root,foot-1,x,y,g[5]);
                        // An arcing stem with alternating side fronds, then
                        // the pale broken edge on the lit side of the plume.
                        for (int h=0; h<5; h++)
                        {
                            int spine=x+lean*(h*h/6);
                            int barb=h%2==0 ? lean : -lean;
                            Stroke(spine,y-h,spine+barb*2,y-h-1,soil[3],2);
                        }
                        for (int h=0; h<5; h++)
                        {
                            int spine=x+lean*(h*h/6);
                            int barb=h%2==0 ? lean : -lean;
                            Stroke(spine,y-h-1,spine+barb*2,y-h-2,dusk ? 0x83aa99 : 0xce9c49);
                            Span(spine-1,y-h-1,2,dusk ? 0xb3d5bd : 0xffdf91);
                            if (h%2==0) Dot(spine+barb*2,y-h-2,dusk ? 0xe1ebcf : 0xffefb3);
                        }
                    }
                }
                Blade(root,foot+1,1+N(3),4+N(5),edge,shade);
                Blade(root+1,foot,13+N(3),5+N(4),leaf,shade);
                if (!tall) Blade(root,foot+1,root+wind*3,9+N(4),edge,shade);
                Span(root-3,foot,3,g[2]);
                Span(root+1,foot-1,3,leaf);
            }
        }
    }
}
