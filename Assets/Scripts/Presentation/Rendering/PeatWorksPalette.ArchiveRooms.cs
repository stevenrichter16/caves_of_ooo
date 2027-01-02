using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DigRooms()
            {
                // Wear and stitching cross the courses. These are rugs on the
                // occupied floor, never part of collision or a clue to a body.
                for(int room=0;room<3;room++)
                {
                    int cols=room==0 ? Archive.Row : room==1 ? 11 : 10;
                    int rows=6-room, width=cols*W,height=rows*H;
                    int start=room==0?Archive.Floor:room==1?Archive.Blanket:Archive.Window;
                    Start(start,131402+room,cols,rows);
                    // Whole courses of grey flagstone in the supply house,
                    // russet in the bunk room, wet green slate under the tent.
                    int baseTone=dusk?room==0?0x364158:room==1?0x404757:0x403a4b
                        :room==0?0x68675b:room==1?0x797664:0x836252;
                    int dark=Stipple(baseTone,Flax(0),10),line=Stipple(baseTone,Flax(7),5);
                    Rect(0,0,width,height,baseTone);
                    for(int y=0;y<height;y+=12)
                    {
                        int bx=-(y/12%2)*13;
                        while(bx<width)
                        {
                            int w=24+N(12);
                            int stone=Stipple(baseTone,N(3)==0?Flax(5):Flax(1),N(3));
                            Rect(bx,y,w,12,stone);
                            Span(bx,y,w,dark);Rect(bx,y,1,12,dark);
                            Dot(bx+1,y+1,dark);Dot(bx+w-1,y+11,dark);
                            Span(bx+3,y+1,5+N(10),line);
                            for(int i=0;i<4;i++)Span(bx+3+N(w-7),y+2+N(9),1+N(3),Stipple(stone,dark,6));
                            bx+=w;
                        }
                    }
                    for(int j=0;j<width;j++)
                    {
                        int deep=room==0?((j+16)%64-32)*((j+16)%64-32)/110: N(2);
                        for(int i=0;i<10+deep;i++)
                        {
                            int tone=Stipple(baseTone,Flax(0),15-i*11/(10+deep)+N(2));
                            Dot(j,i,i%12==0?dark:tone);
                        }
                    }
                    if(room==0)
                    {
                        int page=dusk?0x535e73:0xb0a17d;
                        int indigo=dusk?0x232e48:0x304150;
                        Leaf(60,19,81,108,page,indigo);
                        Leaf(146,19,78,108,Stipple(page,baseTone,7),indigo);
                    }
                    if(room==1)
                    {
                        // One narrow coir strip under the doorsill. Compact
                        // dark binding, pale ends and stitches from repairs.
                        Leaf(24,42,128,44,Stipple(baseTone,Flax(3),11),Flax(2));
                    }
                    if(room==2)
                    {
                        // Warm oval patchwork near the actual bed.
                        int fill=dusk?0x593241:0x8b4430;
                        for(int y=-28;y<=28;y++)
                        {
                            int rx=(int)Math.Sqrt(28*28-y*y)*2;
                            if(rx<1)continue;
                            Span(57-rx,52+y,rx*2,Flax(1));
                            for(int x=-rx+1;x<rx-1;x++)
                            {
                                int d=(int)Math.Sqrt(y*y+x*x*.25f);
                                int patch=d==22 || d==26?Flax(6):d>22?RedTag(1):
                                    (d==20 || d==5?Flax(2):Stipple(fill,Flax(1),N(2)+((y+28)&1)));
                                Dot(57+x,52+y,patch);
                            }
                        }
                    }
                }

                void Leaf(int l,int top,int width,int height,int felt,int ink)
                {
                    Rect(l-1,top+1,width+2,height+2,Flax(1));
                    int bright=Stipple(felt,Flax(9),7),fold=Stipple(felt,Flax(2),7);
                    for(int x=0;x<width;x++)
                    for(int y=0;y<height;y++)
                    {
                        int u=Math.Min(x,width-1-x),v=Math.Min(y,height-1-y);
                        int edge=Math.Min(u,v);
                        int color=Stipple(felt,fold,N(4)+(y%2));
                        if(edge==0)color=ink;
                        else if(edge==1)color=bright;
                        else if(edge==4)color=fold;
                        else if(edge==3 && (x+y)%4<2)color=bright;
                        if(u<13 && v<13 && (u<7 || v<7) && edge>1)color=ink;
                        if(u==4 && v==4 || u==8 && v==8)color=Flax(7);
                        Dot(x+l,y+top,color);
                    }
                    for(int i=0;i<6;i++)
                    {
                        int u=l+9+N(width-27),v=top+9+N(height-20);
                        Span(u,v,4+N(5),fold);Span(u-1,v+1,3+N(4),bright);
                    }
                }
            }
        }
    }
}
