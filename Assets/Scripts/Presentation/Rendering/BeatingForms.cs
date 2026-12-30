using System;

namespace CavesOfOoo.Rendering
{
    // Artwork is drawn once, north down, with an integer palette. Zero is
    // clear. The same native clusters are used by the lineup and game atlas.
    internal sealed partial class BeatingForms
    {
        readonly int width, height;
        internal readonly int[] Pixels;
        internal BeatingForms(int w=16,int h=24)
        {
            width=w; height=h; Pixels=new int[w*h];
        }
        internal void Clear()=>Array.Clear(Pixels,0,Pixels.Length);

        void P(int x,int y,int ink)
        {
            if ((uint)x<width && (uint)y<height) Pixels[y*width+x]=ink;
        }
        void Row(int x,int y,int n,int ink)
        {
            if ((uint)y>=height || n<1) return;
            int right=Math.Min(width,x+n);
            x=Math.Max(x,0);
            if (right>x) Array.Fill(Pixels,ink,y*width+x,right-x);
        }
        void Rect(int x,int y,int w,int h,int ink)
        {
            for (int i=0;i<h;i++) Row(x,y+i,w,ink);
        }
        void Line(int x,int y,int u,int v,int ink)
        {
            int dx=Math.Abs(u-x),sx=x<u?1:-1,dy=-Math.Abs(v-y),sy=y<v?1:-1;
            int error=dx+dy;
            for (;;)
            {
                P(x,y,ink);
                if (x==u && y==v) break;
                int twice=2*error;
                if (twice>=dy) { error+=dy;x+=sx; }
                if (twice<=dx) { error+=dx;y+=sy; }
            }
        }

        // Inclusive polygon for small silhouettes. The scanline intersects
        // through each pixel center. Finish with a connected exterior edge.
        void Plane(int color,params int[] xy)
        {
            int low=height-1, high=0;
            for(int i=1;i<xy.Length;i+=2) { low=Math.Min(low,xy[i]);high=Math.Max(high,xy[i]); }
            Span<int> cuts=stackalloc int[32];
            for (int y=low;y<high;y++)
            {
                int n=0;
                for (int i=0, j=xy.Length-2;i<xy.Length;j=i,i+=2)
                {
                    int a=xy[i+1], b=xy[j+1];
                    if ((a>y)==(b>y)) continue;
                    int u=xy[i]+(int)Math.Round((xy[j]-xy[i])*(y+.5-a)/(b-a));
                    int at=n++;
                    while (at>0 && cuts[at-1]>u) { cuts[at]=cuts[at-1]; --at; }
                    cuts[at]=u;
                }
                for(int k=0;k+1<n;k+=2) Row(cuts[k],y,cuts[k+1]-cuts[k]+1,color);
            }
            for (int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2)
                Line(xy[j],xy[j+1],xy[i],xy[i+1],color);
        }
    }
}
