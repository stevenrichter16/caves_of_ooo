using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Compare the squeeze of two claws, a sideways sweep around the
        // body and the counterweighted snap of the long hooked tail.
        static void StudyVenom(string folder)
        {
            int[] idle={0,0,0,0, 11,8,18,-1,4,-1,6,6};
            int[][][] blocks=
            {
                new[]{
                    new[]{0,-1,1,2, 11,7,16,-2,1,0,4,6},
                    new[]{0,1,2,0, 11,9,16,0,4,0,6,5},
                    new[]{0,3,0,-4, 11,11,16,3,2,2,5,7},
                    new[]{0,3,-2,-4, 11,11,16,2,4,4,6,8},
                    new[]{0,2,-1,-1, 11,10,18,0,4,1,6,7}
                },
                new[]{
                    new[]{-1,0,0,1, 10,8,14,-2,3,-1,3,6},
                    new[]{-1,1,1,0, 10,9,4,-2,-3,4,0,15},
                    new[]{1,2,0,0, 12,10,3,4,-2,24,6,27},
                    new[]{1,2,0,-1, 12,10,1,16,7,28,13,25},
                    new[]{0,1,0,0, 11,9,5,0,0,13,4,16}
                },
                new[]{
                    new[]{0,1,1,1, 11,9,16,-2,1,-1,3,3},
                    new[]{0,2,0,0, 11,10,15,0,-3,9,6,20},
                    new[]{0,3,0,-1, 11,11,12,14,5,22,7,29},
                    new[]{0,2,0,0, 11,10,16,15,6,19,8,27},
                    new[]{0,0,0,1, 11,8,16,-2,0,5,5,12}
                }
            };
            const int w=32*7,h=40*3;
            var pixels=new int[w*h];
            Array.Fill(pixels,0x41496e);
            var painter=new BeatingForms(32,40);
            for(int i=0;i<3;i++)
            for(int j=0;j<7;j++)
            {
                var p=j==0 || j==6?idle:blocks[i][j-1];
                painter.Clear();
                painter.SandHunter(8,8,p[0],p[1],p[2],p[3]);
                painter.Telson(p[4]+8,p[5]+8,p[6]+8,p[7]+8,p[8]+8,p[9]+8,p[10]+8,p[11]+8);
                for(int y=0;y<8;y++)Array.Fill(pixels,0x5e6381,(i*40+32+y)*w+j*32+8,16);
                painter.Blit(pixels,w,j*32+16,i*40,0);
            }
            Write(Path.Combine(folder,"sting.ppm"),pixels,w,h);
            const int w2=224,h2=384;
            painter=new BeatingForms(32,48);
            pixels=new int[w2*h2];
            Array.Fill(pixels,0x34375a);
            for(int i=0;i<8;i++)
            for(int j=0;j<7;j++)
            {
                int d=i<4?i:i+1, dx=d%3-1,dy=d/3-1;
                painter.StingAt(dx,dy,j<5?j:j-4,j<5);
                for(int f=0;f<24;f++)Array.Fill(pixels,0x575e7e,(i*48+12+f)*w2+j*32+8,16);
                painter.Blit(pixels,w2,j*32+16,i*48,0);
            }
            Write(Path.Combine(folder,"aim.ppm"),pixels,w2,h2);
        }
    }
}
