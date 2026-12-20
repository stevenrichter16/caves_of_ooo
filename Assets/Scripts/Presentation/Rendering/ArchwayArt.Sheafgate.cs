using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly Tile[] wheelBin;

        readonly partial struct Painter
        {
            // The iron tyre is fixed to the front of the bin. The open back
            // shows either the stack of oak offcuts or a different deposit.
            internal void WheelBin(int load)
            {
                const int dark=0x341b19, oak=0xb26030, cut=0xf4bf64, strap=0x565254;
                Fill(0,1,16,3,0x261618,120);
                Fill(1,3,14,13,dark);
                Fill(2,4,12,9,0x76412c);
                Fill(2,14,12,1,oak);
                for(int x=3;x<14;x+=3) Fill(x,4,1,8,0x4a2920);
                if(load==1)
                {
                    for(int x=2;x<13;x+=4)
                    {
                        int top=x==6 ? 22 : x==10 ? 19 : 20;
                        Fill(x-1,12,5,top-11,dark);
                        Fill(x,12,3,top-12,oak);
                        Fill(x,top-2,3,2,cut);
                        Fill(x+1,13,1,top-16,0xe49448);
                    }
                }
                if(load==2)
                {
                    Fill(3,12,10,7,dark); Fill(4,12,8,6,0xa17851);
                    Fill(7,12,1,6,cut); Fill(4,15,8,1,cut);
                }
                Fill(1,11,14,2,dark); Fill(2,12,12,1,0xe39346);
                for(int i=-6;i<=6;i++)
                for(int j=-6;j<=6;j++)
                {
                    int d=i*i+j*j;
                    if(d>42)continue;
                    int x=7+i,y=8+j;
                    if(d>=19) Dot(x,y,d>=35 ? dark : d>=29 ? strap : j>i ? cut : oak);
                    else if(i*j==0 || i==j || i==-j)Dot(x,y,0xe19040);
                    else Dot(x,y,0x42221c);
                }
                Fill(6,7,3,3,dark); Dot(7,8,0xe7d294);
            }
        }
    }
}
