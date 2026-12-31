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
            int u=column%Period, group=u/47;
            int seed=Scatter(group+2,5);
            int color=Grain(u,depth,night);
            if (depth<3 || seed%8<2) return color;
            // Many cuts expose only a blind end. A longer, still-attached
            // root bows to one side and turns under the overhanging turf.
            int axis=group*47+11+Scatter(group,8)%23;
            int h=depth-3, length=5+(seed/61)%14;
            if (h>length) return color;
            int dir=(seed&1)==0 ? -1 : 1;
            int elbow=3+(seed/7)%6;
            int t=Math.Max(h-elbow,0);
            int k=axis+dir*((Math.Min(h,elbow)+1)/2-t/(seed%3+1));
            int d=(u-k)*dir;
            int bark=night ? 0x241e29 : 0x341d1a;
            int vein=night ? 0x6e4741 : 0xab5831;
            int side=night ? 0x473039 : 0x743d28;
            if(t>0 && length>=11 && h<length-1 && seed%5!=1)
            {
                int arm=(u-axis)*dir-(elbow+1)/2-(t+1)*2/3;
                if (arm==0) return t<3 ? vein : side;
                if (arm==1 && t<5 || arm==-1) return bark;
                if (t>4 && t<9 && arm==t-4) return side;
            }
            if (d==0 && h==length && length<11) return night ? 0x906965 : 0xd69652;
            if (d==0) return h<elbow+1 ? vein : side;
            if (d==1 || d==-1 && h<elbow+3) return bark;
            if (h<4 && (d==-2 || d==2)) return side;
            // Flat cap of a severed root with the darker curls behind it.
            if (h==2 && d>=-3 && d<=3 && length<10) return bark;
            return color;
        }
    }
}
