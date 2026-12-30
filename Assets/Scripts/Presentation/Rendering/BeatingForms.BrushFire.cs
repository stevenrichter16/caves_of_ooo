using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // A low raking front peels off the fork of a burning stem. Two
        // flares in sixteen drawings. The first pulls a long thread from
        // the back of the stand. The second breaks toward the ground.
        internal const int FirePoses=16;
        static readonly (int left,int center,int right,int bend,int crown)[] Swipe=
        {
            (6,10,4,-1,0), (5,9,5,0,-1), (4,8,8,1,0), (5,9,10,1,0),
            (6,12,8,2,0), (9,15,7,1,1), (11,17,5,0,2), (9,14,4,-1,2),
            (7,11,4,-2,1), (4,10,6,-1,0), (4,8,8,0,0), (6,8,9,1,-1),
            (9,9,7,1,-1), (8,12,6,2,0), (6,13,4,1,0), (6,12,4,0,0)
        };

        internal void BrushFire(int fuel,int frame,int wind)
        {
            Clear();
            const int twig=0x492030, red=0xc73021, hot=0xfa6113, ochre=0xffab16, white=0xfff2a4;
            var p=Swipe[frame];
            int cut=3-fuel;
            int lift=Math.Max(8,p.center+1-cut*2);
            int right=Math.Max(3,p.right-cut);
            int left=Math.Max(3,p.left-cut);
            Row(3,20,10,0x742636);
            Line(1,17,6,20,twig); Line(14,16,11,20,twig);
            P(2,14+cut,hot); P(13,12+cut,red);
            Line(5,19,3,11+cut,twig); Line(10,19,13,10+cut,twig);
            // Pin the first third of each tongue to the charred root.
            // Pull its point out with the wind. The two outer tongues
            // collapse in a different order from the rising center.
            void Lick(int baseX,int length,int swerve,int tip,int wide)
            {
                for(int j=0;j<length;j++)
                {
                    int t=12*j/length;
                    int drift=wind*Math.Max(0,t-3)/3;
                    int hook=t<5 ? swerve*t/5 : t<9 ? swerve : swerve+(tip-swerve)*(t-8)/3;
                    int x=Math.Clamp(baseX+hook+drift,1,14), y=19-j;
                    int r=t<4 ? wide : t<7 ? wide-1 : t<10 ? 1 : 0;
                    int size=2*r+1;
                    Row(x-r,y,size,t>9 ? red : hot);
                    if(t<10)
                    {
                        P(x-r,y,red); P(x+r,y,red);
                        Row(x-r+1,y,size-2,t<8 ? ochre : hot);
                    }
                    if(t<6 && length>5) Row(x,y,t<3 ? 2 : 1,white);
                    else if(t==6 || t==8) P(x,y,ochre);
                    if(t>=8 && t<10 && x>1)P(x-1,y,hot);
                }
            }
            Lick(4,left,frame<6 ? -1 : 1,-1,2);
            Lick(11,right,1,frame<10 ? 1 : -1,2);
            Lick(7,lift,p.bend,p.crown,3);
            // Hot heart joins the tongues only at their bases.
            Row(4,18,8,ochre); Row(6,17,4,white);
            Row(7,18,3,white);
            // Keep one bright, connected stem at the trough of each
            // pulse, distinct from forked straw even in grayscale.
            int spine=p.bend<0 ? 6 : 7;
            int length=lift<11 ? 5 : 6;
            Rect(spine-1,19-length,4,length-2,ochre);
            Rect(spine,20-length,2,length-2,white);
            int tip=spine+(p.bend>0 ? 1 : 0);
            Row(tip-1,18-length,3,hot);
            P(tip,18-length,ochre);
            P(tip,19-length,white);
            P(3,19,hot); Row(5,20,5,twig);
            Line(1,16,3,19,twig); P(2,17,red);
            Line(3,19,5,19,twig); Line(4,15+cut,6,19,twig); P(5,18,red);
            Line(10,19,13,16,twig); P(12,17,0x821d25);
            P(13,14+cut,red); P(10,20,hot);
            if(frame is >=7 and <=10)
            {
                int k=frame-7;
                int y=4+cut*2-k;
                int x=9+k/2+wind*3;
                P(x,y,k==3 ? red : hot);
                if(k<2) P(x,y+1,ochre);
            }
            if(frame is >=13 and <=15)
            {
                int x=4+wind*2;
                P(x,8+cut-(frame-13)*2,frame==15 ? red : ochre);
            }
        }
    }
}
