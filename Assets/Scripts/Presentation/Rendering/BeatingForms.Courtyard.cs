using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Pigments, not absolute colour. A middle grey leaves the base
        // unchanged. They go through exactly the same light as the flags.
        const int Flush=0x808080, BrickDust=0x806d68, WetClay=0x70556a,
            Chisel=0x695961, Lip=0x939e9c, Pith=0x8ca19f,
            Slip=0x6c828b, Tarnish=0x5c8f99, Silt=0x889096;
        uint lot;
        int Lots(int n)
        {
            lot=unchecked(lot*1664525u+1013904223u);
            return (int)((lot>>8)%(uint)n);
        }

        // Plan a whole room first. Pairs of stones share an arris. A
        // collapsed joint never doubles back at a 16 by 24 tile edge.
        void Setts(int w,int h,int size)
        {
            for(int v=-5-Lots(14);v<h;)
            {
                int course=size+Lots(size/2);
                for(int u=-Lots(29);u<w;)
                {
                    int n=course+Lots(36);
                    int shade=Lots(7) switch
                    {
                        0 => 0x817876, 1 => 0x838585, 2 => 0x7c7a7e,
                        3 => 0x7d8084, _=>Flush
                    };
                    Rect(u,v,n,course,shade);
                    int rim=Lots(4)==0?0x7c7274:0x72636c;
                    if(Lots(6)!=0)Row(u,v,n-Lots(5),rim);
                    Row(u+1,v+1,Math.Max(0,n-2-Lots(13)),0x89938d);
                    int end=v+course-Lots(4);
                    Line(u,v,u,end,rim);
                    Line(u+1,v+2,u+1,end-1,0x89918d);
                    if(Lots(5)==0)
                    {
                        int a=u+n-Lots(7)-5;
                        Line(a,v,a+5,v+3,0x766570);
                        Line(a,v+1,a+4,v+4,0x8c9189);
                        Row(a+2,v+1,3,BrickDust);
                    }
                    if(Lots(3)==0) Row(u+Lots(n-6),v+2+Lots(course-5),3,0x857774);
                    u+=n;
                }
                v+=course;
            }
        }
        // A fragment of a much larger inlaid cross section. The rings
        // change centre as they grow. Avoid the bullseye of a floor switch.
        void InlaidArc(int w,int h)
        {
            int cx=w*2/5+Lots(13)-6,cy=h*3/5-Lots(9);
            int r=Math.Min(w/2-7,h/2+1);
            int gap=Lots(33);
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int dx=x-cx,dy=(y-cy)*5/4;
                int a=Math.Abs(dx),b=Math.Abs(dy);
                if(a>r+12 || b>r+12 || a+b<19)continue;
                // Angle in a square octant. Only radial cuts use this.
                int t=a>=b ? 64*b/a : 128-64*a/b;
                if(dx<0)t=256-t;
                if(dy<0)t=512-t;
                int u=r-(int)Math.Sqrt(dx*dx+dy*dy);
                if(u>=0 && u<=16 && (t<206+gap || t>265+gap && t<322 || t>370))
                {
                    int stone=t%23;
                    int tone=u switch
                    {
                        0 or 5 or 14 => Chisel,
                        1 or 15 => Lip,
                        2 or 3 => BrickDust,
                        6 or 7 => Pith,
                        8 or 9 => Slip,
                        _=> WetClay
                    };
                    if(u>5 && u<14)
                    {
                        int m=stone<12?stone:23-stone;
                        tone=m+2*Math.Abs(u-10)<10?(t/23%4==0?Tarnish:Pith):WetClay;
                        if(m+2*Math.Abs(u-10)<5)tone=BrickDust;
                    }
                    if(stone==0)tone=Chisel;
                    else if(stone==1)tone=Lip;
                    P(x,y,tone);
                }
                else if(t>50 && t<290 || t>321+gap && t<438)
                {
                    int x2=dx+4,y2=dy-3;
                    int ring=r-(int)Math.Sqrt(x2*x2+y2*y2);
                    if(ring is 21 or 30 or 32) P(x,y,BrickDust);
                    else if(ring==22 || ring==31)P(x,y,Pith);
                    if(ring>24 && ring<29 && (t/7)%5<3)P(x,y,t%7==0?Tarnish:Slip);
                    if(ring>40 && ring<48 && t>99 && t<230)
                        P(x,y,ring==40 || t%21==0?WetClay:ring==42?Lip:BrickDust);
                }
            }
            int cx2=cx-r+7;
            InlayBranch(cx2,cy-19,cx-19,cy+16,6);
            InlayBranch(cx2,cy-19,cx-23,cy-4,4);
            InlayBranch(cx-22,cy+13,cx-4,cy+12,3);
        }

        void InlayBranch(int x,int y,int u,int v,int half)
        {
            int n=Math.Max(Math.Abs(x-u),Math.Abs(y-v));
            bool horizontal=Math.Abs(x-u)>Math.Abs(y-v);
            for(int i=0;i<n;i++)
            {
                int a=x+(u-x)*i/n,b=y+(v-y)*i/n;
                int r=1+(n-i)*half/n;
                for(int z=-r;z<=r;z++)
                {
                    int k=z+r;
                    int hue=z==-r ? WetClay : z==r ? Lip :
                        k==1 && r>2 ? Pith : z>0 ? BrickDust : Tarnish;
                    if(i%13==6)hue=Chisel;
                    if(i%13==7)hue=Silt;
                    P(horizontal?a:a+z,horizontal?b+z:b,hue);
                }
            }
        }

        // Two unequal halves meet on a hairline seam. The smaller tiles in
        // the end fan take a little blue from the surviving capital glaze.
        void Husk(int x,int y,int span,int slope,int arc)
        {
            for(int i=0;i<span;i++)
            {
                int belly=4*i*(span-i);
                int centre=y+(slope*i)/span;
                int r=belly*arc/(span*span);
                int rise=belly*3/(span*span);
                int top=centre-r,bottom=centre+Math.Max(0,r-2);
                for(int j=top;j<=bottom;j++)
                {
                    int d=j-centre;
                    int c=d==0?Chisel:d<0?(i<span/2?Slip:Tarnish):WetClay;
                    if(j==top)c=BrickDust;
                    else if(j==bottom)c=Lip;
                    else if(d==1 || j==top+1)c=Pith;
                    else if((i+d/2)%7==2)c=d<0?0x746774:BrickDust;
                    P(x+i,j-rise,c);
                }
            }
        }

        void Graft(int w,int h)
        {
            int x=w*3/10+Lots(18),y=h*3/5;
            InlayBranch(9,h+7,x,y,11);
            InlayBranch(x-4,y+4,x+5,y-55,4);
            InlayBranch(x+2,y-30,x-11,y-52,3);
            InlayBranch(x+3,y-43,x+24,8,2);
            InlayBranch(x-4,y+2,x+52,y-29,9);
            InlayBranch(x+37,y-19,x+64,9,4);
            InlayBranch(x+54,32,x+80,10,2);
            InlayBranch(x+44,y-23,w-27,y-38,5);
            InlayBranch(x-18,y+22,x+40,y+2,5);
            InlayBranch(x+32,y+5,w-8,y+13,2);
            InlayBranch(x+7,y+11,x+29,y+24,2);
            InlayBranch(14,h-4,x-27,y-33,4);
            InlayBranch(x-31,y-14,12,y-41,2);
            Husk(x+40,y+2,36,7,8);
            Husk(x+12,y-49,31,-13,6);
            Husk(x+72,y-36,34,-6,6);
            Husk(x-45,y-44,31,15,7);
        }
        void Revetment(int w,int h)
        {
            // The field has gone. A few raised flecks of glaze in sockets
            // along the outer pair of courses are all that survive.
            for(int y=14;y<h-12;y+=20)
            {
                int x=w-18-Lots(7);
                if(y<h*2/3)
                {
                    Rect(11,y,23,18,Slip);
                    Row(11,y,24,Chisel);
                    Row(11,y+1,23,Lip);
                    Rect(14,y+4,18,12,BrickDust);
                    Husk(14,y+13,19,-6,5);
                    if(y==34)
                    {
                        Rect(11,y,12,15,Flush);
                        Line(16,y+17,26,y+8,0x787178);
                    }
                    else if(y==74)
                    {
                        Rect(11,y+3,24,15,0x7e8082);
                        Line(13,y+4,22,y+11,0x817576);
                    }
                }
                if(y>h/3 && y<h-19)
                {
                    int wane=y-h/3;
                    Row(x-13,y,21,BrickDust);
                    if(wane>27)
                    {
                        Row(x-12,y+1,19,Lip);
                        if(wane>56)
                        {
                            Rect(x-11,y+2,17,13,0x7b7676);
                            Husk(x-10,y+5,17,8,5);
                            Row(x-8,y+16,16,Chisel);
                        }
                        else if(wane>38)
                        {
                            Row(x+1,y+14,6,Lip);
                            Line(x-6,y+6,x,y+13,Chisel);
                        }
                        else Husk(x-8,y+7,13,6,3);
                    }
                    else Row(x-12,y+1,10,Lip);
                }
            }
            for(int i=0;i<2;i++)
            {
                int n=46+Lots(w/3),x=i==0?0:w-n;
                int y=i==0?h-20:14;
                Row(x,y,n,Chisel);Row(x,y+1,n,Pith);
                for(int u=0;u<n;u+=6)
                {
                    Rect(x+u,y+2,5,4,Lots(5)==0?Tarnish:BrickDust);
                    Row(x+u,y+2,3,Silt);
                }
                Row(x,y+6,n,Chisel);Row(x,y+7,n,Lip);
            }
        }

        // The same native palette is used for the room studies and the
        // live pigment map. High byte holds opacity in 31 steps.
        internal void Court(int w,int h,int motif,uint address,bool mirror,int windSide=-1)
        {
            Clear();
            lot=address;
            Setts(w,h,motif==2?22:13);
            if(motif==0)InlaidArc(w,h);
            else if(motif==1)Graft(w,h);
            else if(motif==2)Revetment(w,h);
            if(mirror)for(int y=0;y<h;y++)Array.Reverse(Pixels,y*width,w);
            int drift=Lots(h/4);
            int lee=h*2/3+Lots(h/4);
            for(int x=0;x<w;x++)
            {
                // Sand keeps the regional angle even when a room turns.
                int down=windSide>0?x-w:x;
                int topple=drift+windSide*down/7+(int)(7*Math.Sin((x+drift)*.022));
                int longEdge=lee+windSide*down/5+(int)(6*Math.Sin((x+lee)*.035));
                for(int y=0;y<h;y++)
                {
                    int i=y*width+x;
                    int hue=Pixels[i];
                    int border=Math.Min(Math.Min(x,w-1-x),Math.Min(y,h-1-y));
                    int erosion=Math.Max(0,11-border)*2;
                    int band=Math.Abs(y-topple);
                    int distance=Math.Abs(y-longEdge);
                    erosion+=Math.Max(0,32-band-Math.Abs(x-w/2)/5);
                    erosion+=Math.Max(0,20-distance*2-x/8);
                    int strength=29-Lots(4)-erosion;
                    if(distance*4<50-x/4 || band*3<67-x/4)
                    {
                        hue=Lots(17)==0?Pith:0x889082;
                        strength=11+erosion/3;
                    }
                    if(hue==Flush || strength<2) Pixels[i]=0;
                    else Pixels[i]=hue | Math.Min(strength,31)<<24;
                }
            }
        }
    }
}
