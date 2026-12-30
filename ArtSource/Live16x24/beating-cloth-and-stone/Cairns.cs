using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void Stack(int k)
        {
            Clear();
            switch(k)
            {
                case 0: // Shale, wide alternating little cantilevers
                    Plane(S,0,21,1,16,4,15,3,12,10,10,12,13,8,16,14,16,15,21);
                    Plane(S,3,10,3,7,11,5,12,9,15,11,13,15,9,12);
                    break;
                case 1: // High and narrow, flutter behind, shows a spout
                    Plane(S,1,21,4,15,3,10,6,7,5,3,10,1,11,10,9,14,14,18,15,21);
                    Rect(9,5,6,4,S);
                    break;
                case 2: // Crouched weight, fray in front
                    Plane(S,0,20,1,17,5,15,3,12,6,10,11,9,14,13,12,15,15,19,14,22,4,22);
                    Plane(S,5,10,7,6,11,5,11,10);
                    break;
                case 3: // A standing slab braced at the foot
                    Plane(S,1,20,3,17,5,15,6,3,8,2,12,7,10,16,15,18,15,21,1,21);
                    Plane(S,0,17,3,11,5,11,6,18);
                    break;
                case 4: // A heart tucked into a fork
                    Plane(S,1,21,0,14,4,10,11,12,14,10,15,15,11,16,15,21);
                    Plane(S,3,11,2,8,6,8,7,4,10,3,12,5,11,10,6,14);
                    break;
                case 5: // Capstone, broken left lobe, secondary small stack
                    Plane(S,0,21,1,15,3,14,2,11,3,8,6,7,4,5,7,3,12,3,12,6,9,9,10,13,8,17,13,16,15,20,14,22);
                    Rect(12,13,3,3,S);
                    break;
            }
        }

        void TryStack(int k)
        {
            Clear();
            if (k==0) { WayCairn(0); return; }
            if (k==1)
            {
                FloatStone(0,17,15,false);FloatStone(2,13,13,true);
                FloatStone(4,10,14,false);
                Plane(Navy,4,9,10,10,8,17,6,16,3,17,4,14);
                Row(4,11,5,Iris); Rect(4,12,2,3,Patch);Line(5,14,8,12,Stitch);
                FloatStone(6,6,11,true);
            }
            else
            {
                FloatStone(0,17,15,false);FloatStone(1,14,10,false);
                FloatStone(2,10,11,true);FloatStone(1,7,12,false);
                Plane(Basalt,11,8,13,6,15,9,15,15,13,12,12,13);
                Line(12,8,14,10,Flame);Line(13,10,14,12,Sun);
                Row(4,7,8,Prune);Row(4,8,9,Iris);
                FloatStone(5,3,12,true);FloatStone(10,14,15,false);
            }
        }

        static void StudyCairns(string folder)
        {
            const int w=160,h=136;
            var pixels=new int[w*h];Array.Fill(pixels,0xe4ae85);
            var tile=new BeatingForms();
            for(int x=0;x<6;x++)
            {
                tile.Stack(x);
                tile.Blit(pixels,w,16+x*25,2,1);
            }
            for(int y=0;y<3;y++)
            for(int x=0;x<4;x++)
            {
                tile.TryStack(y);
                tile.Blit(pixels,w,21+x*38,30+y*26,x==0?1:x==1?2:x==2?3:0);
            }
            for (int i=0;i<4;i++)
            {
                tile.WayCairn(i);
                tile.Blit(pixels,w,21+i*38,108,0);
            }
            Write(Path.Combine(folder,"cairns.ppm"),pixels,w,h);

            const int bw=12*22,bh=4*56;
            pixels=new int[bw*bh];
            Array.Fill(pixels,0xdb9a71);
            for(int r=0;r<4;r++)
            for(int x=0;x<12;x++)
            {
                if(x<8)tile.Ventifact(x);
                else tile.WayCairn(x-8);
                tile.Blit(pixels,bw,11+x*22,r*56+2,(r+1)%4);
                tile.Tuft(x);
                tile.Blit(pixels,bw,11+x*22,r*56+30,(r+1)%4);
            }
            Write(Path.Combine(folder,"barrens.ppm"),pixels,bw,bh);
        }
    }
}
