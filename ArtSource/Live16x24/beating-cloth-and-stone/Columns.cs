using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void WholeStudy(int n)
        {
            switch(n)
            {
                case 0: // tall square beam and small top
                    Rect(3,1,10,20,S);Rect(1,0,14,3,S);Rect(2,19,12,3,S);
                    break;
                case 1: // fan of overlapping stone leaves
                    Plane(S,0,2,5,4,7,0,9,0,11,4,15,2,14,7,11,9,10,16,13,20,12,21,2,21,5,16,4,9,1,7);
                    break;
                case 2: // two bundled poles
                    Rect(2,2,4,18,S);Rect(9,2,5,18,S);
                    Rect(1,1,14,4,S);Rect(0,19,16,3,S);Row(5,12,6,S);
                    break;
                case 3: // slab and stepped corbels
                    Rect(4,3,8,16,S);Rect(0,0,16,4,S);
                    Rect(2,4,12,3,S);Rect(2,16,12,3,S);Rect(0,19,16,3,S);
                    break;
                case 4: // slender waist, solid splayed foot
                    Rect(4,0,8,4,S);Rect(2,4,12,2,S);
                    Plane(S,3,5,12,5,9,11,14,20,12,21,3,21,1,20,6,10);
                    break;
                case 5: // curled volutes and double fillet
                    Rect(1,0,14,2,S);Rect(5,2,6,17,S);
                    Rect(0,2,5,5,S);Rect(11,2,5,5,S);Rect(4,8,8,1,S);
                    Rect(4,16,8,1,S);Rect(2,18,12,4,S);
                    break;
            }
        }
        void FractureStudy(int n)
        {
            switch(n)
            {
                case 0:
                    Plane(S,4,18,4,6,7,8,10,12,11,12,11,18);
                    Rect(2,17,12,5,S);Row(0,20,4,S); break;
                case 1:
                    Plane(S,3,20,3,13,6,10,11,13,11,17,14,19,14,21,2,21);
                    Rect(0,18,3,2,S);Row(11,14,5,S); break;
                case 2:
                    Plane(S,1,15,4,11,8,15,11,14,10,20,2,21);
                    Plane(S,10,19,13,16,15,17,14,21,10,21);break;
                case 3:
                    Rect(4,16,10,6,S); Rect(6,11,7,7,S);
                    Plane(S,0,15,1,12,6,15,4,19,1,21); break;
                case 4:
                    Plane(S,0,14,2,10,10,13,15,16,13,21,10,21);
                    Rect(1,18,6,3,S);break;
                case 5:
                    Plane(S,4,14,4,9,7,13,9,9,12,6,12,17,14,19,13,21,3,21);
                    Rect(1,18,4,3,S);break;
            }
        }

        void StoneStudy(int n)
        {
            switch(n)
            {
                case 0: Rect(4,17,7,4,S); Rect(8,15,6,3,S); Row(2,20,4,S);break;
                case 1: Plane(S,1,19,4,15,8,19,12,16,15,20,11,21,9,21);break;
                case 2: Rect(1,14,3,3,S); Rect(6,15,8,4,S); Rect(3,19,6,3,S);break;
                case 3: Plane(S,1,17,5,13,6,15,5,18,10,16,12,20,4,21);
                    Rect(13,16,3,3,S);break;
                case 4: Rect(0,19,6,2,S);Rect(6,17,5,3,S);Rect(12,15,3,2,S);
                    Row(6,21,7,S);break;
                case 5: Plane(S,0,17,6,15,13,18,14,21,7,20,0,19);
                    Rect(11,14,3,2,S);break;
            }
        }
        static void StudyColumns(string dir)
        {
            const int w=156,h=88;
            var board=new int[w*h];
            Array.Fill(board,0xdfb185);
            var p=new BeatingForms();
            for(int n=0;n<6;n++)
            {
                p.Clear();p.WholeStudy(n);
                p.Blit(board,w,13+26*n,5,1);
                p.Clear();p.FractureStudy(n);
                p.Blit(board,w,13+26*n,34,1);
                p.Clear();p.StoneStudy(n);
                p.Blit(board,w,13+26*n,55,1);
            }
            Write(Path.Combine(dir,"orders.ppm"),board,w,h);
        }
    }
}
