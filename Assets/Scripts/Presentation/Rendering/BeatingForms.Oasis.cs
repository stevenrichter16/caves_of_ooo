using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Shallow bank fans, drawn at 48 x 48 before slicing. Old leaves
        // point down. A narrow ridge turns into separate teeth at the end.
        const int Rib=0x192c39, DeepLeaf=0x16434a, SeaLeaf=0x21615a,
            Jade=0x42805a, Green=0x7a9c4f, Lime=0xb7bf53, Straw=0xe5cc63,
            SunTip=0xffe38a;

        void Frond(int a,int b,int turn,int lift,int u,int v,int breadth,int light)
        {
            int side=u<a?-1:1;
            int priorX=a, priorY=b;
            for (int step=0;step<=28;step++)
            {
                int t=28-step;
                int x=(a*t*t+2*turn*t*step+u*step*step+392)/784;
                int y=(b*t*t+2*lift*t*step+v*step*step+392)/784;
                if(x==priorX && y==priorY) continue;
                bool tooth=(x+y*2)%5==0;
                int body=(int)Math.Round(breadth*Math.Sin((step+1)*Math.PI/30));
                int drop=body+(tooth?1:0);
                int bend=side*(body/2+1);
                if(step>=26) bend=0;
                int mid=light switch {0=>DeepLeaf,1=>SeaLeaf,2=>Jade,3=>Green,_=>Lime};
                int ridge=light switch {0=>SeaLeaf,1=>Jade,2=>Green,3=>Lime,_=>Straw};
                int glint=light switch {0=>Jade,1=>Green,2=>Lime,3=>Straw,_=>SunTip};
                Line(x-side,y-1,x+bend,y+drop+1,light<2?Rib:DeepLeaf);
                if(drop>=1) Line(x,y,x+bend,y+drop,light>1?Jade:SeaLeaf);
                if(body>1 && step<25)
                    Line(x,y,x+bend,y+body-(tooth?0:1),step<7||step>22?mid:ridge);
                if(body>2 && step<23)
                    Line(x,y,x+side,y+body/2,step<6?mid:ridge);
                Line(priorX,priorY-1,x,y-1,Rib);
                Line(priorX,priorY,x,y,step<5||step>23?mid:glint);
                if(step>24)P(x,y+1,step==28&&light>1?0xb47847:mid);
                priorX=x;priorY=y;
            }
        }

        void Rachis(int a,int b,int x,int y)
        {
            for(int j=y;j>=b;j--)
            {
                int d=y-j;
                int k=x+(a-x)*d/(y-b);
                int n=d<4 ? 4 : d<9 ? 3 : 2;
                Row(k-n,j,2*n+1,Rib);
                Row(k-n+1,j,2*n-2,d%5==2 ? 0x4c3940:0x805047);
                if(d%5!=2) Row(k-n+1,j,d%5==3 ? n:1,d%5==3 ? 0xd28b4b:0x9e5e3f);
                if(d%5==4) P(k+n,j-1,0x422d38);
            }
            Line(x-1,y-5,x-6,y,Rib);Line(x+1,y-6,x+5,y,Rib);
        }

        void Pollen(int a,int b,int side,int length)
        {
            Line(a,b,a+side*4,b+4,Rib);
            for(int i=0;i<length;i++)
            {
                int x=a+side*(4+i/8), y=b+i+4;
                Row(x-1,y,4,0x342d34);
                if(i%3!=0)P(x,y,i%3==2?0xeaa433:0xa75329);
                if(i%4==1&&i+2<length)P(x+1,y,0xb36c30);
            }
        }

        internal void Palm(int v)
        {
            Clear();
            Row(6,42,34,0x166368);Row(13,44,25,0x20535d);
            Row(9,43,23,0x133f51); Row(19,45,18,0x155b63);
            Row(13,45,5,0x75ad84); Row(7,44,4,0x96c187);
            Row(23,46,6,0x458d76);Row(36,44,4,0x4c9d86);
            // Braided roots and the bright line of submerged sand. Break
            // the mirror of the crown up into a low, narrow sandbar.
            Plane(0x194d50,2,40,8,36,14,33,19,36,25,34,33,35,39,37,44,41,34,43,9,43);
            Plane(0x336751,3,39,10,34,20,33,27,37,34,34,42,39,34,42,8,41);
            Plane(0x836245,6,42,10,39,19,38,31,38,37,40,41,42,33,44,16,43);
            Row(9,42,29,0xbf8c51);Row(16,43,11,0xe0b863);Row(34,43,7,0xd5b36e);
            for(int n=0;n<20;n++)
            {
                int a=4+(n*17+v*7)%40;
                int y=36+(a+n)%5;
                int h=2+(n*3+v)%7;
                int u=a+(n*7+v)%9-4;
                Line(a,y,u,y-h,Rib);
                Line(a+1,y,u+1,y-h+1,n%2==0?Jade:Green);
                P(u,y-h,n%3==0?Straw:Lime);
            }
            if(v==0)
            {
                Rachis(20,18,25,43);
                Frond(20,18,14,2,4,11,4,2);
                Frond(20,18,25,3,31,2,3,3);
                Frond(20,18,36,1,44,18,4,3);
                Frond(20,18,4,7,1,26,4,3);
                Frond(20,18,35,14,40,33,5,0);
                Frond(20,18,11,19,11,37,4,0);
                Pollen(21,20,1,11);Pollen(21,19,-1,9);
                Frond(20,18,39,9,46,28,4,2);
                Frond(20,18,8,14,5,32,4,2);
                Frond(20,18,34,16,34,38,4,3);
                Frond(20,18,13,20,14,33,3,3);
                Frond(20,18,19,6,14,4,2,4);
            }
            else if(v==1)
            {
                Rachis(26,23,21,43);
                Frond(26,23,35,6,44,18,4,2);
                Frond(26,23,24,7,15,7,3,4);
                Frond(26,23,28,11,33,9,2,3);
                Frond(26,23,5,5,1,24,4,2);
                Frond(26,23,15,17,8,36,6,0);
                Frond(26,23,40,20,42,35,5,0);
                Frond(26,23,33,22,31,41,5,0);
                Frond(26,23,16,22,15,42,5,1);
                Pollen(26,26,1,8);Pollen(26,27,-1,6);
                Frond(26,23,10,12,3,32,5,3);
                Frond(26,23,16,19,11,35,4,2);
                Frond(26,23,45,13,46,33,4,2);
                Frond(26,23,36,18,37,39,4,3);
                Frond(26,23,20,22,19,34,3,4);
            }
            else
            {
                Rachis(31,20,25,43);
                Frond(31,20,29,9,25,8,3,3);
                Frond(31,20,38,9,42,9,3,2);
                Frond(31,20,42,11,46,24,3,3);
                Frond(31,20,15,9,12,23,3,2);
                Pollen(30,22,1,7);
                Frond(31,20,25,16,21,31,4,3);
                Frond(31,20,42,15,42,32,4,1);
                Frond(31,20,34,23,31,31,3,4);
                Rachis(15,29,21,43);
                Frond(15,29,9,19,3,25,3,2);
                Frond(15,29,15,21,12,18,3,3);
                Frond(15,29,22,20,26,24,3,2);
                Frond(15,29,3,25,1,37,4,4);
                Frond(15,29,24,25,29,39,3,3);
                Frond(15,29,11,28,7,40,3,2);
                Frond(15,29,19,31,17,40,2,3);
            }
            for(int n=0;n<8;n++)
            {
                int j=3+(n*7+v*3)%39;
                int y=40+(n+j)%4;
                Row(j-1,y,4,0x3c4739);
                Row(j,y-1,n%2+2,n%3==0?0x997048:0x57783d);
                P(j,y-1,n%2==1?Straw:Lime);
            }
            Row(30,43,3,0x44836b);Row(31,42,5,0x275b50);Row(33,42,2,0x98af55);
            Row(10,41,4,0x275b50);Row(11,40,2,0xe3ca6a);Row(15,43,2,0x598049);
        }
    }
}
