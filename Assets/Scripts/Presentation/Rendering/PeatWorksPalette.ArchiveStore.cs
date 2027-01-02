using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DrawArchive()
            {
                ArchiveLinen();
                DigRooms();
                DigCommons();
                for(int i=0;i<3;i++)
                {
                    WaxSheet(i);
                    LeadString(i);
                    DigStake(i);
                }
                FolioDesk();
                Start(Archive.Stair,31507);
                Stairwell();
                Start(Archive.Offering,33507);OfferingStone();
                GlassRack(Archive.Caddy,34412,Tea(6));
                for(int n=0;n<2;n++)
                {
                    Start(Archive.Circle+n,31596);
                    Windlass(n==0);
                    if(n==0)Span(5,15,5,dusk?0x58859b:0x51969a);
                }
                for(int j=0;j<4;j++)
                {
                    RiverStones(j,Archive.Fire);
                    Start(Archive.Signal+j,31563);
                    Beacon(j==3?0:j+1);
                    Start(Archive.Salver+j,31470+j);
                    // Supply cases travel in pairs of buckled straps.
                    // Weathering is not a statement about their contents.
                    int brass=Flax(7);
                    Shadow();
                    Rect(0,6,16,16,Flax(0));Rect(1,7,14,14,Flax(3));
                    Rect(1,7,14,5,Flax(5));Span(1,7,14,brass);
                    for(int y=13;y<20;y+=3)Span(1,y,14,Flax(2));
                    for(int i=0;i<6;i++)Span(2+N(8),14+N(6),1+N(4),Flax(4));
                    Span(1,12,14,Flax(1));Span(1,20,14,Flax(5));
                    for(int x=3;x<=11;x+=8)
                    {
                        Rect(x-1,7,3,14,Flax(1));Rect(x,7,1,14,Tea(5));
                        Dot(x,8,Flax(8));Span(x,12,2,brass);
                    }
                    if(j!=2)
                    {
                        Stroke(8,8,6,14,Flax(7));Rect(6,14,4,4,Flax(1));
                        Rect(6,14,3,3,Flax(7));Span(7,15,2,RedTag(1));
                    }
                }

                for(int n=0;n<64;n++)
                {
                    Start(Archive.Basalt+n,29900+n);
                    DockWall(n&15,n>>4);
                }
                for(int n=0;n<16;n++)
                {
                    Start(Archive.Plinth+n,29800+n);
                    DockFlags(n);
                }
                for(int house=0;house<2;house++)
                {
                    int width=11-house;
                    for(int u=0;u<width;u++)
                    {
                        Start(Archive.Cornice+12*house+u,30111+u);
                        DockWall(10,u%4);
                        if(u==0 || u==width-1)continue;
                        if(house==0)
                        {
                            Rect(0,8,16,15,Flax(0));Span(0,8,16,Flax(4));
                            // Shelves recessed in the masonry. Rolled linen
                            // and bundles of pressed sheets, no loose stock.
                            for(int y=9;y<22;y+=6)
                            {
                                int p=N(10);
                                if((u+y)%6!=3)
                                {
                                    for(int h=0;h<2+N(2);h++)
                                    {
                                        int left=2+p/3+N(2);
                                        Span(left,y+4-h,6+N(4),Flax(3+N(3)));
                                        Dot(left+2,y+4-h,Flax(2));
                                    }
                                    Dot(7,y+3,RedTag(2));
                                }
                                Span(1,y+5,15,Flax(4));
                            }
                            Rect(0,9,2,13,Flax(2));Rect(1,9,1,13,Flax(4));
                        }
                        else
                        {
                            // Two joined lengths of a patched hanging.
                            int i=u-1;
                            int h=10+Math.Min(i,7-i)*2;
                            for(int x=0;x<16;x++)
                            {
                                int len=h+(i<4?x/8:(15-x)/8);
                                int box=(x+2)%8;
                                for(int y=6;y<len;y++)
                                {
                                    int c=y==len-1?Flax(0):y==len-2?Flax(5):
                                        y==len-3?RedTag(1):Flax(box<2?3:box<5?5:4);
                                    Dot(x,y,c);
                                }
                            }
                            if(i is 0 or 7)
                            {
                                int post=i==0?1:12;
                                Rect(post,6,3,14,RedTag(0));Rect(post,7,2,10,RedTag(2));
                                Span(post,9,3,Flax(6));
                            }
                        }
                    }
                    for(int n=0;n<2;n++)
                    {
                        Start(Archive.Gable+2*house+n,29443+n);
                        DockWall(n==0?8:2,n);
                        int x=n==1?2:8;
                        Rect(x,3,6,19,Flax(0));Rect(x+1,3,4,18,Flax(3));
                        Rect(x+1,3,1,16,Flax(5));
                        for(int j=0;j<3;j++)Span(x,5+6*j,6,Flax(6));
                        Rect(x+2,2,2,6,house==1?RedTag(2):Flax(8));
                    }
                }
            }
        }
    }
}
