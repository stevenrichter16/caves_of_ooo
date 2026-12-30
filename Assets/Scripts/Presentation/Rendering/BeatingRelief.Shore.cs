using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // Painter coordinates point down. Only cut a corner where BOTH
        // faces are open. A shared run reaches the seam without a key line.
        static int Ledge(int mask,int x,int y,int v,bool water)
        {
            int west=(mask&8)==0 ? x : 50, east=(mask&2)==0 ? 15-x : 50;
            int north=(mask&1)==0 ? y : 50, south=(mask&4)==0 ? 23-y : 50;
            int ax=Math.Min(west,east),ay=Math.Min(north,south);

            // A break of slope near the middle, never a saw every two pixels.
            int cutX=(y>2 && y<21) ? Math.Max(0,2-Math.Abs(y-(6+v%4*4))/4) : 0;
            int cutY=(x>1 && x<14) ? Math.Max(0,2-Math.Abs(x-(3+v%4*3))/3) : 0;
            if(water)
            {
                // An isolated seep sits in an angled salt fracture. Keep a
                // wet middle, a flat end and two opposing clipped corners.
                if(mask==0)
                {
                    int u=(v&1)==1 ? 15-x : x;
                    int a=Math.Min(ax-1,Math.Min(y-3-(v>>1),19-y+(v>>1)));
                    int b=Math.Min(2*u+y-14,(15-u)*2+23-y-12);
                    return Math.Min(a,Math.Min(b,Math.Min(u+23-y,15-u+y)-7));
                }
                int bevel=Math.Min(2*ax+ay-11-v%3,ax+ay-7-v%2);
                int inset=Math.Min(ax-(v%4==2?cutX/2:0),ay-(v%4==0?cutY/2:0));
                return Math.Min(inset,(bevel+20)/2-10);
            }
            // Flakes are wider than high, including a flake surrounded on
            // all four sides. The lower plate sticks out from under its lip.
            // A narrow finger of salt ends in overlapping chisel cuts.
            // Leave just a short contact where two flakes meet along the
            // same edge. A continuous upright bar reads as a closed door.
            if ((mask&10)==0 && mask!=0)
            {
                int p=7+v%4*3;
                int bend=Math.Min(y,23-y);
                int width=3+Math.Min(4,bend/2);
                int center=7+Math.Clamp((p-y)/3,-2,2)*Math.Min(1,bend/3);
                int inside=width-Math.Abs(x-center);
                int diagonal=y-p+(x-7)/2;
                int angle=(v&1)==1 ? x : 15-x;
                int bite=angle-3+Math.Abs(diagonal);
                int end=Math.Min(north-3+angle/4,south-5+(15-angle)/3);
                return Math.Min(Math.Min(inside,bite),end);
            }
            int lx=ax-cutX,ly=ay-cutY;
            if (ax>=50) lx=50;
            if (ay>=50) ly=50;
            int lift=Math.Abs(x-4-v%3*4);
            int top=north-3-v%3+x/6;
            int bottom=south-4+v%2-x/7;
            if (mask==0)
            {
                int d=Math.Max(0,Math.Abs(y-12)-3);
                int slant=(v%2==0?x:15-x);
                return Math.Min(ax-1-d/2,Math.Min(top-2+slant/7,bottom+slant/6));
            }
            if ((mask&5)==0) ly=Math.Min(top-1,bottom+1);
            else if ((mask&5)!=5) ly-=Math.Min(2,lift/5);
            int corner=Math.Min(west+north-6-v%4,east+south-10+v%4);
            corner=Math.Min(corner,Math.Min(east+north-9+v%4,west+south-6-v%3));
            return Math.Min(Math.Min(lx,ly),corner);
        }

        // The old waterline has large tilted top planes with just a little
        // cold reflected light in the step. Keep the loose windblown sand
        // under the broken edges. One in three edges has a detached scale.
        void SaltShelf(int mask,int v,sbyte[] fractures)
        {
            bool chalk=fractures!=null;
            int inset=v%3;
            int level=(mask==0?10:6)+v%4*2;
            int turn=(v%2==0?1:-1);
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Ledge(mask,x,y,v,false);
                int k=y-level+turn*(x<10 ? x/4 : 2-(x-10)/2);
                int face=chalk?0xebceb0:0xefd4b9;
                int tone=Peach;
                int variation=0;
                if (d>=0)
                {
                    if (chalk)
                    {
                        int f=(v/SheetCols*H+y)*W*SheetCols+v%SheetCols*W+x;
                        variation=fractures[f]/3;
                    }
                    tone=face;
                    if (k>0 && k<7 && v%3!=2 && d<=6) tone=chalk?0xe9caac:0xeed3b7;
                    // Do not fit a mark into every cell of an open pan.
                    if (v%3!=1 && d<5 && x>0 && x<14 && k==0) tone=0xd3ac98;
                    if (v%3!=1 && d<5 && x>1 && x<14 && k==1) tone=0xfae2ce;
                    if (d==1 && x+v%4>5 && y>level) tone=0xf9e3c4;
                    if (d==0) tone=y>level?0xc58f77:0xffe7c7;
                }
                else if (d==-1 || d==-2 && y>=level)
                    tone=y>=level?0xe6b18c:0xe3ac7c;
                else if (inset==2 && d>=-4 && y==level+8 && x>4 && x<11)
                    tone=0xf6d5a7;
                // Red is the brightest channel here. Keep a sunlit edge
                // from wrapping to cyan when its fracture receives grain.
                int grain=Math.Min(255-(tone>>16),variation+N(5)-2);
                Dot(x,y,Tone(tone,grain));
            }
        }

        // A bleached rim, a thin tide stain, then a glassy blue-green shelf.
        // The interior stays dark enough to read a broken sky reflection.
        void BrineEdge(int mask,int v,bool film)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Ledge(mask,x,y,v,true);
                // Follow the wetted depth through a joint. Switching palette
                // just on a one-ended inlet leaves two different blues meeting
                // at the tile edge, most visibly on the little three-cell hook.
                int c=d switch
                {
                    < -2 => 0xeaccad,
                    -2 => 0xf8e5ca,
                    -1 => 0xe9cbb4,
                    0 => (x*2+y/3+v)%8<4 ? 0xb98774 : 0xf6dfb5,
                    1 => (x*2+y/3+v)%12<3 ? 0xafd4ce : 0x74999e,
                    2 => 0x466f84,
                    3 => 0x355e77,
                    4 => 0x28546a,
                    5 => 0x214f66,
                    _ => 0x1b4b61
                };
                if (film && d>=1) c=d<4 ? 0x578382 : 0x6d7773;
                Dot(x,y,c);
            }
            // A near-still field with widely spaced, unequal slivers. All
            // wind, entry rings and travelling reflections move separately.
            int count=film ? 9 : v%3==1 ? 2 : v%4==0 ? 1 : 0;
            for(int i=0;i<count;i++)
            {
                int x=1+N(9),y=2+N(19),n=3+N(5);
                if (Ledge(mask,x,y,v,true)<6 || Ledge(mask,x+n-1,y,v,true)<6) continue;
                Bar(x,y,n,film?0x9f9883:i==0?0x225269:0x18455d);
                if (film) Bar(x+1,y+1,n-1,0x475c63);
                else if (i==1 && v%2==1) Bar(x+2,y+2,3,0x285e75);
            }
        }
    }
}
