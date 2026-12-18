namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int OldStone=HarvestEnd, RoadEnd=OldStone+16*6;

        private sealed partial class Painter
        {
            // The old carriageway has a packed ochre bed under worn courses of
            // stone. A wheel cuts each shoulder inside the crumbling grass edge.
            void DrawOldRoad()
            {
                for(int i=0;i<96;i++)
                {
                    Start(OldStone+i,3389+i);
                    Grassland(i%12);
                    Carriageway(i%16);
                }
            }

            void Carriageway(int rim)
            {
                int dust=dusk?0x554347:0x947254,grit=dusk?0x453742:0x84603c;
                int worn=dusk?0x685456:0xb39875,shine=dusk?0x897174:0xd6c39a;
                int cool=dusk?0x615862:0x9e9a82,cut=dusk?0x372f3c:0x6f5036;
                int low=dusk?0x353332:0x57522e;
                int Inset(int x,int y)
                {
                    int d=32;
                    if((rim&1)!=0)d=y;
                    if((rim&2)!=0)d=System.Math.Min(d,W-1-x);
                    if((rim&4)!=0)d=System.Math.Min(d,H-1-y);
                    if((rim&8)!=0)d=System.Math.Min(d,x);
                    return d;
                }
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int d=Inset(x,y);
                    if(d<=1&&N(5)>d)continue;
                    Dot(x,y,d<=2?low:d==3||N(9)==0?grit:dust);
                }
                // Stagger the stone lengths and break the courses where the
                // bed has sunk. The shadow is only one pixel deep.
                for(int row=0;row<4;row++)
                {
                    for(int x=-N(6);x<W;)
                    {
                        int w=5+N(7),h=3+N(3),y=row*6+N(2);
                        int face=N(3)==0?cool:N(4)==0?dust:worn;
                        if(N(6)!=0)
                        {
                            int chip=N(3);
                            for(int j=0;j<=h;j++)for(int a=0;a<w-1;a++)
                            {
                                if(Inset(x+a,y+j)<4||j==0&&(a<=chip||a==w-2)||j>=h-1&&a==0)continue;
                                int c=j==h?grit:j==0&&a<w-3?shine:face;
                                if(N(18)==0)c=dust;
                                Dot(x+a,y+j,c);
                            }
                        }
                        x+=w;
                    }
                }
                for(int side=1;side<=8;side*=2)
                {
                    if((rim&side)==0)continue;
                    bool across=side==1||side==4;
                    int length=across?W:H,depth=across?H:W;
                    void Mark(int t,int d,int c)
                    {
                        if(side==4||side==2)d=depth-1-d;
                        int x=across?t:d,y=across?d:t;
                        if(Inset(x,y)>=3)Dot(x,y,c);
                    }
                    int line=depth*2/3;
                    for(int t=0;t<length;t++)
                    {
                        // Slim twin pressure marks, interrupted by surviving flags.
                        int v=line+(t>3&&t<length-3&&N(6)==0?1:0);
                        if(N(8)!=0)Mark(t,v-1,worn);
                        Mark(t,v,N(6)==0?cut:grit);
                        if(N(5)!=0)Mark(t,v+1,grit);
                        if(N(4)!=0)Mark(t,v+2,dust);
                        if(N(4)==0)Mark(t,v+3,shine);
                        if(N(5)==0)
                        {
                            int edge=3+N(3);
                            Mark(t,edge,low);Mark(t+1,edge,g[2]);
                            Mark(t,edge-1,g[4]);Mark(t+1,edge-2,g[5]);
                        }
                    }
                }
                for(int i=0;i<8;i++)
                {
                    int x=N(W),y=N(H);
                    if(Inset(x,y)<3)continue;
                    Dot(x,y,grit);
                    if(N(2)==0)Dot(x,y-1,shine);
                }
            }
        }
    }
}
