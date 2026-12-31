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
            // A run of the spade lifts two or three bricks of peat.
            // Break the tool rhythm before the next cut. Where the blade
            // has gone through the sod, the pale layer rises to the lip.
            int bay=u/47, hand=Scatter(bay,2);
            int width=6+hand%6, toe=(hand/19)%11;
            int index=u%47-toe, span=(2+hand/7%2)*width;
            bool cut=index>=0 && index<span && hand%8!=2;
            int turn=index/width, offset=index%width;
            int pitch=Scatter(bay,turn+14);
            int moss=Scatter(u/4,10);
            int lip=4+Scatter(u/12,8)%4+moss%4-1;
            if (cut) lip=Math.Min(lip,3+pitch%4+moss%2);
            int bog=night ? 0x0c1720 : 0x1e161b;
            int green=night ? 0x20524b : 0x6d7c34;
            int folded=night ? 0x133632 : 0x414b22;
            int rim=night ? 0x519078 : 0xc0b853;
            int russet=night ? 0x724547 : 0xb65c31;
            int ochre=night ? 0x603d40 : 0x98452b;
            int warm=night ? 0x935e4c : 0xd48542;
            int skin=night ? 0x482e33 : 0x753b2c;
            int loam=night ? 0x291d28 : 0x402225;
            int seam=night ? 0x36535a : 0x525043;
            if (depth<=lip)
            {
                if (depth==lip) return bog;
                if (depth>=lip-2) return n%5==0 ? green : folded;
                if (depth==lip-3) return n%4==0 ? green : rim;
                return n%3==0 ? folded : green;
            }
            int face=Scatter(u/18,2);
            int fiber=Scatter(u/3,depth/2);
            int vein=depth-(11+face%4+Scatter(u/7,5)%2);
            int c=vein<0 ? loam : vein==0 ? russet : vein<3 ? skin : loam;
            if (vein<0 && fiber%4==0 && depth>lip+2) c=skin;
            if (vein==1 && n%4!=1 && face%3!=0) c=fiber%3==0 ? russet : warm;
            if (depth==19 && fiber%4<=1) c=bog;
            if (depth>=20)
            {
                // Leave the last two pixels in shadow. The broken cool
                // edges sit above the real water, including at a breach.
                if (depth==20 && (u+13)%54<17 || depth==21 && moss%6==0)
                    return n%6==1 && moss%2==0 ? (night ? 0x467677 : 0x807045) : seam;
                return depth==20 && fiber%6<4 ? loam : bog;
            }
            if (cut)
            {
                int d=depth-lip, foot=15+(pitch/3)%5-depth;
                // Only the upper edge is still square. Two spade-widths
                // down, water has freed the fibers and stained the heel.
                if (d==1) c=bog;
                else if (foot>0)
                {
                    if (d<6 || fiber%4==2 && d<9) c=skin;
                    if (depth<14 && d>2 && d<9 && (pitch&2)!=0 && offset>0)
                        c=vein==0 || fiber%4==1 ? russet : ochre;
                    if (offset==0 && d<=6) c=loam;
                    if (d==4 && pitch%3!=0 && offset>0 && offset<width-2) c=russet;
                    if (offset==1 && d<7 && pitch%5!=2) c=d<5 ? warm : russet;
                    if (d>4 && vein>=1 && offset+2<width && offset>1 && fiber%2==0) c=skin;
                }
                else if (foot==-1 && offset>1 && n%5<3) c=bog;
            }
            else if (depth-lip<3+moss%5 && (moss%5==2 || moss%4==3))
            {
                if ((u&3)==1 || (u&3)==0 && depth-lip<3) c=folded;
                if ((u&3)==2 && depth-lip<5) c=green;
            }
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
