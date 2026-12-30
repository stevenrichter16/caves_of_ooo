using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        static void StudyBlades(string folder)
        {
            // lean, compression, stance, elbow, fist, point.
            int[][][] performances={
                new[]{
                    new[]{-1,2,0,6,13,9,14,16,10},
                    new[]{1,1,0,11,14,13,13,20,10},
                    new[]{3,2,1,13,14,15,13,22,12},
                    new[]{1,3,1,11,16,13,15,20,15},
                    new[]{0,1,0,9,14,12,13,17,7}
                },
                new[]{
                    new[]{-1,0,0,12,8,10,5,3,-1},
                    new[]{0,0,0,12,8,13,6,17,0},
                    new[]{2,2,2,13,14,15,12,22,10},
                    new[]{3,4,2,12,16,14,18,21,21},
                    new[]{1,2,0,12,14,13,15,20,13}
                },
                new[]{
                    new[]{-1,3,1,7,16,10,17,15,22},
                    new[]{1,3,1,10,17,12,16,20,17},
                    new[]{3,2,1,12,15,15,14,21,10},
                    new[]{1,0,1,12,11,14,8,17,1},
                    new[]{0,0,0,11,12,13,10,15,3}
                }
            };
            const int w=224,h=102;
            var pixels=new int[w*h];
            Array.Fill(pixels,0xd2a37a);
            var painter=new BeatingForms(32,32);
            for(int i=0;i<3;i++)
            for(int j=0;j<7;j++)
            {
                painter.Clear();
                if(j==0 || j==6)painter.GateKeeper(5,5,true);
                else
                {
                    var m=performances[i][j-1];
                    painter.ReadyBones(5,5,m[0],m[1],m[2],m[3],m[4],m[5],m[6],m[7],m[8],true,i==1&&j==1);
                }
                painter.Blit(pixels,w,j*32+16,i*34,0);
            }
            Write(Path.Combine(folder,"sabre.ppm"),pixels,w,h);
            const int cw=240,ch=360;
            pixels=new int[cw*ch];
            painter=new BeatingForms(48,72);
            Array.Fill(pixels,0xf2d6b1);
            for(int r=0;r<5;r++)
            for(int k=0;k<5;k++)
            {
                int dx=r==0?1:r<=2?0:r==3?1:-1;
                int dy=r==0?0:r==1 || r==3?-1:1;
                painter.CutAt(dx,dy,k,true);
                for(int i=0;i<24;i++)
                {
                    Array.Fill(pixels,0xd7ad85,(r*72+24+i)*cw+k*48+16,16);
                    Array.Fill(pixels,0xbf9873,(r*72+24+24*dy+i)*cw+k*48+16+dx*16,16);
                }
                painter.Blit(pixels,cw,k*48+24,r*72,0);
            }
            Write(Path.Combine(folder,"answer.ppm"),pixels,cw,ch);
        }
    }
}
