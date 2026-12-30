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

        void RoundStack(int v)
        {
            Clear();
            // A rough triangular stack. A narrow strip of faded madder is
            // pinned under the cap, folded across one stone by the wind.
            int side=v==1?1:0;
            FloatStone(0,17,15,false);
            FloatStone(3-side,13,11+side,true);
            FloatStone(2-side,9,13-side,false);
            Row(2-side,11,5,0xcd885f);
            Row(4-side,12,4,0xa16152);
            P(2-side,12,Basalt);

            const int cloth=0xc44a44, edge=0xfe8c59, fold=0x862c45;
            int tip=v==2 ? 13 : v==3 ? 11 : 14;
            Plane(Prune,6,9,11,8,tip,10,tip+1,15,13,14,12,16,10,12,6,10);
            Plane(fold,7,10,11,8,tip-1,11,tip,13,12,14,10,11);
            Line(7,9,11,9,cloth);
            Line(11,9,tip-1,12,cloth);
            Line(10,9,tip-2,12,edge);
            P(tip,13,edge);
            if (v==2) P(13,15,cloth);
            if (v==3) Row(12,15,3,Rust);
            int x=5-side;
            FloatStone(x,5,11+side,true);
            P(x,8,0);
            P(4,17,Basalt);
            Row(5,15,5,0xc08266);
            P(4,16,0xb4755a);
            Line(3,19,6,18,0xaa6959);
            Row(11,20,2,0x64374b);
            P(x+1,6,Basalt);
            P(x+2,5,0xffdc8e);
            Row(2,20,3,0x60384a);
            Row(1+side,21,3,Basalt);
            P(9,20,Basalt);P(14,20,Iron);
        }

        void SquareStack(int v)
        {
            Clear();
            // Flat chipped slabs trap a length of worn cloth. Keep the
            // weight over the foot and break up the rounded contours.
            bool low=v==1, split=v==3;
            int top=low?9:v==0?7:6;
            int left=v==2?2:v==3?5:4;
            int right=v==2?11:13;

            const int shade=0x69414a, mid=0x9c6051, crust=0xc8835e,
                pale=0xe9aa72, lip=0xffd58e;
            Plane(Basalt,0,20,0,18,3,16,12,16,15,19,14,21,2,21);
            Plane(mid,1,20,2,18,5,17,12,17,14,20);
            Row(2,18,6,crust); Row(4,17,8,pale);
            Row(9,20,5,shade); P(14,18,shade);
            int bed=low?14:13;
            Plane(Basalt,2,16,3,bed,10,bed-1,13,bed,13,16,11,17);
            Row(3,bed+1,9,crust); Row(3,bed,7,pale);
            Row(8,bed+1,5,mid); Row(10,bed+2,3,shade);
            if(split)
            {
                Line(6,17,8,21,Basalt);
                Line(5,18,6,19,pale);
                P(4,14,lip);
            }
            if(!low)
            {
                int a=v==0 ? 2:3;
                Plane(Basalt,a,12,a+2,top+3,12,top+3,13,13,4,13);
                Row(a+1,11,9,mid);
                Row(a+2,10,7,crust);
                Row(a+1,11,4,pale);
                Row(a+1,12,6,crust);
            }

            // The two frayed ends hang vertically under the stone.
            int tie=v==2 ? 4:9;
            int foot=low?17:15;
            Rect(tie-1,top+2,5,foot-top-2,Basalt);
            Rect(tie,top+3,3,foot-top-3,0x922f42);
            Rect(tie,top+3,2,foot-top-3,0xdd4f3c);
            Row(tie,top+3,3,0xff8d5f);
            P(tie,foot,0xb4413e);P(tie+2,foot-1,Basalt);
            P(tie+2,foot,0x922f42);
            Plane(Basalt,left-1,top+2,left+1,top-1,right-2,top-1,right,top+1,right-1,top+2);
            Row(left+1,top-1,right-left-2,pale);
            Row(left,top,right-left,crust);
            Row(left,top+1,right-left,mid);
            Row(left+1,top-1,3,lip);
            Row(left,top,3,pale);
            if(v==2 || low)
            {
                Row(left+3,top-2,3,pale);
                P(right-1,top+1,shade);
            }
            P(left,top+2,shade);
            Row(1,21,4,Basalt); P(12,21,Iron);
        }

        void TryStack(int k)
        {
            Clear();
            if (k==0) { RoundStack(0); return; }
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
                tile.RoundStack(i);
                tile.Blit(pixels,w,21+i*38,108,0);
            }
            Write(Path.Combine(folder,"cairns.ppm"),pixels,w,h);

            const int mw=22*12,mh=106;
            pixels=new int[mw*mh];Array.Fill(pixels,0xe4ae85);
            for(int y=0;y<4;y++)
            for(int x=0;x<12;x++)
            {
                if(x<4) tile.RoundStack(x);
                else if(x<8) tile.SquareStack(x%4);
                else tile.WayCairn(x%4);
                tile.Blit(pixels,mw,11+x*22,2+y*26,(y+1)%4);
            }
            Write(Path.Combine(folder,"markers.ppm"),pixels,mw,mh);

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
