using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Body measure from the existing sixteen-pixel brittle hound.
        // Trial I keeps the back paw planted. II bounds over the forepaws.
        // III turns under the target's hand and snaps up on the way out.
        static void StudyJaws(string folder)
        {
            (int hip,int rump,int shoulder,int chest,int nose,int chin,int heel,int toe,int sweep,int gape)[][] entries=
            {
                new[]{
                    (3,14,8,14,13,10,1,9,9,1),
                    (3,15,7,15,12,14,2,8,8,3),
                    (4,14,11,15,17,16,1,13,9,4),
                    (5,14,13,16,20,16,1,15,14,2),
                    (4,14,10,14,17,15,1,13,12,0),
                    (3,14,8,14,14,11,1,11,9,0)
                },
                new[]{
                    (3,14,8,14,13,10,1,9,9,1),
                    (3,15,7,16,12,13,3,8,8,2),
                    (4,13,10,11,16,9,1,14,13,4),
                    (8,11,14,10,21,9,4,17,15,5),
                    (9,12,14,11,20,10,4,17,13,0),
                    (5,13,10,15,17,13,2,13,9,1)
                },
                new[]{
                    (3,14,8,14,13,10,1,9,9,1),
                    (3,13,9,12,12,7,2,8,13,4),
                    (5,14,11,16,17,16,2,14,8,2),
                    (6,13,13,13,20,11,4,16,9,4),
                    (6,11,12,10,17,6,3,12,16,0),
                    (4,13,8,12,13,7,1,10,15,2)
                }
            };
            const int w=228,h=114;
            var board=new int[w*h];Array.Fill(board,0xcb926c);
            var f=new BeatingForms(32,32);
            const int dark=0x171821,gray=0x71798c,pale=0xd4e2de,iris=0x69f1fe;
            for(int r=0;r<3;r++)
            for(int t=0;t<6;t++)
            {
                f.Clear();
                var a=entries[r][t];
                var bx=6+a.hip;var by=a.rump;
                var sx=6+a.shoulder;var sy=a.chest;
                var ex=6+a.nose;var ey=a.chin;
                int leap=r==1 && t>=2 && t<=4?3:0;
                f.Line(bx,by,bx-3,by-1,dark);
                f.Line(bx-3,by-1,bx-3,a.sweep,dark);
                f.P(bx-3,a.sweep,pale);
                f.Line(bx,by,a.heel+6,19-leap,dark);
                f.Line(bx,by,a.heel+9,18-leap,dark);
                f.Line(sx,sy,a.toe+6,19-leap,dark);
                f.Line(sx,sy,a.toe+10,18-leap,dark);
                f.Plane(dark,bx-1,by-2,sx,sy-3,ex-3,ey-2,ex,ey,ex-3,ey+2,sx,sy+2,bx-1,by+1);
                f.Line(bx,by,sx,sy,gray);
                f.Line(bx,by-1,sx,sy-1,pale);
                f.Line(sx,sy,ex-4,ey,pale);
                f.Line(ex-5,ey,ex-6,ey-4,dark);
                f.Line(ex-3,ey,ex-3,ey-4,dark);
                f.Line(ex-1,ey+1,ex,ey,dark);
                f.Line(ex-5,ey+1,ex-1,ey+a.gape,dark);
                if(a.gape>2)f.P(ex-2,ey+2,0xfffdf1);
                f.P(ex-3,ey,iris);
                int y=38*r+4,cx=t*38+18;
                for(int j=7;j<20;j++)board[(y+j)*w+cx+10]=0xd9ab7d;
                f.Blit(board,w,cx,y,0);
            }
            Write(Path.Combine(folder,"jaws.ppm"),board,w,h);
            ChaseSheet(folder,false);
            ChaseSheet(folder,true);
        }

        static void ChaseSheet(string folder,bool striker)
        {
            const int fw=6*36,fh=5*49;
            var f=new BeatingForms(32,48);
            var holds=new int[fw*fh];
            for(int mode=0;mode<3;mode++)
            {
                Array.Fill(holds,0xd8a275);
                for(int t=0;t<6;t++)
                for(int k=0;k<5;k++)
                {
                    int dx=k<3?1:0,dy=k<3?k-1:k==3?-1:1;
                    if(striker)f.SnapAt(dx,dy,t<4?t:t-3,t<4);
                    else f.BiteAt(dx,dy,t<4?t:t-3,t<4);
                    for(int j=0;j<24;j++) Array.Fill(holds,0xe5b386,(k*49+12+j)*fw+t*36+10,16);
                    for(int j=0;j<48;j++)
                    for(int i=0;i<32;i++)
                    {
                        int x=i-8-dx*16,y=j-12-dy*24;
                        if(x>=2 && x<=13 && y>=2 && y<=21)
                            holds[(k*49+j)*fw+t*36+i+2]=0x7b4f41;
                    }
                    f.Blit(holds,fw,t*36+18,k*49,mode);
                }
                Write(Path.Combine(folder,(striker?"sandjaw":"chase")+mode+".ppm"),holds,fw,fh);
            }
        }
    }
}
