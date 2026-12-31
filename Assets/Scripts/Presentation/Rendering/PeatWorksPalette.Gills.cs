using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Horizontal joints have three heights. Nine transitions include
        // constant, climbing and descending spans. Four true contact bits.
        internal const int Gill = PipeEnd, GillEnd = Gill + 9 * 16;
        internal static int GillFrame(int profile, int joins) => Gill + 16 * profile + joins;

        private sealed partial class Painter
        {
            void DrawGills()
            {
                for (int profile = 0; profile < 9; ++profile)
                for (int joins = 0; joins < 16; ++joins)
                {
                    Start(GillFrame(profile,joins), 491 + profile);
                    FlutedBracket(profile/3, profile%3, joins);
                }
            }

            // A blunt broken end reveals the gills inside. The long edge
            // rolls outward before turning back into the next pleat. Keep the
            // value change from fruit to underside much larger than growth rings.
            void FlutedBracket(int a, int b, int joins)
            {
                int line = dusk ? 0x130f23 : 0x221326, deep = dusk ? 0x271c37 : 0x331f36;
                int fold = dusk ? 0x493054 : 0x614056, rib = dusk ? 0x815472 : 0x966070;
                int rind = dusk ? 0x70385d : 0x8e4161, cap = dusk ? 0x894f7e : 0xb25a78;
                int rose = dusk ? 0xad6785 : 0xda7a86, ivory = dusk ? 0xe8b67c : 0xffe1a4;
                int butter = dusk ? 0xbd7646 : 0xf2a44c, rust = dusk ? 0x844338 : 0xb46337;
                bool top = (joins&1)!=0, east = (joins&2)!=0;
                bool foot = (joins&4)!=0, west = (joins&8)!=0;
                bool cross = east || west;
                if (!foot) Shadow();
                int n = a*3+b;
                if (!cross)
                {
                    // Vertical growth is imbricated, like a clutch of ears.
                    // The same narrow cord passes through every exposed join.
                    for (int y=top ? 0 : 7;y<(foot ? H : 21);++y)
                    {
                        int t=Min(y,23-y);
                        int offset=Min(2,t/3)*(n%2==0 ? 1 : -1);
                        int lean=Min(3,t/2)*(n%2==0 ? -1 : 1);
                        int stemX=3+Min(offset,lean), stemEnd=12+Max(offset,lean);
                        Span(stemX,y,stemEnd-stemX+1,line);
                        Span(stemX+1,y,stemEnd-stemX-1,deep);
                        // A pinched seam swells into an uneven, fluted heel
                        // under each ear. No plank runs along the whole stem.
                        int knee=(y+2*n)%12;
                        int ribX=stemX+2+Min(knee,11-knee)/2;
                        Span(ribX-1,y,3,fold);
                        if(t<3 || knee<9) Dot(t<3 ? 5 : ribX,y,rib);
                        Span(stemEnd-3,y,2,fold);
                        if (knee>2 && knee<8) Dot(stemEnd-2,y,rind);
                    }
                    void Ear(int cx,int h,int radius,int tilt)
                    {
                        for(int j=-radius; j<=radius; j++)
                        {
                            int u=cx+j;
                            int arc=(j*j*3)/(radius*radius);
                            int apex=h+arc+j*tilt/3;
                            int edge=h+6+tilt*j/3-arc/2;
                            int baseY=h+10+(radius-Abs(j))/2;
                            if (Abs(j)>=radius-1) baseY-=4;
                            for(int k=Max(apex,top ? 1 : 0);k<=Min(baseY,foot ? 22 : 21);k++)
                            {
                                int c=k<=apex || k==baseY || Abs(j)==radius ? line
                                    : k==apex+1 ? j<1 ? rose : cap
                                    : k<edge-1 ? (j<0 ? cap : rind)
                                    : k==edge-1 ? rust
                                    : k==edge ? j<0 ? ivory : butter
                                    : k==edge+1 ? deep
                                    : (u+(k-edge)*tilt)%3==0 ? rib : fold;
                                Dot(u,k,c);
                            }
                        }
                    }
                    if (!top && !foot)
                    {
                        Ear(8,6+n%3,7,n%2==0 ? 1 : -1);
                        if(n%3!=0) Ear(4,13,4,0);
                    }
                    else if (n>=6)
                    {
                        // Older, spent brackets. The thin rim turns over
                        // and the dark gills fan down into the broad heel.
                        int c=n==6 ? 7 : 8;
                        int lean=n==6 ? -1 : 1;
                        for (int j=-7;j<=7;j++)
                        {
                            int x=c+j;
                            int bend=5 + (n==8 ? 2 : 0) + j*lean/3 + j*j/20;
                            int end=Min(21,bend+12-Abs(j));
                            for(int y=bend;y<=end;y++)
                            {
                                int d=y-bend;
                                int pleat=(x+(d*j)/12+17)%4;
                                int ink=d==0 || y==end || Abs(j)==7 ? line
                                    : d==1 ? (j*lean<3 ? rind : fold)
                                    : d==2 ? rust : d==3 ? (j*lean<0 ? butter : rust)
                                    : d==4 ? deep : pleat==1 ? rib : pleat==2 ? fold : deep;
                                Dot(x,y,ink);
                            }
                        }
                        if (n==8) Ear(5,11,4,-1);
                        else if (n==6) Ear(10,12,5,1);
                        else Ear(5,1,4,-1);
                    }
                    else if (n%3==0)
                    {
                        Ear(6,top ? 1 : 3,6,-1);
                        Ear(11,9,4,1);
                        if (foot) Ear(5,14,5,-1);
                    }
                    else if(n%3==1)
                    {
                        Ear(9,top ? -1 : 4,6,1);
                        Ear(7,8,7,-1);
                    }
                    else
                    {
                        Ear(7,top ? 0 : 2,7,-1);
                        Ear(10,10,5,1);
                        if(foot) Ear(4,13,4,0);
                    }
                    return;
                }

                // Anchor both north and south flutes before turning the cap.
                for (int y = 0; y < H; ++y)
                {
                    if (!top && y < 12 || !foot && y > 20) continue;
                    int x = y < 3 || y > 20 ? 3 : (east ? 5 : 1);
                    Span(x,y,10,line);
                    Span(x+1,y,8,deep);
                    Span(x+1,y,2,rib);
                    Dot(x+4,y,fold);
                    Span(x+6,y,2,fold);
                }

                if (top)
                {
                    // Carry a small directed lip around a turn instead of
                    // exposing a vertical run of post-like straight struts.
                    int s = east ? 1 : -1, m=east ? 6 : 9;
                    for(int j=-6;j<=6;++j)
                    {
                        int x=m+j;
                        int y=4+j*s/3+(j*j)/9;
                        Stroke(x,y,x-j/2,15,line,2);
                        if (Abs(j)==6) continue;
                        Dot(x,y+1,j<1 ? rose : cap);
                        Dot(x,y+2,rind); Dot(x,y+3,rust);
                        Dot(x,y+4,j<2 ? ivory : butter);
                        Stroke(x,y+6,x-j/2,14,j%2==0 ? rib : fold);
                    }
                }

                // Height at each joint is agreed by both original sockets.
                // If its other half is gone, close the exposed lip locally.
                int lo = west ? 0 : 1, hi = east ? 15 : 14;
                int left = 11-5*a, right = 11-5*b;
                int outer = 1;
                for (int x = lo; x <= hi; x++)
                {
                    int z = x*15-x*x;
                    int rise = Min(left,right)==1 ? 1 : a==b && a==1 ? 0 : 2;
                    int crest = (left*(15-x) + right*x + 7) / 15 - (rise*z+28)/56;
                    if (west && east && a == 0 && b == 0) crest -= z / 38;
                    int end = Min(west ? 24 : x - lo, east ? 24 : hi - x);
                    int cut = Max(0,3-end);
                    int outerY = Max(0,crest + cut);
                    int lip = crest + 5 + (z >= 29 ? 1 : 0) + (z >= 50 ? 1 : 0);
                    int inset = Max(0,4-end);
                    int toe = 20 - inset;
                    int dist = a-b;
                    if (a == b && !foot) toe -= (x < 4 ? 4-x : x > 12 ? x-12 : 0)/2;
                    for (int y = lip; y <= toe; ++y)
                    {
                        // The outward pleats all narrow toward the same root.
                        float f = (y-lip)/(float)Max(1,toe-lip);
                        float shift = (dist*5 + (a==b ? (x-7)*.44f : 0))*f;
                        int grain = (int)Floor(x + shift + .9f*f*f + 32);
                        int c = (grain&3) switch { 0 => fold, 1 => rib, 2 => deep, _ => line };
                        if (f > .84f && c == rib) c = fold;
                        if (y==toe || end==0 || y==lip) c = line;
                        Dot(x,y,c);
                    }
                    int lipY = lip - (cut > 1 ? 1 : 0);
                    for (int y = outerY; y < lipY; ++y)
                    {
                        int band = y-outerY;
                        int pigment = band == 0 || end == 0 ? line : band == 1 ? rose
                            : band == 2 && N(5) != 0 ? cap : rind;
                        if (x > 1 && x < 14 && band == 3 && N(8) < 5) pigment = cap;
                        Dot(x,y,pigment);
                    }
                    if (end == 0) continue;
                    Dot(x,lipY-2,rust);
                    Dot(x,lipY-1,butter);
                    Dot(x,lipY,(x+outer)%11 < 6 ? ivory : butter);
                    if (cut > 0) Dot(x,lipY+1,rust);
                }

                // Sister buds grow on one side of an upright face. Their
                // gills do not lead into the next tile across an open gap.
                if (a == 0 && !west || b == 0 && !east)
                {
                    int pos = !west ? 4 : 11;
                    int y = 15;
                    for (int k = -4; k <= 4; ++k)
                    {
                        int x = pos+k, t = y + (k*k)/7;
                        Stroke(x,t,x-k/2,y+6,line);
                        if (Abs(k) == 4) continue;
                        Dot(x,t+1,k<0 ? rose : cap);
                        Dot(x,t+2,rind);
                        Dot(x,t+3,k<0 ? ivory : butter);
                        if ((k&1) == 0) Dot(x,t+4,fold);
                    }
                }
            }
        }
    }
}
