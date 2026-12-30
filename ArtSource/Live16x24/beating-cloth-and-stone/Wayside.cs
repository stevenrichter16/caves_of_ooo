using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // The rain pot is seen between two stone piers. Pull away from the
        // square shoulders, and keep a gap between cover and water.
        void StopStudy(int role,int form,bool lit)
        {
            Clear();
            const int l=0xffeabe,m=0xb97143,blue=0x51baba;
            if(role==0)
            {
                switch(form)
                {
                    case 0: // drum and two lifting rings
                        Plane(S,1,9,5,6,10,6,14,9,14,18,11,21,4,21,1,18);
                        Rect(4,4,2,5,S);Rect(10,4,2,5,S);
                        if(lit) {Row(3,9,10,l);Rect(2,16,8,3,m);Row(4,14,8,blue);}
                        break;
                    case 1: // split pot with half-lid tipped back
                        Plane(S,2,15,0,12,0,10,2,8,5,7,11,7,15,10,15,13,13,15,13,19,10,21,5,21,2,19);
                        Rect(6,3,5,2,S);Rect(5,4,2,4,S);Rect(10,4,2,4,S);
                        if(lit) {Plane(l,2,10,5,8,11,8,13,10);Rect(2,16,10,2,m);Row(3,13,10,blue);}
                        break;
                    case 2: // narrow neck with the cap slid left
                        Rect(0,4,10,4,S);Rect(5,5,7,5,S);
                        Plane(S,0,14,4,9,11,9,15,14,15,18,11,21,4,21,0,18);
                        if(lit){Rect(1,5,8,2,l);Rect(2,14,8,4,m);Rect(6,8,5,2,blue);}
                        break;
                    case 3: // twin arches
                        Rect(0,14,16,6,S);Rect(2,7,3,10,S);Rect(10,6,3,11,S);
                        Rect(1,3,14,4,S);Rect(6,6,1,10,S);Rect(6,1,4,2,S);
                        if(lit){Rect(2,4,12,2,l);Row(3,15,9,blue);Rect(1,16,12,2,m);}
                        break;
                    case 4: // carved twin horn
                        Plane(S,0,4,4,9,10,9,15,4,15,14,12,21,3,21,0,14);
                        if(lit){Row(2,12,12,l);Rect(2,10,10,2,blue);Row(3,17,9,m);}
                        break;
                    default: // scoop and long ladle
                        Line(7,14,14,3,S);Line(6,14,13,3,S);
                        Plane(S,0,13,4,11,11,11,15,13,13,18,11,20,4,20,2,18);
                        if(lit){Rect(3,13,9,2,blue);Row(3,15,10,l);Rect(5,16,5,3,m);}
                        break;
                }
                return;
            }
            int mast=form==0?4:form==4?10:7;
            Rect(mast-1,2,3,20,S);
            switch(form)
            {
                case 0:Rect(1,4,15,5,S);Rect(0,10,7,4,S);break;
                case 1:Rect(0,3,10,5,S);Rect(6,9,10,5,S);break;
                case 2:Rect(3,2,10,14,S);Rect(0,3,16,2,S);break;
                case 3:Plane(S,0,7,11,3,13,7,2,11);Rect(5,12,11,4,S);break;
                case 4:Rect(1,4,3,18,S);Rect(1,5,14,6,S);break;
                case 5:Rect(3,5,13,4,S);Rect(0,10,10,4,S);Rect(6,15,8,4,S);break;
            }
            if(!lit)return;
            Rect(mast,3,1,17,m);
            if(form==3) {Line(1,7,11,4,l);Line(2,9,11,6,m);Row(6,13,8,m);}
            else
            {
                int x=form==0?2:1;
                Row(x,form==0?5:4,form==0?13:8,l);
                Row(x,form==0?6:5,form==0?12:8,m);
                Row(form==0?1:7,form==0?11:10,form==0?5:8,m);
            }
            Row(mast-2,16,5,l);
        }

        static void StudyStop(string folder)
        {
            var f=new BeatingForms();
            int[,] picks={{0,1,5},{0,1,3}};
            const int w=264,h=62;
            var sheet=new int[w*h];Array.Fill(sheet,0xd49d75);
            for(int r=0;r<2;r++)
                for(int i=0;i<12;i++)
                {
                    f.StopStudy(r,i<6?i:picks[r,i%3],i>=6);
                    f.Blit(sheet,w,11+i*22,r*30+3,i<6?1:i<9?2:0);
                }
            Write(Path.Combine(folder,"stops.ppm"),sheet,w,h);
            const int pitch=24;
            var finished=new int[pitch*8*30*4];
            Array.Fill(finished,0xd09b78);
            for(int m=0;m<4;m++)
            for(int i=0;i<8;i++)
            {
                if(i<4) f.RainJar(3-i);
                else f.RouteBoards(i-4);
                f.Blit(finished,pitch*8,i*pitch+12,m*30+3,(m+1)%4);
            }
            Write(Path.Combine(folder,"wayposts.ppm"),finished,pitch*8,30*4);
        }
    }
}
