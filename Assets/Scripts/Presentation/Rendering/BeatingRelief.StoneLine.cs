using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // Low walls of baked brick and a dressed limestone coping. Start
        // and stop on actual disclosed joins. Corners keep their thickness.
        void DispatchWall(int mask,int block)
        {
            bool back=(mask&1)!=0,front=(mask&4)!=0;
            bool left=(mask&8)!=0,right=(mask&2)!=0;
            int cliff=front?H:9;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                bool east=x==15 && !right, west=x==0 && !left;
                int c;
                if((y==0 && !back) || west || east || (!front && y==H-1))c=0x442333;
                else if(y<cliff)
                {
                    int q=front?y%13:(x+2*block)%19;
                    c=Tone(0xda9861,block*3+(N(6)-2));
                    if(!front && (y==1 && !back || x==1 && !left))c=0xffd897;
                    else if(front && x==1 && !left)c=0xf6b679;
                    else if(x==14 && !right)c=0xb0603e;
                    else if(!front && y==8)c=0x985438;
                    else if(!front && y==7)c=0xe8a560;
                    else if(q==0 && (front?y!=0:!left || x>0))c=0xad6943;
                    else if(q==1 && N(10)>2)c=0xefbc7e;
                    else if(N(90)==3)c=0xb8824f;
                }
                else
                {
                    int row=(y-10)/4;
                    int offset=(x+row*8+block*2)%16;
                    int dye=(block*3+row*7+(x+row*8+block*2)/16)%9-3;
                    c=Tone(row==0?0x814035:0xa2513c,dye*2+N(5));
                    if(y==9)c=0x542932;
                    else if(y==10 || y==14 || y==18 || y>=22)c=0x612c30;
                    else if(offset==0)c=0x693132;
                    else if(y==15 || y==19)c=Tone(c,16);
                    if(x==1 && !left)c=Mix(c,0xe69459,49);
                    if(x>=13 && !right)c=Mix(c,0x512039,46);
                }
                Dot(x,y,c);
            }
            int n=4+2*block;
            if(block!=1)
            {
                Bar(n,4,3,0xbf8152);Bar(n,5,2,0xf0b374);
                Dot(n-2,5,0xe9b473);Dot(n-3,4,0xb47545);
            }
            if(block==2)
            {
                Bar(2,6,3,0xb87142);Bar(3,7,1,Straw);
                Dot(4,5,0xae6949);
            }
            if(front || back)
            {
                if(!left && !right)
                {
                    int seam=block%2==0?11:5;
                    Bar(1,seam,14,0xb47548);Bar(1,seam+1,13,0xf5bc78);
                }
            }
            else
            {
                if(!left)Bar(1,2,4,Straw);
                if(block==3)Bar(3,15,6,0xcd7350);
                if(block==1)Bar(4,19,3,0xcb7655);
            }
        }

        // The common 128 × 144 grain field repeats through the paved
        // stamps. At the far end the stone terminates abruptly in loose sand.
        void StoneLine(int col,int row,bool apron,bool lane=true)
        {
            int sx=col%8*W,sy=row%6*H;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int i=sx+x,j=sy+y;
                int grit=(i*4657+j*1877+i*j*59)%53;
                int c=Tone(0xc98759,(grit%5)-2);
                // Broken clusters of tiny windmarks, never regular footsteps.
                int q=(i+j*27+(j%9)*31)%128;
                if(q>42 && q<51 && j%13==4)c=Tone(c,3*(50-q));
                if(q is 35 or 36 or 37 && j%11==3)c=0xae704b;
                else if(q is 62 or 63 && j%8==2)c=0xe3a96a;
                if(grit==18 && q%4==0)c=0xbc7a4c;
                if(lane)
                {
                    int u=(col-40)*W+x-8,v=(row-12)*H+y-12;
                    if(Math.Abs(v)<9)
                    {
                        int m=(v+8)/5;
                        int step=(col*W+x+7*m)%13;
                        int pale=Tone(0xdeae75,((col*W+x+7*m)/13*11+7*m)%19-7);
                        if(v==-8 || v==7 || (v+8)%5==0 || step==0)pale=0xb17951;
                        else if((v+8)%5==1 && v!=8)pale=Tone(pale,13);
                        if(v==8)pale=0x905841;
                        // The wheel yard erases most of the original setts.
                        int wear=Math.Min(100,Math.Max(0,(34-col)*4));
                        if(m==0 || m==2)wear=Math.Min(93,wear+9+grit%6);
                        c=Mix(pale,c,wear);
                    }
                    if(apron)c=CompassRose(u,v,c);
                }
                Dot(x,y,c);
            }
            if(!lane && (col+row*3)%9==2)
            {
                int x=3+N(6),y=4+N(14);
                Bar(x,y,3,0x95533b);Bar(x,y-1,2,0xe6a665);
                Dot(x+3,y-2,0xaa6245);Dot(x-2,y+3,0xe4a866);
                Dot(x-2,y+4,0x91513d);
            }
        }

        static int CompassRose(int u,int v,int sand)
        {
            int a=Math.Abs(u),b=Math.Abs(v);
            int line=3*a+5*b;
            int edge=Math.Max(Math.Max(3*a,5*b),line-64);
            int c=sand;
            if(edge<=122)
            {
                bool grout=b==0 || (a==0 && b>12) || (a>=12 && b>=5 && (3*a-5*b)%47==0);
                c=edge>119?0x8b513b:edge>=115?0xf1bf81:edge>=91?0xe3a96e:
                    edge>=88?0x854837:edge>=62?0x647768:0xb37958;
                if(edge is >=64 and <88 && (a+b/2)%13==0)c=0x8e8b68;
                if(edge<36)c=0xa36247;
                if(grout)c=0x955f45;
            }
            if(line>=101 && line<=149)
            {
                bool sun=(u<0)==(v>0);
                c=line>=146 || line<106?0x77452f:line>=139?0xf8cf89:sun?0xeab477:0xc18857;
                if(a*b==0 || (a*3-b*5)%41==0)c=0x93543a;
            }
            if((a*3+6*b<=148 && line>=107) || (a*10+5*b<=146 && line>=110))
                c=(u<0)==(v>0)?0xd89b54:0xffda8a;
            return c;
        }
    }
}
