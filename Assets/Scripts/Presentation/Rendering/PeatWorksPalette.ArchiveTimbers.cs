using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void BogDeck()
            {
                // The work gang cuts full planks whenever it can.
                // The two outside thirds have iron straps and black bolts.
                // If one third goes missing, recut only the exposed end.
                for(int k=0;k<12;k++)
                {
                    Start(Archive.DuckRun+k*3,44599+k,3);
                    int width=3*W;
                    Rect(0,0,width,H,Flax(0));
                    for(int y=0;y<24;)
                    {
                        int h=H-y<11?H-y:5+N(3);
                        int dry=N(7);
                        int baseColor=Stipple(Flax(3),Flax(5),8+dry*2);
                        int edge=Stipple(baseColor,Flax(7),12);
                        Rect(1,y,width-2,h-1,baseColor);
                        Span(1,y,width-2,edge);
                        Span(1,y+h-2,width-2,Flax(3));
                        for(int i=0;i<10;i++)
                        {
                            int length=1+N(9);
                            int u=2+N(width-length-4);
                            Span(u,y+1+N(h-3),length,Stipple(baseColor,Flax(i%2==0?6:2),4+N(4)));
                        }
                        // A patched scarf joint in only a few boards.
                        if(N(8)<2)
                        {
                            int x=6+N(31);
                            Stroke(x,y,x+2,y+h-2,Flax(1));
                            Dot(x-2,y+2,Flax(7));Dot(x+3,y+2,Flax(3));
                        }
                        for(int j=0;j<2;j++)
                        {
                            int u=j==0?2:width-4;
                            Span(u,y+2,2,Flax(1));Dot(u,y+1,Flax(6));
                        }
                        y+=h;
                    }
                    if(k%3==2)
                    for(int side=0;side<2;side++)
                    {
                        int u=side==0?0:width-4,v=2+side*2;
                        Rect(u,v,4,13,Tea(1));Rect(u+1,v+1,2,11,Tea(5));
                        Span(u,v,4,Tea(6));Span(u,v+12,4,Tea(2));
                        for(int i=0;i<2;i++)
                        {
                            Span(u+1,v+3+i*7,2,Ink);Dot(u+1,v+2+i*7,Flax(7));
                        }
                    }
                }
            }

            void RaisedSnags()
            {
                for(int n=0;n<4;n++)
                {
                    Start(Archive.Snag+2*n,60279+n,1,2);
                    // The upper prong can be clipped at the broken end.
                    // Broken bark exposes a dry white face. The middle of
                    // the trunk stays dark enough for the interaction rim.
                    int ink=BogFelt(0),light=Flax(8),mid=Flax(5);
                    int u=n%2==0?6:10;
                    Span(2,45,13,ink,128);Span(1,46,12,ink,145);
                    Span(4,47,7,ink,112);
                    for(int j=0;j<3;j++)
                    {
                        int x=1+6*j,h=42+j;
                        Stroke(7,35,x,h,ink,3);Stroke(7,37,x,h-1,Flax(3),2);
                        Stroke(8,36,x+1,h-3,mid);
                        if(j==0)Span(x,h+1,5,ink);
                    }
                    void Limb(int x,int y,int a,int b,int w)
                    {
                        Stroke(x,y,a,b,ink,w);
                        Stroke(x+1,y-1,a+1,b+1,Flax(3),w-2);
                        Stroke(x+1,y-2,a+1,b+1,mid);
                        if(w>=4)Stroke(x+1,y-2,a+1,b+4,Flax(6));
                    }
                    int h1=n==1?9:5+n*3;
                    Limb(u-2,26,6,16,5);
                    Limb(6,18,n%2==0?11:4,h1,4);
                    if(n!=1)
                    {
                        Limb(6,21,1,14,3);
                        Stroke(1,15,1,8,ink,2);Dot(1,9,light);
                    }
                    else
                    {
                        Limb(6,16,11,11,3);Stroke(12,11,14,6,ink,2);
                    }
                    int x1=n%2==0?12:5;
                    Span(x1-1,h1,3,light);Span(x1,h1+1,2,Flax(6));Dot(x1,h1-1,ink);
                    Limb(5,42,u-2,24,6);
                    Limb(6,37,1,31,4);Stroke(1,32,0,27,ink,2);
                    Limb(6,33,12,27,4);Stroke(12,28,14,22,ink,2);
                    Span(0,27,2,Flax(6));Span(13,24,2,light);
                    Span(u-1,24,4,Flax(6));Dot(u-1,25,light);
                    Stroke(u+1,26,9,38,Flax(1));
                    // A few bracket fungi in the lee, no sparkle or fruit.
                    Span(8,34,5,Flax(1));Span(9,33,3,Flax(6));
                    Dot(8,36,Flax(5));Span(5,39,2,BogFelt(8));
                    if(n==0 || n==3)
                    {
                        Stroke(2,14,2,21,BogFelt(3));
                        Stroke(3,15,3,19,BogFelt(8));
                    }
                }
            }
        }
    }
}
