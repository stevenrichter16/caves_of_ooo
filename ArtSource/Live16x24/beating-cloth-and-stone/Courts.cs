using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Plan existing 12 by 7 cell lots at half size. All ink is floor.
        // Keep a broken margin at both openings and room for the small body.
        void CourtShape(int kind)
        {
            const int cut=0x453347, stone=0xcc8d78, sand=0xeeb98d;
            Array.Fill(Pixels,sand);
            void Ribbon(int x,int y,int a,int b,int radius,int ink)
            {
                int n=Math.Max(Math.Abs(a-x),Math.Abs(b-y));
                for(int i=0;i<=n;i++)
                    Rect(x+(a-x)*i/n-radius,y+(b-y)*i/n-radius,1+2*radius,1+2*radius,ink);
            }
            void Arc(int x,int y,int r,int width,int angle,int span)
            {
                for(int a=angle;a<angle+span;a++)
                {
                    double t=a*Math.PI/180;
                    Line(x+(int)(r*Math.Cos(t)),y+(int)(.76*r*Math.Sin(t)),
                        x+(int)((r+width)*Math.Cos(t)),y+(int)(.76*(r+width)*Math.Sin(t)),cut);
                }
            }
            if(kind==0)
            {
                // The end of a cut timber large enough to stand in.
                Plane(stone,1,17,37,6,76,21,91,55,45,80,17,72);
                Arc(41,46,32,6,-89,223);
                Arc(41,46,24,2,-65,197);
                Arc(41,46,18,4,10,170);
                Arc(41,46,37,3,145,103);
                Ribbon(11,34,35,52,1,cut);
                Ribbon(10,30,27,36,1,cut);
            }
            if(kind==1)
            {
                Plane(stone,0,11,71,0,95,36,85,65,2,78);
                // A formal procession angled through the floor.
                for(int i=0;i<5;i++)
                {
                    int x=12+i*16,y=49-i*7;
                    Plane(cut,x-6,y+17,x-6,y-13,x+5,y-18,x+4,y+13);
                    Line(x,y-10,x,y+12,stone);
                }
            }
            if(kind==2)
            {
                Plane(stone,4,80,33,7,94,1,85,56,72,69);
                // A transplant seam, interrupted before it can make an arrow.
                Plane(cut,16,78,26,60,32,33,51,25,68,2,62,25,38,43,33,67);
                Plane(cut,37,47,47,47,71,25,83,21,58,54,33,58);
                Plane(cut,17,76,16,54,20,35,24,58,21,73);
                Plane(cut,44,32,48,8,51,3,49,32);
                Line(20,75,33,55,stone);
                Ribbon(20,48,69,55,1,sand);
            }
            if(kind==3)
            {
                // Missing flags down the wide axis, laid in pairs.
                for(int i=0;i<4;i++)
                for(int j=0;j<5;j++)
                {
                    if(i==0 && j<2 || i==3 && j>2)continue;
                    int x=3+i*24,y=4+j*15;
                    Rect(x,y,22,13,stone);
                    if((i+j)%3==0)Rect(x,y,21,2,cut);
                    else if(j<3)Rect(x+17,y,4,13,cut);
                }
            }
            if(kind==4)
            {
                Plane(stone,10,21,92,0,95,51,18,80,3,69);
                // Two surviving fan corners on the same bias.
                for(int i=0;i<4;i++)
                {
                    Arc(0,0,52+i*6,3,34,84);
                    Arc(99,83,29+i*8,4,205,62);
                }
                Plane(sand,3,79,83,16,55,57);
            }
            if(kind==5)
            {
                Plane(stone,7,3,83,15,73,73,5,82);
                // A deep, paired frame disappearing at opposite corners.
                for(int j=0;j<3;j++)
                {
                    int d=7+5*j;
                    Rect(d,d,43-4*j,3,cut); Rect(d,d,2,51-12*j,cut);
                    Rect(94-d,39+j*8,2,44-d-8*j,cut);
                    Rect(41+d,82-d,54-2*d,3,cut);
                }
            }
            Plane(sand,0,16,48,10,9,21,0,21);
            Plane(sand,96,48,54,63,96,55);
            Plane(sand,0,68,41,53,8,67,0,70);
            Rect(46,38,5,10,0x261e31);
            Rect(47,39,3,4,0xffc24d);
        }

        static void StudyCourts(string folder)
        {
            var board=new int[308*184];Array.Fill(board,0x302333);
            var painter=new BeatingForms(96,84);
            for(int i=0;i<6;i++)
            {
                painter.CourtShape(i);
                painter.Blit(board,308,52+i%3*100,4+i/3*90,0);
            }
            Write(Path.Combine(folder,"courts.ppm"),board,308,184);
            const int w=192,h=168;
            var proof=new BeatingForms(15*16,8*24);
            board=new int[(w*3+20)*(h*2+15)];
            Array.Fill(board,0x392639);
            for(int i=0;i<6;i++)
            {
                proof.Court(w,h,i%3,98871u+(uint)i*192837u,i>=3);
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int q=proof.Pixels[y*proof.width+x],a=q>>24;
                    int Tone(int v,int b)=>Math.Min(255,b*(128*31+((v&255)-128)*a)/(128*31));
                    int color=Tone(q>>16,198)<<16 | Tone(q>>8,143)<<8 | Tone(q,117);
                    if(i>=3) color=proof.ConvertTone(color,3);
                    board[(5+i/3*(h+5)+y)*(w*3+20)+5+i%3*(w+5)+x]=color;
                }
            }
            Write(Path.Combine(folder,"lots.ppm"),board,w*3+20,h*2+15);
        }
    }
}
