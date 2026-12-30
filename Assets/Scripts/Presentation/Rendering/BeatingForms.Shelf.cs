using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // One world-registered column at the edge of a real sand table.
        // The paper-thin blonde drift and the harder brick-red footing
        // have separate bedding. Neither changes the level tread.
        internal readonly struct Shelf
        {
            readonly int x, tilt, eddy, front, band, lift, flare, wash, heel;
            internal Shelf(int u,int row)
            {
                x=u;
                double s=.026*u;
                tilt=(int)Round(6*Sin(s)+4*Sin(s*.5));
                eddy=(int)Round(3*Sin(s*1.14+.3));
                front=u+row*79;
                band=(int)Round(2*Sin(front*.058)+1.65*Sin(front*.032+.39));
                lift=(int)Round(1.23*Sin(front*.104+.23)+.73*Sin(front*.067+.62));
                flare=(int)Round(5*Sin(front*.047+.23));
                wash=(int)Round(3*Sin(front*.021+.8)+2*Sin(front*.056+.94));
                heel=(int)Round(1.48*Sin(front*.103)+.79*Sin(front*.04));
            }

            internal int Face(int j,int edge,int n)
            {
                int h=j+band;
                int v=j-lift;
                int c=h switch { <4=>0x99454a,<8=>0xb45349,<12=>0xbf604f,
                    <14=>0xce704e,<17=>0xe28b58,_=>0xea9860 };
                if(v<8 && j>3 && h>6)c=0xc66651;
                if(j+heel==3 && band>0)c=0x813745;
                if(j<4 && h<2)c=0x883d44;
                int shear=j*3+wash+lift;
                int shed=(front+shear+94)%97;
                if(shed<5 && j>5 && j+flare>=10)c=shed==0 ? 0xffb576 : 0xe18a58;
                if(shed<30 && h==8 && j>5)c=0xf28d53;
                if(shed<34 && h==7 && j>5)c=0x914143;
                if(v==12 && flare>0)c=0xf3a066;
                if(v==11 && flare>-2)c=0xad4c40;
                // The thin strata disappear under a shallow fan of sand.
                int depth=17-j;
                if(depth<=3+wash)c=depth<=1+wash ? 0xf19f65 : 0xdf7953;
                if(depth==3+wash && flare>0)c=0xffad68;
                if(depth==0)c=0xfdb976;
                if(n%163==0 && j>=4)c=0xffbd7d;
                if(n%101==0 && j>4 && j<14)c=0xab5045;
                if(j==0)c=0x763645;
                if(j==1)c=0x89394a;
                if(edge<3)c=SandFold.Blend(c,0x9b4546,(3-edge)*4);
                if(edge==0)c=j<7 ? 0x693040 : 0xac5045;
                return c;
            }

            internal int Surface(int y,int n)
            {
                int v=(y+tilt+x/12+64)%63;
                int k=(x+3*y+eddy+206)%191;
                int w=(v+eddy+68)%63;
                int c=v switch { <4=>0xf8bc7f, <10=>0xfac184, <22=>0xf6b77d,
                    <32=>0xf3b178, <47=>0xf3ae74, <55=>0xf4b478, _=>0xf7b87a };
                if(v==9 && k<115)c=0xffd28d;
                if(v==10 && k<98)c=0xeb9f68;
                if(w==17 && k<58)c=0xffce89;
                if(w==20 && k<35)c=0xf8c586;
                if(v>42 && v<=45 && k>113)c=0xe9a26b;
                if(k>145 && v==42)c=0xfec387;
                if(v==5 && k>83 && k<125 && n%4>0)c=0xffdfa0;
                if(n%443==0)c=0xffe6af;
                if(n%577==0)c=0xda855d;
                return c;
            }
        }
    }
}
