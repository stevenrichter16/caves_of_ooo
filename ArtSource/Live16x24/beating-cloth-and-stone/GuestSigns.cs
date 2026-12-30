using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void CampSign(int role,int i,bool develop)
        {
            Clear();
            const int m=0x856261,l=0xffedbd;
            if(role==0)
            {
                // The flag, support and binding must fit one disclosed
                // cell, even if the well and first peg have vanished.
                int pole=i==1?7:i==4?10:2;
                Rect(pole-1,1,3,22,S);
                switch(i)
                {
                    case 0: Plane(S,3,4,13,2,13,14,4,15);break;
                    case 1: Row(0,4,16,S);Plane(S,1,5,14,5,10,14,7,17,3,14);break;
                    case 2: Plane(S,2,3,15,5,11,8,14,12,4,14);Rect(4,12,2,6,S);break;
                    case 3: Line(0,5,15,2,S);Plane(S,3,5,14,2,12,10,9,16,4,11);break;
                    case 4: Plane(S,0,6,10,3,10,14,1,15,4,11);Line(11,4,14,16,S);break;
                    case 5: Plane(S,4,5,15,4,12,9,4,8);Plane(S,4,10,11,9,14,16,6,14);break;
                }
                if(!develop)return;
                Rect(pole,2,1,20,m);Row(pole-1,3,3,l);Row(pole-1,15,3,l);
                Line(4,5,12,i==2?6:4,m);Rect(5,7,4,4,Fold);
                for(int u=5;u<13;u+=3)P(u,i==3?8:10,l);
                P(pole,2,l);
            }
            else if(role==1)
            {
                // Weight, jacket and arm position change together.
                int x=i==2?6:i==4?8:7;
                Rect(x-3,2,8,9,S);Row(x-2,1,6,S);
                switch(i)
                {
                    case 0: Rect(3,9,10,10,S);Rect(2,10,2,6,S);Rect(12,10,2,6,S);break;
                    case 1: Plane(S,3,9,12,9,15,20,0,19);Row(1,4,14,S);break;
                    case 2: Plane(S,2,8,9,7,15,12,15,15,10,16,10,19,2,21,4,14);break;
                    case 3: Plane(S,2,10,11,8,13,13,10,20,3,20,4,16,1,15);Rect(12,11,4,3,S);break;
                    case 4: Rect(4,9,8,11,S);Plane(S,0,12,7,10,11,13,7,17,1,15);Line(12,9,14,19,S);break;
                    case 5: Plane(S,1,5,7,1,14,5,10,10,14,17,10,19,4,19,1,14,5,10);break;
                }
                Rect(4,17,3,6,S);Rect(9,17,3,6,S);Row(9,22,4,S);
                if(!develop)return;
                Row(x-3,4,8,l);Rect(x-2,5,6,4,m);P(x-1,6,l);P(x+2,6,l);
                Plane(m,5,10,10,10,10,17,4,18);
                Line(4,10,10,15,l);Row(3,18,8,l);
                if(i!=0)Row(10,12,5,l);
            }
            else
            {
                int top=i==4?13:11;
                Plane(S,1,top+1,5,top-1,11,top-1,14,top+1,14,19,11,21,4,21,1,19);
                switch(i)
                {
                    case 0: Rect(2,5,2,10,S);Rect(12,5,2,10,S);Rect(1,4,14,2,S);break;
                    case 1: Rect(10,2,3,11,S);Rect(3,3,11,2,S);Rect(5,4,1,9,S);break;
                    case 2: Rect(0,7,3,10,S);Line(2,7,12,5,S);Rect(5,6,2,11,S);break;
                    case 3: Rect(2,9,3,10,S);Rect(12,8,2,9,S);Line(2,11,9,5,S);Line(9,5,13,9,S);break;
                    case 4: Plane(S,2,9,6,2,11,2,14,6,14,11,10,13,6,13);Rect(2,8,2,10,S);Rect(12,7,2,9,S);break;
                    case 5: Rect(0,13,4,6,S);Rect(11,14,5,6,S);break;
                }
                if(!develop)return;
                Plane(m,2,top+2,5,top,11,top,13,top+2,13,18,11,20,5,20,2,18);
                Row(3,top+2,10,S);Row(5,top+1,6,S);Row(4,top+3,9,S);
                Row(5,top+4,7,l);Row(3,top+3,1,l);
                if(i<3){Rect(7,4,1,10,m);Row(4,4,5,l);}
                if(i==4){Rect(6,4,4,6,m);Row(6,5,4,l);Row(5,8,7,l);}
            }
        }

        static void StudySigns(string folder)
        {
            const int w=12*22,h=90;
            var f=new BeatingForms();
            var board=new int[w*h];Array.Fill(board,0xdca17b);
            for(int i=0;i<12;i++)
            for(int r=0;r<3;r++)
            {
                f.CampSign(r,i<6?i:2*(i%3),i>=6);
                f.Blit(board,w,11+i*22,r*30+3,i<6?1:i<9?0:2);
            }
            Write(Path.Combine(folder,"signs.ppm"),board,w,h);
            var image=new int[w*h];Array.Fill(image,0xe0a77c);
            for(int i=0;i<12;i++)
            {
                f.GuestSign(i%3);
                f.Blit(image,w,11+i*22,2,i<3?1:i<6?2:i<9?3:0);
            }
            for(int j=0;j<4;j++)
            for(int i=0;i<2;i++)
            {
                f.GuestPanel(i==0?5:1,j==3 && i==0,j);
                f.Blit(image,w,15+21*j,33+24*i,0);
                f.Blit(image,w,106+21*j,33+24*i,3);
            }
            for(int role=0;role<3;role++)
            {
                f.GuestSign(role);
                f.Blit(image,w,199+23*role,41,0);
            }
            Write(Path.Combine(folder,"knots.ppm"),image,w,h);
            var flags=new int[w*h];Array.Fill(flags,0xdba47b);
            var sign=new BeatingForms();sign.GuestSign(0);
            for(int k=0;k<3;k++)
            {
                var beats=Beats(k);
                int[] samples={0,6,9,11,12,14,16,18,20,22,25,29};
                for(int i=0;i<samples.Length;i++)
                {
                    f.Clear();
                    int t=samples[i];
                    for(int x=0;x<16;x++)
                    {
                        float flex=Math.Clamp((x-4)/10f,0,1);
                        int u=k==2?Math.Max(0,t-(x-2)/5):t;
                        var b=beats[u];
                        for(int y=0;y<24;y++)
                        {
                            float loose=Math.Clamp((y-4)/8f,0,1);
                            int lift=(int)Math.Round(.72f*loose*(flex*flex*b.tip+4*flex*(1-flex)*b.belly));
                            if(y+lift<24)f.P(x,y,sign.Pixels[(y+lift)*16+x]);
                        }
                    }
                    f.Blit(flags,w,11+i*22,30*k+2,0);
                }
            }
            Write(Path.Combine(folder,"guestwind.ppm"),flags,w,h);
        }
    }
}
