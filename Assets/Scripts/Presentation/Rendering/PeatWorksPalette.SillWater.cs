using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int TShoal=348, TGleam=TShoal+108, TPorch=TGleam+24;

        private sealed partial class Painter
        {
            void CurrentLight()
            {
                // Reslice the canonical seasonal poses rather than reimplement
                // the stock and weather decisions. A spent deposit stays still.
                var sheet=FlatPixelSillRiverCatalog.BankPixels();
                for(int row=0;row<27;row++)
                for(int f=0;f<4;f++)
                {
                    Start(TShoal+row*4+f,4831+row);
                    bool pocket=row is >=9 and <=11;
                    if (pocket) SheepMeadow(1);
                    else River(row>=24 ? 0:1,-1,0);
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        var c=sheet[(row/3*24+23-y)*192+f*48+row%3*16+x];
                        int tone=c.r<<16|c.g<<8|c.b;
                        if ((pocket && tone is 0x405525 or 0x4e6029 or 0x364924)
                            || (!pocket && tone is 0x093947 or 0x082f38)) continue;
                        if(dusk)
                        {
                            int r=(c.r*8+c.b)/20, g=(c.g*12+c.b)/20, b=(c.b*13+c.g*3)/20+10;
                            tone=r<<16|g<<8|b;
                        }
                        Dot(x,y,tone);
                    }
                }
                // Use one 32px reflection, sliced after drawing. Leave the
                // horizon in shadow, with warm peaks in the middle distance.
                for(int turn=0;turn<3;turn++)
                for(int side=0;side<2;side++)
                for(int f=0;f<4;f++)
                {
                    Start(TGleam+turn*8+side*4+f,10780+turn*3+side);
                    River(0,-1,0);
                    int offset=turn==1?4:turn==2?-3:0;
                    int pale=dusk?0x6b99b4:0xffda83;
                    int back=dusk?0x184653:0x366b62;
                    int front=dusk?0x346879:0xa2925a;
                    for(int i=0;i<5;i++)
                    {
                        int phase=(i+f+turn)%4;
                        int shift=phase==0?-1:phase==2?1:0;
                        int w=5+(i*5+turn*11)%12;
                        int u=16-side*16+offset+shift*2+(i%2==0?-3:3)-w/2;
                        int v=2+i*5+(i+turn*2)%3-1;
                        Span(u-3,v,w+5,back);
                        Span(u+1,v-1,w-2,back);
                        if(i%2==0)Span(u+2,v,w-2,front);
                        if(phase!=0 && i%2==0)
                        {
                            Span(u+3,v,w/2,turn==1?front:pale);
                            Span(u+shift,v+1,2,front);
                        }
                    }
                }
            }
        }
    }
}
