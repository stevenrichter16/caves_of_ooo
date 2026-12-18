using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        const int Roots=WoodlandEnd, RootForms=8, RootsEnd=Roots+3*RootForms;
        internal static int RootFrame(FirmMirePart p)=>Roots+p.Row+(p.Soft?4:0);

        private sealed partial class Painter
        {
            // Four slices of one floating bed of matted roots. All long lines
            // use distance along the whole bed so they meet across the cuts.
            void DrawMireRoots()
            {
                int root=dusk?0x735646:0x86562c, reed=dusk?0xb58e54:0xd99945,
                    straw=dusk?0xe3be73:0xffdf80, loam=dusk?0x33303a:0x563929,
                    rush=dusk?0x497565:0x829946, dark=dusk?0x152535:0x2a3222;
                for(int pose=0;pose<3;pose++)
                for(int form=0;form<RootForms;form++)
                {
                    bool soft=form>=4;
                    int row=form%4, offset=row*H;
                    Start(Roots+form+pose*RootForms,row+81);
                    for(int y=0;y<H;y++)
                    {
                        int v=y+offset;
                        int Bend(int t,int period)
                        {
                            int r=(v+t)%period;
                            return r<period/4?0:r<period/2?1:r<3*period/4?0:-1;
                        }
                        int l=2+Bend(3,19),r=13+Bend(11,27);
                        if(soft){l+=1;r-=1;}
                        for(int x=0;x<W;x++)
                        {
                            int k=N(17),inset=System.Math.Min(x-l,r-x);
                            int color=inset<0?water[k<3?4:3]:inset==0?water[1]:
                                inset==1?(k<5?rush:dark):k<3?root:k<5?dark:loam;
                            if(inset<0 && (v+x*3+pose)%21==0)color=water[5];
                            Dot(x,y,color);
                        }
                        for(int j=0;j<3;j++)
                        {
                            int x=4+3*j+Bend(j*7,23)+Bend(j*9,31);
                            int turn=(v+j*5)%13;
                            if(soft && turn<5)continue;
                            Dot(x,y,dark); Dot(x+1,y,turn<3?root:reed);
                            if(turn==4||turn==8)Dot(x+1,y,straw);
                        }
                        if(v%7<2)Span(l,y,2,rush);
                        if(v%11==3)Span(r-1,y,2,reed);
                        if(soft && (v+3)%14<4)
                        {
                            int a=(v+3)%14;
                            Span(2+a,y,6+a,water[2]);
                            Span(3+a+pose,y,3,water[a==0?6:4]);
                        }
                    }
                    // Crosswise broken cane, and tufts with two pale seed heads.
                    for(int i=0;i<6;i++)
                    {
                        int x=1+N(8),y=1+N(21),dir=N(2)*2-1;
                        if(soft && (i%2==0 || (y+offset+3)%14<5))continue;
                        for(int j=0;j<6;j++)
                        {
                            int yy=y+dir*(j/3);
                            Dot(x+j,yy+1,loam);
                            Dot(x+j,yy,j==0?straw:j<4?reed:root);
                        }
                    }
                    int u=row%2==1?12:2, side=row%2==1?-1:1;
                    int h=10+(row*7)%13;
                    for(int k=0;k<7;k++)
                    {
                        Dot(u+side*(k/4),h-k,dark);
                        Dot(u+side*(k/4+1),h-k,k<3?rush:reed);
                        Dot(u+side*(2+k/2),h-k*2/3,rush);
                    }
                    Dot(u+side*2,h-6,straw);Dot(u+side*2,h-7,reed);
                    Dot(u+side*5,h-5,straw);
                    int tip=(row&1)==0?12:0;
                    Span(tip,row*3+4+pose,3,water[5]);
                    Dot(tip+1,row*3+4+pose,water[6]);
                    if(soft)Span(5,17-pose,6,water[4]);
                    // Wet ends at the level of the grass on both banks.
                    if(row==0||row==3)
                    {
                        int y=row==0?0:H-1;
                        Span(0,y,3,g[1]);Span(13,y,3,g[1]);
                        for(int x=3;x<13;x+=2)Dot(x,y,x%3==0?reed:rush);
                    }
                }
            }
        }
    }
}
