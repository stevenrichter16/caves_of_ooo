using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Here the negative space belongs to the stream of sand drawn
        // within a fixed test bank. The square lip never changes elevation.
        void CutPaper(int trial)
        {
            switch(trial)
            {
                case 0: // two knives
                    Plane(S,2,43,14,39,51,27,87,17,141,12,162,16,101,20,52,31,21,42);
                    Plane(S,53,47,88,32,137,21,167,18,150,24,113,30,87,38);
                    break;
                case 1: // one rolled wave with a return at the heel
                    Plane(S,0,17,18,23,45,34,72,36,119,22,173,4,158,15,109,34,85,43,66,46,47,42,19,26);
                    Plane(S,34,47,57,50,83,47,61,52);
                    break;
                case 2: // three overlapping crescents
                    Plane(S,0,34,37,21,63,19,89,24,118,35,82,28,44,28,10,33);
                    Plane(S,32,46,58,31,83,30,105,34,145,32,123,39,91,37,68,37);
                    Plane(S,104,32,129,14,151,10,174,11,136,19);
                    break;
                case 3: // a curl in the lee
                    Plane(S,1,47,3,38,19,25,53,24,89,32,144,28,173,15,151,31,112,40,67,39,38,30,21,30);
                    Plane(S,66,25,100,21,127,12,101,28);
                    break;
                case 4: // two shoulders pushing through
                    Plane(S,3,54,8,41,19,26,41,20,68,26,101,45,70,35,40,30,26,31);
                    Plane(S,68,26,94,15,132,10,153,14,174,23,137,17,105,21);
                    break;
                default: // long interrupted S
                    Plane(S,0,14,20,15,45,20,65,33,71,42,47,30,27,19);
                    Plane(S,54,23,91,33,120,29,151,12,175,7,146,20,125,39,103,45,82,41);
                    break;
            }
        }

        static void StudyCrests(string folder)
        {
            const int w=184,h=64;
            int[] sheet=new int[w*h*6];
            Array.Fill(sheet,0xe9ac75);
            for(int n=0;n<6;n++)
            {
                var f=new BeatingForms(176,62);
                f.CutPaper(n);
                f.Rect(0,59,176,2,S);
                for(int j=0;j<62;j++)
                for(int i=0;i<176;i++)
                    if(f.Pixels[j*176+i]!=0)sheet[(n/2*h+j+1)*w*2+n%2*w+i+4]=S;
            }
            Write(Path.Combine(folder,"rakes.ppm"),sheet,2*w,3*h);
            // An identical, uncropped 16x4 footprint. Sun, folded shadow
            // and toe beneath the same one-block cut for all constructions.
            const int span=16*16, depth=24*4;
            int[] trials=new int[span*2*depth*3];
            for(int trial=0;trial<3;trial++)
            for(int x=0;x<span;x++)
            {
                var column=new SandFold(x,0,span-1,0,depth-11,trial,1);
                for(int y=0;y<depth;y++)
                {
                    int index=(trial*depth+y)*2*span+x;
                    int c=column.InkAt(y,out var weight);
                    if(y>=depth-13)c=y<depth-11?0xffdfa4:y<depth-4?0xc26e51:0xad544d;
                    int value=(c>>8)&255;
                    trials[index]=value>190?0xffe3af:value<142?0xb46654:0xe1a36a;
                    trials[index+span]=c;
                }
            }
            Write(Path.Combine(folder,"swell.ppm"),trials,span*2,depth*3);
        }
    }
}
