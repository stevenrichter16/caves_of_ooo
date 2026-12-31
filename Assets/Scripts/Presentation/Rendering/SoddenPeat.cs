using System;

namespace CavesOfOoo.Rendering
{
    // A connected elevation in native pixels. A root is drawn once over
    // the cut. The natural bluff and working bank have distinct profiles.
    // Each profile continues through the joins between neighboring tiles.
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

        // The raised rim broke away unevenly. A thin band of ferric
        // stain follows the buried wood through the naturally torn face.
        // Reserve the rectangular spade cuts for the destructible bank.
        internal static int Bluff(int u,int depth,int fold)
        {
            int crust=4+fold+Scatter(u/6,10)%2;
            int grain=Scatter(u,depth+19);
            int lay=Scatter(u/4,depth/2);
            int under=depth-crust;
            if (under==0) return 0x221c15;
            if (under<0)
            {
                if(under==-1) return grain%5==1 ? 0x71782b : 0x3d491d;
                if(under==-2 && lay%5<3) return 0x626221;
                if(depth<2) return grain%4==0 ? 0x73732c : 0xa89838;
                return grain%6==2 ? 0xa39636 : 0x77752c;
            }
            // A patch of roots hanging over the undercut, hairlines
            // depending on the same tuft as the straw across the top.
            int fringe=Scatter(u/3,9);
            if (under<1+fringe%6 && grain%9!=0 && fold>0 && fringe%3!=1)
            {
                if ((u%3==1 || under==1) && under<4) return 0x4e5622;
                if (u%3==2) return 0x2d371b;
                if (fringe%7<3 && under<4) return 0x79702d;
            }
            int curve=Scatter(u/21,5)%3+Scatter(u/11,6)%2;
            int sun=Scatter(u/38,2)%5;
            int seam=depth-(11+curve+fold/2);
            int color;
            if(under<=2)color=0x2c1e1e;
            else if(depth>=20)color=depth==20 && (u+12)%59<19 ? 0x41322d : 0x19181a;
            else if (depth>17)color=lay%6==0 ? 0x4e2d28 : 0x351e21;
            else if(seam<0)color=lay%7==0 ? 0x402222 : 0x562d24;
            else if(seam==0)color=sun==2 ? 0x543125 : grain%8==2 ? 0x65331d : 0x964924;
            else if(seam<=2)color=sun<2 && lay%4>0 ? 0xae5d2b : 0x794026;
            else color=lay%6==2 ? 0x371d1e : 0x572b24;
            if (depth>14 && (u+12)%47<20 && seam==3)color=0x301c1d;

            // Two or three twists emerge from a common root ball. Let
            // one broken end catch light. Clusters leave broad dark gaps.
            int group=(u+22)/53;
            int s=Scatter(group,28);
            int n=(u+22)%53-11-s%29;
            int dir=(s&1)==0 ? -1 : 1;
            int t=depth-5;
            if(t<0 || t>8+s%8 || s%6==0) return color;
            int a=n*dir-t/3+(t>5 ? (t-5) : 0);
            if(a>=-2 && a<=2 && t<5) return a==1 ? 0x9e4a25 : a==-1 ? 0x67301a : 0x361815;
            if(a==0)return t==8+s%8 ? 0xc26a35 : 0x8f4624;
            if(a==-1 || a==1 && t<10)return 0x311816;
            if(t>=4 && t<10)
            {
                int b=n*dir-2-(t-4)*2/3;
                if(b==0)return 0x693421;
                if(b==1)return 0x281619;
            }
            return color;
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
