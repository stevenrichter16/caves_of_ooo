using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void MasonryStudy(int choice)
        {
            Clear();
            // A single block of height. Explore the survival of the
            // coating on a short return, a gap and a cropped end.
            switch (choice)
            {
                case 0: // tall returns, wide level coping
                    Rect(3,3,16,60,S);Rect(13,42,39,21,S);Rect(68,42,25,21,S);
                    break;
                case 1: // stone piers, low faces
                    Rect(4,6,14,57,S);Rect(18,47,33,16,S);Rect(69,47,24,16,S);
                    Rect(2,4,18,21,S);Rect(35,41,17,22,S);Rect(68,41,17,22,S);
                    break;
                case 2: // wind-battered cap
                    Plane(S,3,6,9,5,12,9,17,6,18,44,27,45,29,42,43,42,47,48,52,48,52,63,3,63);
                    Plane(S,69,63,69,49,77,44,80,46,86,42,92,43,92,63);
                    break;
                case 3: // terraced parapet
                    Rect(3,5,16,58,S);Rect(15,42,20,21,S);Rect(34,45,14,18,S);Rect(48,51,4,12,S);
                    Rect(69,44,24,19,S);Rect(76,41,17,15,S);
                    break;
                case 4: // broad base, narrow high course
                    Rect(4,8,14,54,S);Rect(3,47,49,16,S);Rect(69,47,24,16,S);
                    Rect(7,3,9,43,S);Rect(10,42,39,11,S);Rect(72,42,19,12,S);
                    break;
                case 5: // stone soles standing clear of slumped joints
                    Rect(4,4,15,56,S);Rect(3,43,49,17,S);Rect(69,43,24,17,S);
                    Rect(4,59,14,5,S);Rect(23,59,13,4,S);Rect(40,59,10,4,S);Rect(71,59,21,4,S);
                    break;
            }
        }

        void MasonryProof(int n)
        {
            MasonryStudy(n);
            int[] shape=(int[])Pixels.Clone();
            int l=n==4?7:4;
            int r=n==4?15:18;
            int top=n==4?6:5;
            int band=n==4?4:7;
            Rect(l,top,r-l,45,Ochre);
            Row(l,top,r-l,Cream);
            Line(l,top,l,48,Cream);
            for(int j=top+6;j<43;j+=n==0?17:12)
            {
                Row(l,j,r-l,Fired);
                Row(l,j+1,r-l, Cream);
                if(n==4)Row(3,j,4,CourseShadow);
            }
            for(int x=5;x<93;x++)
            {
                int y=n==2?x<20?43:42+(x/4)%6:43;
                for(int j=0;j<band;j++) P(x,y+j,j==0 || j==band-2?Cream:Ochre);
                for(int j=0;j<18;j++)
                {
                    int block=n==2?5:6;
                    int depth=j/block;
                    int seam=(x+12+depth*8)%(n==4?19:24);
                    int c=j%block==0?Joint:seam==1?CourseShadow:depth==0?Baked:Fired;
                    if(j%block==1 && seam>0 && seam<8)c=Ochre;
                    if(seam==0)c=CourseShadow;
                    P(x,y+band+j,c);
                }
            }
            if(n==0)
            {
                Row(21,44,9,Cream);Row(24,48,3,Fired);
                Line(31,43,30,49,CourseShadow);
                Row(7,53,14,GlassBed);Row(9,53,4,GlazeEdge);
            }
            if(n==4)
            {
                Rect(37,50,14,10,Baked);Rect(72,50,6,9,Baked);
                Row(37,49,13,Cream);Row(73,49,6,Cream);Rect(39,51,2,9,Ochre);
            }
            for(int i=0;i<Pixels.Length;i++)if(shape[i]==0)Pixels[i]=0;
        }
        static void StudyWalls(string folder)
        {
            const int w=300,h=210;
            var page=new int[w*h];
            Array.Fill(page,0xe3a77c);
            var p=new BeatingForms(96,68);
            for(int n=0;n<6;n++)
            {
                p.MasonryStudy(n);p.Blit(page,w,50+n%3*100,1+n/3*70,1);
            }
            for(int i=0;i<3;i++)
            {
                p.MasonryProof(i*2);p.Blit(page,w,50+i*100,140,0);
            }
            Write(Path.Combine(folder,"returns.ppm"),page,w,h);
        }
    }
}
