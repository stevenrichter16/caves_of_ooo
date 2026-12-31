namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // These twenty frames fit in the spare row space after the tracks.
        // Like ordinary cattails they share day, twilight and night pages.
        private const int Plume=FootpathEnd, ClumpCount=10, Sedge=Plume+ClumpCount, ReedEnd=Sedge+ClumpCount;
        // Twenty matching shadows occupy the last spare row of the marsh sheet.
        private const int SunkRush=FenEnd, ReedGroundEnd=SunkRush+ClumpCount*2;
        internal static int ReedMat(int form,int pattern)
            => SunkRush+pattern%ClumpCount+(form==2 ? ClumpCount : 0);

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
                    Start(SunkRush+i,i+131);
                    ReedLitter(i,true);
                    Start(SunkRush+ClumpCount+i,i+163);
                    ReedLitter(i,false);
                }
            }

            static int ReedRoot(int variant)
                => variant switch {0=>5,1=>8,2=>9,3=>5,4=>10,5=>6,6=>7,7=>11,8=>4,_=>8};

            // The last light sits near one head. Along the back of the
            // stand, long fallen leaves cross the next gap in the stems.
            // Everything stays beneath visitors and within the real bed.
            void ReedLitter(int variant,bool tall)
            {
                int root=ReedRoot(variant), dir=root<8 ? 1 : -1;
                bool pressed=variant is 1 or 4 or 7;
                int side=root+dir*(pressed ? 5 : 3);
                int head=(tall ? pressed ? 6 : 3 : 11)+N(4);
                int reach=(tall ? 10 : 8)+N(3);
                int light=tall ? 48+N(40) : 26+N(19);
                if (dusk)
                {
                    for (int y=0;y<H;y++)
                    for (int x=0;x<W;x++)
                    {
                        int dx=x-side+(y-head)*dir/3, dy=y-head;
                        float w=1-UnityEngine.Mathf.Sqrt(dx*dx+dy*dy*.74f)/reach;
                        if (w>0) Dot(x,y,0x51d7bb,(byte)(w*w*light));
                    }
                }

                int dark=dusk ? 0x0a1f25 : 0x192c1e;
                int leaf=dusk ? 0x10403d : 0x32472b;
                int vein=dusk ? 0x286053 : 0x59642e;
                for (int i=0;i<3;i++)
                {
                    int x=2+N(11), y=5+N(9), length=3+N(7);
                    int k=x+dir*(2+N(5));
                    Stroke(x-1,y+1,k-1,y-length,dark,3);
                    Stroke(x,y,k,y-length,i==1 ? vein : leaf,2);
                    if (i==0)
                    {
                        Stroke(k,y-length,k+dir*4,y-length+3,dark,2);
                        Stroke(k,y-length,k+dir*4,y-length+2,leaf);
                    }
                }
                // Fold the dry ends back across the roots. Unequal
                // tails break the straight gap between touching fans.
                int fold=variant is 0 or 3 or 6 ? -dir : dir;
                int baseX=root-fold*(1+N(3)), notch=17+N(3);
                int edge=baseX+fold*(4+N(4));
                int rim=variant is 3 or 9 ? 20 : H-1;
                Stroke(baseX-1,14,edge-1,notch,dark,4);
                Stroke(edge-1,notch,edge-fold*4,rim,dark,4);
                Stroke(baseX,14,edge,notch,leaf,2);
                Stroke(edge,notch,edge-fold*4,rim,leaf,2);
                Stroke(edge,notch,edge-fold*2,notch+2,vein);
                if (pressed || variant==0)
                {
                    int peak=root+dir*(2+N(3));
                    Stroke(root-2,rim,peak-1,12,dark,3);
                    Stroke(peak-1,12,peak+dir*5,5,dark,3);
                    Stroke(root,rim,peak,12,leaf,2);
                    Stroke(peak,12,peak+dir*5,5,vein);
                }
                Span(root-3,19+N(3),7,dark,142);
            }

            // Two seed-bearing stems on a shared root, one wind-stripped
            // brush, or the folded fan that remains below a bank of stems.
            // Preserve an open side and a small break in each silhouette.
            void ReedClump(int variant,bool tall)
            {
                int root=ReedRoot(variant);
                int bottom=tall ? 18+N(6) : variant switch
                {
                    0 or 4 or 8 => 15+N(2), 1 or 6 => 19, _ => 21+N(3)
                };
                int dir=root<8 ? 1 : -1;
                bool pressed=variant is 1 or 4 or 7;
                int dark=dusk ? 0x091928 : 0x142620;
                int back=dusk ? 0x103a3b : 0x2d472c;
                int mid=dusk ? 0x23635a : 0x608040;
                int tip=dusk ? 0x489181 : 0x9cab53;
                int crease=dusk ? 0x75ada1 : 0xc2be72;
                int straw=dusk ? 0x795b48 : 0xb88644;

                Span(root-4,bottom-1,8,dark,84);
                Span(root-4,bottom,9,dark,137);
                Span(root-3,bottom+1,5,dark,93);
                Stroke(root-2,bottom,root-3,bottom-4,back,5);

                // The lower fans bend down under their own weight. Preserve
                // the turn of the leaf even where its tip grazes the ground.
                void Arch(int x,int side,int rise,int reach,int color)
                {
                    int y=bottom-rise, elbow=x+side*(reach-2);
                    Stroke(x-1,bottom,elbow-1,y,dark,3);
                    Stroke(elbow-1,y,elbow+side*3-1,y+2,dark,3);
                    Stroke(x,bottom-2,elbow,y,color);
                    Dot(elbow-side,y,color);
                    Stroke(elbow,y,elbow+side*3,y+2,mid);
                    Dot(elbow+side*3,y+3,back);
                }

                if (!pressed) Blade(root-dir*2,bottom,root-dir*(4+N(3)),tall ? 10+N(4) : 6+N(4),mid,dark);
                Blade(root,bottom,root+dir*(5+N(4)),tall ? 10+N(6) : 7+N(5),tip,back);
                if (variant%3==0)
                    Blade(root+dir,bottom-1,root+dir*2,tall ? 14 : 10,mid,dark);
                else
                    Arch(root+dir,dir,4+N(4),5+N(3),mid);

                if (tall)
                {
                    bool twins=variant is 0 or 3 or 5 or 9;
                    if (twins) Ear(root,bottom,root-dir*3,6+N(3),4,-dir,false);
                    int apex=pressed ? 4+N(3) : 1+N(2);
                    Ear(root,bottom,root+dir*(pressed ? 4 : 2),apex,pressed ? 6 : 8,dir,!twins);
                }
                else
                {
                    Arch(root-dir,-dir,pressed ? 5 : 7+N(3),4+N(3),variant%3==1 ? straw : tip);
                    if (!pressed)
                        Blade(root-1,bottom,root-dir*3,8+N(5),crease,dark);
                }
                Arch(root,dir,4+N(4),6,variant%4==1 ? straw : tip);
                Blade(root-dir,bottom,root-dir*5,3+N(4),mid,dark);
                Span(root-3,bottom,6,back);
                Span(root-1,bottom-1,3,mid);
                Dot(root-2,bottom-2,tip);
            }

            void Ear(int foot,int y,int x,int top,int length,int side,bool splitting)
            {
                int stem=dusk ? 0x687c5d : 0xb6a255;
                int dark=dusk ? 0x0d1b29 : 0x22261d;
                int umber=dusk ? 0x573748 : 0x813d26;
                int ochre=dusk ? 0x975746 : 0xd57432;
                int silk=dusk ? 0xc38b67 : 0xffc372;
                Stroke(foot-1,y,x-1,top+length-1,dark,3);
                Stroke(foot,y-2,x,top+length,stem);
                for (int i=0;i<length;i++)
                {
                    int u=x+side*(i<2 ? 2 : i<5 ? 1 : 0);
                    int v=top+i;
                    Span(u-1,v,3,dark);
                    if (i==0) {Dot(u,v,ochre); continue;}
                    Span(u-1,v,2,umber);
                    if (i<length-1) Dot(u-1,v,i<4 ? silk : ochre);
                    if (i<4) Dot(u,v,ochre);
                    if (splitting && (i==2 || i==4))
                    {
                        Dot(u+side,v-1,silk);
                        Dot(u+side*2,v-2,stem);
                    }
                }
            }
        }
    }
}
