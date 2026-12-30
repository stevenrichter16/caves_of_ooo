using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // 32 frames at 12 fps. A deep breath, a tug at the off-side,
        // then a slacker knot with a travelling load and a small return.
        static (int tip,int belly)[] Beats(int kind)
        {
            int[] edge=kind switch
            {
                0=>new[]{0,0,0,0,-1,-1,-1,-1,0,1,2,2,2,2,2,2,1,0,-1,-1,-1,-1,0,0,0,0,0,0,0,0,0,0},
                1=>new[]{0,0,0,0,0,0,0,0,-1,-2,-2,3,6,3,0,-2,2,5,3,1,-2,2,1,-1,1,0,0,0,0,0,0,0},
                _=>new[]{0,0,0,0,0,0,0,0,0,-1,-1,0,1,2,4,4,2,1,0,-1,0,2,2,1,0,-1,0,0,0,0,0,0}
            };
            int[] weight=kind switch
            {
                0=>new[]{0,0,1,1,1,2,2,2,2,2,1,0,-1,-2,-3,-4,-4,-4,-4,-3,-3,-2,-1,-1,0,1,1,1,1,0,0,0},
                1=>new int[32],
                _=>new[]{0,0,0,0,0,0,0,0,1,1,1,0,-1,-1,-1,-2,-2,-2,-1,-1,0,0,0,1,1,0,0,0,0,0,0,0}
            };
            var frames=new (int,int)[32];
            for(int k=0;k<32;k++) frames[k]=(edge[k],weight[k]);
            return frames;
        }
        static void Motion(string folder)
        {
            string frames=Path.Combine(folder,"Cloth");
            Directory.CreateDirectory(frames);
            const int w=188, h=64;
            var swatch=new BeatingForms(48,72);
            var broad=Beats(0);var shortTug=Beats(1);var wave=Beats(2);
            var sheet=new int[8*h*w];
            for(int i=0;i<32;i++)
            {
                var rgb=new int[w*h];
                Array.Fill(rgb,0xe6a776);
                for(int variant=0;variant<3;variant++)
                {
                    var a=(variant==0?broad:variant==1?shortTug:wave)[i];
                    swatch.Indigo(0,a.tip,a.belly);
                    swatch.Blit(rgb,w,variant*59+35,0,0);
                }
                Write(Path.Combine(frames,$"{i:D2}.ppm"),rgb,w,h);
                int shot=Array.IndexOf(new[]{0,9,11,12,14,17,21,24},i);
                if(shot>=0) Array.Copy(rgb,0,sheet,shot*w*h,w*h);
            }
            Write(Path.Combine(folder,"timing.ppm"),sheet,w,8*h);
        }
    }
}
