using System;

namespace CavesOfOoo.Rendering
{
    // A connected elevation in native pixels. A root is drawn once over
    // the cut, not re-grown at every seam. Both the lifted rim and a ground
    // PeatBank take their face from this strip. The top is a separate surface.
    internal static class SoddenPeat
    {
        internal const int Runs=47;
        const int Period=Runs*15;
        internal static int Scatter(int x,int y)
        {
            uint v=unchecked((uint)(x*78331+y*5569+17119));
            v=unchecked((v^(v>>9))*0x7feb352du);
            return (int)((v^(v>>14))&0x7fff);
        }

        // Depth is measured down from the uppermost moss at the cut.
        internal static int Grain(int column,int depth,bool night)
        {
            int u=column%Period;
            int n=Scatter(u,depth+11);
            int lip=5+(Scatter(u/9,8)%3-1)+(Scatter(u/3,7)%3-1);
            int bog=night ? 0x0c1720 : 0x1e161b;
            int green=night ? 0x20524b : 0x6d7c34;
            int folded=night ? 0x133632 : 0x414b22;
            int rim=night ? 0x519078 : 0xc0b853;
            int russet=night ? 0x634244 : 0xaa5931;
            int warm=night ? 0x935e4c : 0xd48542;
            int skin=night ? 0x482e33 : 0x753b2c;
            int loam=night ? 0x291d28 : 0x402225;
            int seam=night ? 0x2a4850 : 0x454137;
            if (depth<=lip)
            {
                if (depth==lip) return bog;
                if (depth>=lip-2) return n%5==0 ? green : folded;
                if (depth==lip-3) return n%4==0 ? green : rim;
                return n%3==0 ? folded : green;
            }
            int split=Scatter(u/20,3)%5;
            int bed=depth-Scatter(u/31,10)%2;
            int c=bed<10 ? loam : bed<=12 ? skin : bed<15 ? russet :
                bed<=17 ? skin : bed==20 && n%5==0 ? seam : bed<21 ? loam : bog;
            if (bed==13 && split<3 && n%5!=0) c=warm;
            if (bed>=11 && bed<17 && split==1) c=loam;
            if (bed==16 && u%77<36) c=loam;
            if (depth==21 && (u+13)%54<17) c=seam;
            // Square spade bites. Leave whole shelves intact between them.
            int tool=(u+6)%47;
            if (tool<17 && depth>=lip+2 && depth<18)
            {
                if (tool==0 || tool==9) c=loam;
                else if (tool==1 || tool==10) c=depth<13 ? russet : skin;
                else if (n%7==2) c=skin;
            }
            if (depth-lip<6 && (u%23==6 || u%23==5 || u%51==0))
                c=depth-lip==1 || u%23==6 ? green : folded;
            return c;
        }

        internal static int Pixel(int column,int depth,bool night)
        {
            // A forked root tears into the peat at unequal intervals.
            // Some are truncated halfway by the cutting iron.
            int u=column%Period, group=u/47;
            int axis=group*47+13+Scatter(group,8)%20;
            int color=Grain(u,depth,night);
            if (depth<3 || group%4==1) return color;
            int h=depth-3, length=group%3==2 ? 11 : 17+group%2;
            if (h>length) return color;
            int dir=(group&1)==0 ? -1 : 1;
            int k=axis+dir*(Math.Min(h,6)/3-Math.Max(h-6,0)/2);
            int d=(u-k)*dir;
            int bark=night ? 0x392633 : 0x623424;
            int vein=night ? 0x805444 : 0xc5733f;
            int side=night ? 0x503739 : 0x995131;
            if(h>6 && h<length-1)
            {
                int arm=(u-axis)*dir-2-(h-6)*3/4;
                if (arm==0) return h<11 ? vein : side;
                if (arm==1 || (h<10 && arm==2)) return bark;
                if (h>10 && arm==(h-10)/3+1) return bark;
            }
            if(d==0) return h<10 ? vein : side;
            if(d==1 || d==-1 && h<10) return bark;
            if(h<6 && (d==-2 || d==2)) return side;
            return color;
        }
    }
}
