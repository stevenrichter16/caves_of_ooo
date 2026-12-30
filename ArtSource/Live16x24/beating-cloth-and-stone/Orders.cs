using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Line up three plausible orders in the same light before
        // drawing the stones that appear on the ground.
        void Order(int row,int col)
        {
            Clear();
            if(row==0)
            {
                WholeStudy(col==0?1:col==1?3:5);
                Rect(6,5,4,11,Rust);Rect(6,6,1,10,Flax);
                if(col==0)
                {
                    Plane(Sun,1,3,4,5,6,8,3,7);
                    Plane(Flax,7,1,9,2,8,8,6,5);
                    Plane(Rust,11,6,14,4,13,7,9,8);
                    Row(5,9,6,S);Row(5,10,5,Flax);
                    Rect(4,18,7,3,Rust);Row(5,17,4,Flax);
                }
                else
                {
                    Row(2,1,12,Flax);Row(2,2,11,Rust);
                    Row(5,4,5,Flax);Row(5,5,6,Rust);
                    Row(4,17,7,Flax);Rect(3,19,9,2,Rust);
                    if(col==2)
                    {
                        Rect(1,3,3,3,Rust);Rect(12,3,3,3,Rust);
                        Row(2,3,2,Flax);Row(12,3,2,Flax);
                        P(2,4,S);P(13,4,S);
                        Row(5,8,6,Flax);
                    }
                    else
                    {
                        Rect(5,8,3,7,Rust);Rect(6,8,1,7,Flax);
                        Row(2,20,8,Flax);
                    }
                }
            }
            else if(row==1)
            {
                FractureStudy(col==0?0:col==1?2:4);
                if(col==0)
                {
                    Rect(5,12,5,5,Rust);
                    Line(4,7,10,12,Flax);Line(5,10,5,16,Flax);
                    Row(3,18,10,Flax);Row(4,19,8,Rust);
                }
                else if(col==1)
                {
                    Rect(2,15,7,4,Rust);Line(2,14,4,12,Flax);
                    Line(5,13,7,15,Flax);Row(2,17,8,Flax);
                    Row(11,19,4,Rust);Row(12,18,2,Flax);
                }
                else
                {
                    Plane(Rust,1,14,3,11,13,16,12,19);
                    Line(3,11,13,16,Flax);Line(10,16,9,18,S);
                    Row(2,19,4,Flax);
                }
            }
            else
            {
                StoneStudy(col==0?0:col==1?3:5);
                if(col==0)
                {
                    Row(5,18,5,Rust);Row(5,17,5,Flax);
                    Row(10,16,3,Rust);P(9,15,Flax);
                }
                else if(col==1)
                {
                    Line(3,16,5,14,Flax);Row(4,19,7,Rust);
                    Row(7,17,3,Flax);Row(13,17,2,Rust);
                }
                else
                {
                    Row(1,17,7,Rust);Row(4,16,5,Flax);Row(6,18,7,Flax);
                    Row(10,19,3,Rust);P(12,14,Flax);
                }
            }
        }
        static void StudyOrders(string dir)
        {
            const int w=240,h=86;
            var board=new int[w*h];
            Array.Fill(board,0xd8a176);
            var p=new BeatingForms();
            for(int n=0;n<3;n++)
            for(int m=0;m<3;m++)
            {
                p.Order(n,m);
                for(int c=0;c<3;c++)
                    p.Blit(board,w,15+c*80+m*24,3+n*29,c==0?1:c==1?2:3);
            }
            Write(Path.Combine(dir,"threeorders.ppm"),board,w,h);
            const int columns=340;
            board=new int[columns*117];
            for(int line=0;line<4;line++)
            {
                Array.Fill(board,line<2?0xd59273:line==2?0xa7a7a7:0xedb286,
                    line*29*columns,(line==3?30:29)*columns);
                for(int i=0;i<13;i++)
                {
                    if(i==0)p.Capital();
                    else if(i<9)p.Fragment(i-1);
                    else p.Spalls(i-9);
                    p.Blit(board,columns,14+i*24+(i>=1?10:0)+(i>=9?14:0),3+line*29,line==3?0:line+1);
                }
            }
            Write(Path.Combine(dir,"fallen.ppm"),board,columns,117);
        }
    }
}
