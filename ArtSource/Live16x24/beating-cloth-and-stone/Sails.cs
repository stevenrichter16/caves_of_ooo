using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void Stones(int v)
        {
            Clear();
            switch(v)
            {
                case 0:
                    Plane(S,0,21,1,18,8,12,15,10,12,21);
                    Plane(S,16,21,19,8,31,1,30,10,24,16,28,21);
                    break;
                case 1:
                    Plane(S,0,21,3,15,11,10,15,10,14,15,11,18,15,20,11,22);
                    Plane(S,16,20,19,14,22,5,30,1,31,6,29,10,25,13,26,17,31,19,31,21,22,22);
                    break;
                case 2:
                    Plane(S,1,21,1,18,7,9,8,4,15,4,15,7,10,10,7,17,12,21);
                    Plane(S,19,21,24,17,22,10,17,7,18,3,29,5,30,13,31,21);
                    break;
                case 3:
                    Plane(S,0,21,2,14,9,6,10,14,14,10,14,21);
                    Plane(S,16,20,20,14,25,3,28,0,27,12,31,19,30,21);
                    break;
                case 4:
                    Plane(S,0,21,7,14,11,13,15,7,13,18,15,20,9,22);
                    Plane(S,16,21,18,14,26,2,31,1,29,9,24,16,30,11,28,21);
                    break;
                case 5:
                    Plane(S,0,20,2,17,8,14,13,11,15,13,13,17,15,21);
                    Plane(S,16,20,22,14,18,11,17,7,21,3,31,3,29,9,26,12,26,16,31,20,29,22,18,22);
                    break;
            }
        }

        void StoneValue(int v)
        {
            Stones(v);
            for(int i=0;i<Pixels.Length;i++) if(Pixels[i]!=0) Pixels[i]=Basalt;
            if(v==1)
            {
                Plane(Iron,1,20,4,15,14,11,13,15,7,20);
                Plane(Rust,2,18,5,15,14,11,13,13,4,18);
                Line(3,15,11,10,Flame); Row(10,10,5,Rim); Line(4,18,12,14,Flame);
                Plane(Rust,7,20,10,18,14,20,11,21);
                Plane(Iron,17,20,23,6,30,2,29,8,24,12,23,18);
                Plane(Sun,18,17,22,6,30,2,25,9);
                Line(21,12,29,7,Flame);Line(21,12,18,13,Flame);
                Line(23,5,30,1,Rim);
                Plane(Iron,20,21,25,17,30,20,27,21);
                Line(20,20,25,17,Rust);
            }
            if (v==4)
            {
                Plane(Rust,1,20,10,14,14,9,11,18,6,19);
                Plane(Iron,6,20,12,17,13,20,9,21);
                Line(3,18,10,13,Flame);Line(10,13,15,7,Rim);
                Plane(Iron,17,20,19,14,28,3,30,2,28,8,21,18);
                Plane(Rust,18,17,18,15,26,3,30,2,23,12);
                Line(20,11,26,3,Flame);Line(26,2,30,1,Rim);
                Line(19,15,27,9,Flame); Line(18,18,26,12,Rust);
                Plane(Rust,22,20,29,13,27,19,25,20); Line(23,18,30,11,Sun);
            }
            if (v==5)
            {
                Plane(Iron,1,20,4,17,13,12,12,16,8,20);Line(3,17,12,12,Flame);
                Plane(Rust,3,19,5,16,13,12,10,17);
                Line(5,16,12,12,Flame);Line(10,13,13,11,Rim);
                Plane(Iron,18,20,22,15,23,8,29,6,24,12,25,17,29,21);
                Plane(Rust,19,11,18,7,21,4,30,4,28,8,25,10);
                Line(17,7,21,3,Sun); Row(21,3,10,Rim);
                Line(20,11,29,7,Flame); Line(19,18,25,14,Rust);
                Row(18,19,4,Sun);
            }
        }

        static void Splits(string dir)
        {
            const int w=254,h=160;
            var rgb=new int[w*h];Array.Fill(rgb,0xdfa981);
            var f=new BeatingForms(32,24);
            for(int i=0;i<6;i++)
            {
                f.Stones(i);
                f.Blit(rgb,w,23+i*42,1,1);
            }
            for(int j=0;j<3;j++)
            {
                f.StoneValue(j==0?1:j==1?4:5);
                for(int k=0;k<4;k++)
                    f.Blit(rgb,w,33+k*60,29+j*29,(k+1)%4);
            }
            var tile=new BeatingForms();
            for(int k=0;k<4;k++)
            for(int part=0;part<2;part++)
            {
                tile.Fracture(part==1);
                tile.Blit(rgb,w,25+k*60+16*part,121,(k+1)%4);
            }
            Write(Path.Combine(dir,"sails.ppm"),rgb,w,h);
        }
    }
}
