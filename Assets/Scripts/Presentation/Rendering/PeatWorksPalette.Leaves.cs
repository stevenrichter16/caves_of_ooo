namespace CavesOfOoo.Rendering
{
    // The middle pose is an atlas anchor, never a free-running tile.
    // Distinguish the submitted nine slices from turf, fog and replacements.
    internal sealed class GroveDappleTile : UnityEngine.Tilemaps.Tile
    {
        internal byte Slice;
    }

    internal sealed partial class PeatWorksPalette
    {
        // A patch of light on the floor (nine slices), then the raised
        // branches on a transparent plane (six slices). Walkers paint last.
        internal const int Dapple=RootsEnd, Bower=Dapple+9, LeafStride=15,
            LeavesEnd=Dapple+3*LeafStride;

        private sealed partial class Painter
        {
            private void DrawBower()
            {
                int rim=dusk?0x111e29:0x172b22, green=dusk?0x102e33:0x1b4834;
                int leaf=dusk?0x1a444a:0x30713a, light=dusk?0x366156:0x76a343;
                int tip=dusk?0x729284:0xbed868, fruit=dusk?0x9ca852:0xd3eb50;
                int moss=dusk?0x122128:0x192d22,lit=dusk?0x253735:0x50542e;
                int fringe=dusk?0x1c302d:0x343f27, penumbra=dusk?0x192a2a:0x2d3827;
                for(int i=0;i<3;i++)
                {
                    int sway=i-1;
                    Start(Dapple+i*LeafStride,238,3,3);
                    for(int y=0;y<H*3;y++)
                    for(int x=0;x<W*3;x++)
                    {
                        int dx=2*x-47, dy=(2*y-71)*2/3;
                        int r=dx*dx+dy*dy;
                        int k=N(11);
                        int edge=1780+N(560);
                        int shade=r>edge+280?fringe:r>edge-180?penumbra:r>edge-530?rim:k<3?rim:moss;
                        Dot(x,y,shade);
                    }
                    // The sun moves between the leaves without moving the edge.
                    for(int j=0;j<75;j++)
                    {
                        int x=N(44)+2,y=N(68)+2;
                        int dx=2*x-47,dy=(2*y-71)*2/3;
                        if(dx*dx+dy*dy>1900)continue;
                        int length=N(3)+1, drift=j%2==0?sway:0;
                        Span(x+drift,y,length+1,green);
                        Span(x+drift+1,y-1,length,j%4==0?light:lit);
                        if(j%7==0)Dot(x+drift+1,y-2,tip);
                    }
                    for(int j=0;j<32;j++)
                    {
                        float angle=j*0.19635f;
                        int x=23+(int)((18+N(5))*UnityEngine.Mathf.Cos(angle));
                        int y=35+(int)((27+N(7))*UnityEngine.Mathf.Sin(angle));
                        Span(x,y,2,green); Dot(x+1,y-1,j%3==0?light:leaf);
                        if(j%5==0)Span(x-1,y-2,2,lit);
                    }

                    Start(Bower+i*LeafStride,240,3,2);
                    Span(17,46,15,Ink,118);Span(19,47,11,Ink,82);
                    for(int y=46;y>=16;y--)
                    {
                        int x=y>39?21:y>34?22:y>26?21:20;
                        int width=y>=44?7:y>=38?5:4;
                        Span(x,y,width+2,wood[0]);Span(x+1,y,width,wood[1]);
                        Dot(x+width,y,wood[3]);if(y%7<4)Dot(x+2,y,wood[2]);
                    }
                    for(int a=-1;a<=1;a+=2)
                    for(int k=0;k<14;k++)
                    {
                        int x=23+a*k,y=36-k-(a==1?3:0);
                        Span(x-1,y,4,wood[0]);Span(x,y,2,wood[2]);
                        if(k<6)Dot(24+a*k,45+k/3,wood[3]);
                    }

                    // Hand-placed lobes of the crown, with a low, fruit-bearing
                    // fork that still reads when a neighbor obscures the top.
                    void Spray(int cx,int cy,int radius,int drift)
                    {
                        cx+=sway*drift;
                        for(int y=-radius;y<=radius;y++)
                        {
                            int dx=radius-System.Math.Abs(y)*2/3;
                            if(System.Math.Abs(y)==radius)dx/=2;
                            Span(cx-dx-1,cy+y,2*dx+3,rim);
                            Span(cx-dx,cy+y,2*dx+1,y>radius/2?green:y<-radius/3?light:leaf);
                            for(int x=-dx;x<=dx;x+=2)
                            {
                                int k=N(9);
                                if(k<3)Dot(cx+x,cy+y,y<-radius/2?tip:green);
                                if(k==6)Span(cx+x,cy+y,2,y<0?light:green);
                            }
                        }
                        Span(cx-1,cy-radius,3,tip);
                    }
                    Spray(23,15,9,0);Spray(13,19,8,-1);Spray(35,20,8,1);
                    Spray(20,22,9,0);Spray(28,20,7,-1);Spray(31,12,7,1);
                    Spray(20,9,8,0);Spray(11,14,6,-1);Spray(27,7,5,1);
                    Spray(8,23,5,0);Spray(39,23,5,0);
                    Spray(20,27,5,0);Spray(27,26,5,0);
                    for(int j=0;j<8;j++)
                    {
                        int x=6+5*j,y=24+N(4);
                        for(int k=0;k<5+j%4;k++)
                        {
                            int a=x+(k>3?sway:0);
                            Dot(a,y+k,green);
                            if(k%3==0)Span(a+1,y+k,2,leaf);
                        }
                    }
                    void Apple(int x,int y)
                    {
                        Dot(x,y-2,green);Span(x-2,y-1,5,rim);
                        Span(x-1,y+2,3,rim);Span(x-2,y,5,rim);Span(x-2,y+1,5,rim);
                        Span(x-1,y,3,fruit);Span(x-1,y+1,3,light);Dot(x-1,y,0xfefbad);
                    }
                    Apple(11+sway,25); Apple(20,27);Apple(26,30);Apple(35-sway,23);
                }
            }
        }
    }
}
