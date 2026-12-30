using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // 16 wide, three feet of rise (six pixels apiece) and a clear
        // through direction. Full height is split at y=24 in play.
        static int BlockIn(int i,int x,int y)
        {
            int j=Math.Min(2,x/5);
            int lift=i switch {
                0=>j*6+5,                        // one full wedge
                1=>x/4*5+4,                      // open slabs
                2=>x<8 ? 6 : 17,                 // split notch
                3=>x+3,                          // sloping gully
                4=>x*7/16*3+2,                   // shallow rungs
                _=>j*7+4                         // three staggered cuts
            };
            int k=y-lift;
            if(k>(i==3?9:12)) return 0;
            if(i==1 && k< -4 || i==2 && x==8 && k>4 ||
                i==3 && k< -1 && x>4 && x<12 || i==4 && k< -2 && x%4==3 ||
                i==5 && k< -6-Math.Min(2,x%5) || y<1)return 0;
            if(k<0)return (k==-1 || k==-6) ? S : 0xaa5d4b;
            if(k==0 || k==11) return 0xfff3c2;
            if(k>11)return S;
            if(x%5==4 || k>8)return 0xd98554;
            return 0xfad588;
        }

        static void StudySteps(string folder)
        {
            const int w=30,h=38;
            int[] work=new int[w*6*h*2];
            Array.Fill(work,0xefbb7b);
            for(int i=0;i<6;i++)
            for(int y=0;y<32;y++)
            for(int x=0;x<16;x++)
            {
                int c=BlockIn(i,x,y);
                if(c==0)continue;
                int k=(h-4-y)*w*6+i*w+x+6;
                work[k]=S;
                work[k+6*w*h]=c;
            }
            Write(Path.Combine(folder,"step-studies.ppm"),work,6*w,2*h);

            // Two, three and four broad separations over the same drop.
            // Repeat with the sides hidden. Preserve the chosen junctions
            // at the toe, cut below the tread and top edge in all palettes.
            const int pitch=52;
            int[] strips=new int[3*pitch*h*3];
            for(int i=0;i<3;i++)
            for(int r=0;r<3;r++)
            for(int y=0;y<h;y++)
            for(int x=0;x<pitch;x++)
            {
                int a=r==1 ? 0x403450 : r==2 ? 0xf2d1bb : 0xe0a875;
                int k=y-2;
                int u=x-19;
                if(x<19 && k>=0 && k<=(i==0?4:6) || x>34 && k>=0 && k<=30)
                    a=k<0 ? 0x904244 : k<18 ? 0xac4c48 : 0xf7c77e;
                if(u>=0 && u<16 && k>=0)
                {
                    int c=i==0 ? BlockIn(1,u,k) : i==1 ? BlockIn(2,u,k) : CutStone(u,k,r==2 ? 1 : 0);
                    if(c!=0)a=c;
                }
                if(r==1)
                {
                    int b=a&255,g=(a>>8)&255;
                    a=(a>>16)*31/100<<16 | g*44/100<<8 | b*79/100;
                }
                strips[((r+1)*h-1-y)*3*pitch+i*pitch+x]=a;
            }
            Write(Path.Combine(folder,"treads.ppm"),strips,3*pitch,3*h);
        }
    }
}
