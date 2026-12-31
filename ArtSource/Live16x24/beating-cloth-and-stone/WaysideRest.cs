using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Only the sleeping place is furniture. Keep the dapple of
        // shelter separate from it even when a shoulder hides the wall.
        static void WaysideRest(string folder)
        {
            const int w=39*6,h=112, ground=0xd89b70, deep=0x30243a;
            var study=new int[w*h]; Array.Fill(study,ground);
            for(int k=0;k<6;k++)
            {
                var f=new BeatingForms();
                switch(k)
                {
                    case 0: f.Rect(1,12,14,6,deep); f.Rect(2,11,12,8,deep); f.Rect(6,9,2,12,deep); break;
                    case 1: f.Rect(3,4,10,16,deep); f.Rect(1,3,14,5,deep); f.Rect(4,19,6,3,deep);break;
                    case 2: f.Plane(deep,2,2,13,4,9,14,14,18,2,21,4,11); f.Rect(5,5,9,6,deep);break;
                    case 3: f.Plane(deep,1,18,8,4,14,7,10,12,12,21);f.Rect(4,10,5,11,deep);break;
                    case 4: f.Rect(3,3,10,18,deep); f.Rect(2,3,4,9,deep);f.Rect(1,15,12,3,deep);f.Row(2,21,8,deep);break;
                    default:f.Plane(deep,1,4,13,4,11,7,14,12,9,16,6,20,2,16,0,15,2,9);f.Rect(9,13,5,8,deep);break;
                }
                f.Blit(study,w,k*39+9,4,0);
                f.Clear();
                for(int y=0;y<22;y++)
                {
                    int inset=k switch {0=>0,1=>y/5,2=>y*y/63,3=>(y%7)/4,4=>y/8,_=>y>17?4:1};
                    int end=k switch {0=>21,1=>19,2=>20,3=>16,4=>18,_=>16};
                    if(y<end)f.Row(inset,y,16-inset-(k==1||k==5?inset:0),deep);
                    if(y==end-1 && k>=3)f.Line(3,y,14,y+3,deep);
                }
                if(k==4)f.Rect(1,4,3,8,ground);
                if(k==5)for(int x=2;x<15;x+=3)f.Rect(x,0,1,5,ground);
                f.Blit(study,w,k*39+25,4,0);
            }
            // Warm oilcloth, pale blanket turned back, hand-sewn indigo
            // repair. Test all three folds against two patches of light.
            for(int k=0;k<6;k++)
            for(int n=0;n<3;n++)
            {
                var f=new BeatingForms();
                int left=39*k+1,top=31+n*27;
                f.Bedding(k%3);
                f.Blit(study,w,left+8,top,n==0?1:n==1?2:0);
                f.WallRest(k%5,k>=3);
                f.Blit(study,w,left+24,top,n==0?1:n==1?2:0);
            }
            Write(Path.Combine(folder,"resting.ppm"),study,w,h);

            // Rejected upright rollout on the left, the low roll on the
            // right. Read the head and selvedge before comparing color.
            const int cols=4, rows=4, wide=cols*40, high=rows*28;
            var checks=new int[wide*high];
            for(int y=0;y<rows;y++)
            {
                Array.Fill(checks,y==3 ? 0xb8b8b8 : ground,y*28*wide,28*wide);
                int mode=y==0 ? 1 : y==1 ? 2 : y==3 ? 3 : 0;
                for(int x=0;x<cols;x++)
                {
                    var f=new BeatingForms();
                    if(x==0) f.Bedding(0);
                    else f.SpreadBedding();
                    f.Blit(checks,wide,x*40+12,y*28+2,mode);
                    if(x==0) f.WallRest(0,false);
                    else f.WaysideLee(x==1 ? 0 : x==2 ? 3 : 4);
                    f.Blit(checks,wide,x*40+28,y*28+2,mode);
                }
            }
            Write(Path.Combine(folder,"lee.ppm"),checks,wide,high);
        }
    }
}
