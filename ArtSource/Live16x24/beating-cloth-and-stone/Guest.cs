using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Three cells by three. The central two cells may never become
        // hanging fabric, even if the house is empty.
        void GuestStudy(int choice, bool values)
        {
            Clear();
            const int seam=0xe6bf88,half=0x73709d;
            switch(choice)
            {
                case 0: // draped from the corners, weighted at ground
                    Plane(S,1,1,17,5,30,5,46,1,47,12,46,45,47,68,33,69,34,21,25,23,15,21,15,69,0,68);
                    break;
                case 1: // two pitched wings and a low trough
                    Plane(S,0,17,8,1,24,14,39,1,47,17,47,64,38,70,32,63,32,21,16,21,15,63,9,70,0,65);
                    break;
                case 2: // reverse fan, tied mid way out and flared
                    Plane(S,1,9,12,4,29,1,45,7,47,18,41,42,47,67,43,71,32,67,35,43,32,20,24,23,15,22,13,43,15,69,0,66,5,43,0,21);
                    break;
                case 3: // one tall mast flanked by lower braces
                    Plane(S,0,12,18,7,24,1,31,7,47,12,43,54,47,66,32,65,35,53,32,23,16,20,15,68,2,69);
                    Rect(22,0,3,23,S);
                    break;
                case 4: // lapped sheets like a pair of folded arms
                    Plane(S,1,2,29,6,47,1,46,30,43,34,47,38,47,60,38,70,32,66,35,43,32,24,16,22,14,37,15,62,6,68,0,62,5,40,1,42);
                    Rect(3,62,2,10,S);Rect(43,64,2,8,S);
                    break;
                case 5: // three hanging panels and two ropes
                    Plane(S,0,12,11,3,17,9,21,5,34,8,46,1,47,21,43,24,36,20,28,23,17,19,7,24,0,19);
                    for(int x=0;x<47;x+=32)
                    {
                        Rect(x+6,21,2,49,S);
                        Plane(S,x+5,31,x+14,26,x+15,61,x,71,x+3,46,x,34);
                    }
                    break;
            }
            if(!values)return;
            int[] body=(int[])Pixels.Clone();
            int l=choice==0?5:choice==4?6:11;
            for(int j=0;j<48;j++)
            {
                int x=Math.Min(j,47-j);
                int y=choice==0?1+Math.Min(5,x/4):choice==4?3+x/6:10-(x*3/8);
                Rect(j,y,1,8,half);
                P(j,y+1,seam);
                P(j,y+12,half);
                P(j,y+14,seam);
            }
            for(int side=0;side<2;side++)
            {
                int X(int a)=>side==0?a:47-a;
                for(int y=12;y<66;y++)
                {
                    int line=choice==0?3:choice==4?Math.Min(12,4+(y-12)/5):Math.Min(6,2+y/14);
                    for(int x=0;x<=line;x++)P(X(x),y,half);
                    if(y>15 && y<70)P(X(l),y,seam);
                    if(y>33&&y<38)for(int x=0;x<15;x++)P(X(x),y,half);
                    if(y>40 && y<64)P(X(12),y,half);
                }
                for(int y=0;y<4;y++)Line(X(1),59+y,X(15),choice==4?53+y:61+y,half);
                for(int j=3;j<14;j+=4)Line(X(j),39,X(j+1),40,seam);
            }
            for(int i=0;i<body.Length;i++)if(body[i]==0)Pixels[i]=0;
        }

        static void StudyGuest(string folder)
        {
            const int w=6*56,h=161;
            var page=new int[w*h];Array.Fill(page,0xe0a77c);
            var p=new BeatingForms(48,72);
            for(int n=0;n<6;n++)
            {
                p.GuestStudy(n,false);p.Blit(page,w,28+n*56,4,1);
                p.GuestStudy((n%3)*2,true);p.Blit(page,w,28+n*56,84,n>=3?2:0);
            }
            Write(Path.Combine(folder,"guest.ppm"),page,w,h);

            var f=new BeatingForms(16,24);
            var cloth=new int[w*h]; Array.Fill(cloth,0xe0a77c);
            int[] slots={6,10,12,5,-1,5,1,-2,1};
            for(int n=0;n<6;n++)
            for(int i=0;i<slots.Length;i++)
            {
                int z=slots[i];
                if(z==-2 || n==5 && i==5)continue;
                if(z==-1)f.ShelterFloor(n%5,true);
                else f.GuestPanel(n==5 && i==2?8:n==5 && i==8?0:z,n==4 && i==3);
                f.Blit(cloth,w,12+n*56+i%3*16,4+i/3*24,n<3?n+1:0);
            }
            for(int i=0;i<16;i++)
            {
                f.GuestPanel(i,false);f.Blit(cloth,w,17+20*i,84,0);
                f.GuestPanel(i,true);f.Blit(cloth,w,17+20*i,110,0);
            }
            for(int i=0;i<10;i++)
            {
                f.ShelterFloor(i/2,(i&1)!=0);f.Blit(cloth,w,17+20*i,136,0);
            }
            Write(Path.Combine(folder,"cloth.ppm"),cloth,w,h);
        }
    }
}
