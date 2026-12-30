using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int CoalStudy=0x482234, Cinder=0xaa292b, SparkGold=0xffb020, HeatStudy=0xfffa9f;
        void HeatShape(int n,int v=0)
        {
            Clear();
            int w=v%4;
            switch(n)
            {
                case 0:
                    // Tongues share a bed but lose contact near the tip.
                    Plane(Cinder,1,17,2,13,4,12,4,8,6,13,8,10,8,4,11,7,10,13,14,10,12,17,8,20,3,19);
                    Plane(SparkGold,2,17,4,13,5,15,8,12,10,8,9,16,12,14,10,18,4,19);
                    Plane(HeatStudy,4,17,5,16,7,16,8,13,9,17,7,18);
                    break;
                case 1:
                    Plane(Cinder,1,19,1,14,5,11,4,8,8,6,12,10,14,16,11,20);
                    Plane(0,4,17,5,15,9,10,11,14,9,17);
                    break;
                case 2:
                    Plane(Cinder,2,18,4,11,8,1,10,10,14,19,9,20);
                    break;
                case 3:
                    int curl=v<6 ? v/2 : (11-v)/2;
                    Plane(Cinder,1,16,3,15,5-curl,10+curl,6,13,9,9-curl,12+curl,8-curl,10,14,14,12,13,17,10,18,5,19);
                    Plane(SparkGold,2,17,4,15,5,13,6,15,10,11-curl,9,16,12,14,9,18,4,18);
                    Plane(HeatStudy,4,17,6,16,8,13,8,16,10,17,6,18);
                    break;
                case 4:
                    int whip=(v/2)%3;
                    Plane(Cinder,1,16,4,12,7,10,6,7,10-whip,3,9,8,12,12,10,15,14,14,11,19,3,19);
                    Plane(SparkGold,3,16,7,12,9,7,10,12,8,15,8,18,4,18);
                    Plane(HeatStudy,4,17,6,14,8,13,7,16,9,18);
                    break;
                case 5:
                    Plane(Cinder,2,20,2,13,4,12,4,4,6,12,8,9,8,16,10,6,12,9,13,19);
                    break;
            }
            if(v>0 && n==0)
            {
                int h=3+w+v/4;
                Line(8,7,8+w/2,h,Cinder);
                Line(9,7,9,12-w,SparkGold);
                Line(7,16,8,14-w,HeatStudy);
                P(11-w,2+w,Cinder);
            }
            Row(3,20,10,CoalStudy); Row(5,19,7,Cinder);
            Line(2,16,5,20,CoalStudy); Line(13,17,10,20,CoalStudy);
        }

        static void Kindling(string folder)
        {
            const int w=224,h=67;
            var pix=new int[w*h]; Array.Fill(pix,0xe0a571);
            var f=new BeatingForms();
            for(int n=0;n<6;n++)
            {
                f.HeatShape(n);
                f.Blit(pix,w,n*36+20,3,1);
            }
            int[] choices={0,3,4};
            int[] modes={1,2,0,3};
            for(int j=0;j<3;j++)
            for(int i=0;i<4;i++)
            {
                f.HeatShape(choices[j]);
                f.Blit(pix,w,14+72*j+16*i,33,modes[i]);
            }
            Write(Path.Combine(folder,"kindling.ppm"),pix,w,h);
            var frames=new int[240*84]; Array.Fill(frames,0x8c5146);
            for(int j=0;j<3;j++)
            for(int i=0;i<12;i++)
            {
                f.HeatShape(choices[j],i);
                f.Blit(frames,240,10+i*20,1+j*28,0);
            }
            Write(Path.Combine(folder,"tinder.ppm"),frames,240,84);
            int cols=20*FirePoses;
            var board=new int[cols*168];
            for(int j=0;j<6;j++)
            {
                for(int y=0;y<28;y++) Array.Fill(board,j==5 ? 0x553841 : 0xd09769,(28*j+y)*cols,cols);
                for(int pose=0;pose<FirePoses;pose++)
                {
                    f.BrushFire(j<3 ? 3 : (j==5 ? 0 : 5-j),pose,j==0 ? 0 : j==2 ? -1 : 1);
                    f.Blit(board,cols,10+pose*20,1+j*28,0);
                }
            }
            Write(Path.Combine(folder,"coals.ppm"),board,cols,168);
        }
    }
}
