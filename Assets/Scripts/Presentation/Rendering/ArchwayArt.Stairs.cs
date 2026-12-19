using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Four broad landings flare toward the viewer. The upper two belong
        // to the bank tile and the lower two to the approach. Never reveal
        // the cap because the foot was seen. One wide foot per zone atlas.
        readonly partial struct Painter
        {
            internal void FrontSteps(bool lower,bool timber,bool red,bool pale)
            {
                int dark=timber ? 0x321e18 : red ? 0x58281c : pale ? 0x604425 : 0x69301f;
                int joint=timber ? 0x583421 : red ? 0x7c3c28 : pale ? 0x826337 : 0x964925;
                int face=timber ? 0x824e2d : red ? 0x9f5234 : pale ? 0xaa8451 : 0xbc602d;
                int top=timber ? 0xbb8750 : red ? 0xd88050 : pale ? 0xd6b47b : 0xe6964d;
                int light=timber ? 0xd6a663 : red ? 0xe69b63 : pale ? 0xe4ca93 : 0xf4af64;
                int edge=timber ? 0xf2c980 : red ? 0xffc98a : pale ? 0xfde3a9 : 0xffdc86;
                int center=lower ? W : W/2;
                var data=pixels;
                int origin=start+center;
                void Put(int column,int row,int color,byte alpha=255)
                {
                    data[origin+row*Stride+column]=
                        new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,alpha);
                }
                if(lower)
                    for(int i=-16;i<16;i++)
                        for(int j=0;j<5;j++)
                            if(i>=-14 || j>1) Put(i,j,0x140e11,(byte)(j<2 ? 60 : 124));
                for(int tier=0;tier<2;tier++)
                {
                    int step=lower ? tier : tier+2;
                    int half=lower ? 15-tier*4 : 8;
                    int bottom=(lower ? 6 : 0)+tier*9;
                    for(int j=0;j<9;j++)
                    {
                        int width=half-(lower && j>5 ? (j-4)/2 : 0);
                        for(int i=-width;i<width;i++)
                        {
                            int side=Min(i+width,width-1-i);
                            int grain=Fleck(i+21,step*13+j);
                            int c=j switch
                            {
                                0=>dark, 1=>joint, 2=>face, 3=>edge,
                                4 or 5=>light, _=>top
                            };
                            if(j>=4 && grain%9==1) c=j>5 ? light : top;
                            if(j==8 && step<3 && side>1) c=face;
                            if(timber)
                            {
                                // End cuts and grain run across the path.
                                if(j==6 && (i+step*3+30)%11<5) c=face;
                                if(j==4 && side==2) c=joint;
                            }
                            else if(i==(step%2==0 ? -3 : 3) || step==0 && i==6)
                                c=j<=2 ? joint : j==3 ? light : face;
                            if(side==0) c=i<0 && j>=3 ? light : dark;
                            if(side==1 && i>=0 && j>=3) c=face;
                            Put(i,bottom+j,c);
                        }
                    }
                }
            }
        }
    }
}
