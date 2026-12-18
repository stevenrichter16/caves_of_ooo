namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Woodland=ShelfEnd, Broadleaf=Woodland+8, WoodlandEnd=Broadleaf+8*6;
        internal static int GroveFrame(int x,int y) => Broadleaf+6*(PeatWorksRelief.Pattern(x,y)%8);

        private sealed partial class Painter
        {
            // Each form has a compact version for a crowded or occluded crown.
            void DrawWoodland()
            {
                for(int v=0;v<8;v++)
                {
                    Start(Woodland+v,17+v);
                    int outline=dusk?0x071822:0x11231f, under=dusk?0x09252e:0x103c33;
                    int leaf=dusk?0x113f40:v%3==0?0x236034:0x2b5929;
                    int light=dusk?0x286050:v%3==0?0x52963e:0x638736;
                    int tip=dusk?0x69956b:v%3==0?0x9ac948:0xb4be45;
                    int foot=6+v%3, lean=(v&1)==0?1:-1, head=foot+lean*(v%3);
                    int fork=v%3==0?13:16;
                    Span(2,22,12,Ink,110);Span(4,23,8,Ink,75);
                    Span(foot-4,22,8,wood[0]);Span(foot-2,21,6,wood[0]);
                    Span(foot-3,21,3,wood[3]);Dot(foot+3,21,wood[2]);
                    for(int y=21;y>=7;y--)
                    {
                        int x=foot+(head-foot)*(21-y)/14+(y>13 && y<18?lean:0);
                        int w=y>18?5:y>12?4:3;
                        Span(x-1,y,w,wood[0]);Span(x,y,w-2,wood[1]);
                        Dot(x,y,N(5)==0?wood[4]:wood[3]);
                        if(y==19 || y==14) Dot(x+1,y,wood[2]);
                    }
                    for(int k=0;k<6;k++)
                    {
                        Span(foot-k-1,fork-k,3,wood[0]);Dot(foot-k,fork-k,wood[2]);
                        Span(foot+k,fork-k-1,3,wood[0]);Dot(foot+k+1,fork-k-1,wood[3]);
                    }
                    void Spray(int x,int y,int w,int tail)
                    {
                        for(int k=0;k<7;k++)
                        {
                            int r=w-(k==0 || k==6?2:k==1 || k==5?1:0);
                            Span(x-r,y+k,2*r+1,outline);
                            Span(x-r+1,y+k,2*r-1,k<2?light:k<4?leaf:under);
                            if(k==1 || k==2) Dot(x-r+1,y+k,tip);
                        }
                        Span(x-1,y,2,tip);Dot(x-2,y+2,light);Dot(x,y+2,light);
                        Dot(x+2,y+4,leaf);Dot(x-1,y+4,leaf);
                        for(int i=0;i<tail;i++)
                        {
                            int a=x-w+1+N(w*2-1);
                            int length=1+N(4);
                            for(int k=0;k<length;k++) Dot(a,y+5+k,k==length-1?under:leaf);
                        }
                    }
                    switch(v)
                    {
                        case 0: Spray(4,8,4,4);Spray(11,6,4,4);Spray(7,3,5,2);Spray(6,0,4,0);break;
                        case 1: Spray(11,6,3,1);Spray(4,7,4,2);Spray(5,2,4,1);break;
                        case 2: Spray(4,7,4,3);Spray(11,9,4,3);Spray(10,5,5,1);Spray(10,1,3,0);break;
                        case 3: Spray(7,7,5,5);Spray(4,4,4,3);Spray(10,3,5,5);Spray(8,1,4,0);break;
                        case 4: Spray(4,8,3,1);Spray(11,5,4,1);Spray(8,1,4,2);break;
                        case 5: Spray(11,9,4,4);Spray(4,9,4,3);Spray(7,6,5,4);Spray(6,3,3,0);break;
                        case 6: Spray(9,6,4,3);Spray(4,4,3,1);Spray(7,0,3,1);break;
                        default: Spray(5,8,5,5);Spray(10,6,4,3);Spray(4,4,4,2);Spray(6,2,4,0);break;
                    }
                    Start(Broadleaf+v*6,81+v,3,2);
                    int root=16+foot;
                    Span(16,46,16,Ink,108);Span(18,47,12,Ink,77);
                    Span(root-6,46,12,wood[0]);Span(root-5,45,10,wood[1]);
                    Span(root-4,45,3,wood[3]);Dot(root+4,45,wood[2]);
                    for(int y=45;y>=17;y--)
                    {
                        int x=root+lean*((45-y)/9)+(y>30 && y<39?lean:0);
                        int w=y>41 ? 7 : y>35 ? 6 : y>24 ? 4 : 3;
                        Span(x-2,y,w,wood[0]);Span(x-1,y,w-2,wood[1]);
                        Dot(x-1,y,wood[3]);
                        if(y>37)Dot(x,y,wood[2]);
                        if(N(4)==0)Dot(x-1,y,wood[4]);
                    }
                    for(int k=0;k<8;k++)
                    {
                        Span(root-k,35-k,4,wood[0]);Dot(root-k,35-k,wood[2]);
                        Span(root+k,34-k,4,wood[0]);Dot(root+k+1,34-k,wood[2]);
                    }
                    // Finish each outside spray inside one side tile. Losing
                    // a side to a neighbor still leaves a rounded inner crown.
                    if(v!=2 && v!=6)Spray(13,15+v%2,4,1);
                    if(v!=0 && v!=5)Spray(34,14+v%3,4,2);
                    if(v!=2 && v!=3)Spray(14,24,5,4);
                    if(v!=1 && v!=7)Spray(33,24,5,3);
                    void Bough(int x,int y,int width,int drop)
                    {
                        for(int k=width;k>=0;k-=3)
                        {
                            int widthAtTip=4+(k%2);
                            int center=System.Math.Clamp(x+lean*(k-width/2),16+widthAtTip,31-widthAtTip);
                            Spray(center,y+k/3,widthAtTip,drop);
                        }
                    }
                    switch(v)
                    {
                        case 0: Bough(21,22,14,4);Bough(21,18,11,3);Bough(22,13,6,2);break;
                        case 1: Bough(22,23,14,2);Bough(19,18,8,2);Bough(27,14,5,3);Bough(20,10,4,1);break;
                        case 2: Bough(24,22,14,4);Bough(28,16,10,3);Bough(29,11,5,4);break;
                        case 3: Bough(23,19,16,4);Bough(26,14,11,4);Bough(22,10,8,3);break;
                        case 4: Bough(18,24,8,3);Bough(29,20,7,1);Bough(25,16,9,3);Bough(26,11,3,1);break;
                        case 5: Bough(24,25,17,4);Bough(25,21,13,4);Bough(19,16,6,3);break;
                        case 6: Bough(24,22,11,3);Bough(21,17,9,2);Bough(25,12,6,2);Bough(26,8,2,1);break;
                        default: Bough(20,23,14,3);Bough(26,18,10,2);Bough(19,16,8,3);Bough(21,11,4,1);break;
                    }
                }
            }
        }
    }
}
