using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            private readonly int[] barkDay = { 0x161624,0x301d28,0x50302b,0x734132,0x945334,0xb67543,0xd79a59,0xffd98b };
            private readonly int[] barkNight = { 0x0a1020,0x1e1727,0x382137,0x583444,0x794351,0x9f5f51,0xc98862,0xedbe79 };
            private readonly int[] mossDay = { 0x091e25,0x10352e,0x1b4a36,0x366139,0x587a36,0x859b42,0xb2ba4c,0xead775 };
            private readonly int[] mossNight = { 0x061621,0x072831,0x0b3a3e,0x145043,0x226951,0x418656,0x7aa456,0xccbf6c };
            private int[] Bark => dusk ? barkNight : barkDay;
            private int[] Lichen => dusk ? mossNight : mossDay;

            // One low, ragged pool of shade across two rows, independent of
            // the foreground. Leave a little light between the spreading roots.
            private void CanopyShadow()
            {
                for (int y=7;y<36;y++)
                for (int x=0;x<48;x++)
                {
                    int dx=x-25-(y-21)/4, dy=y-21;
                    int radius=dx*dx + dy*dy*3;
                    int d=radius+N(62);
                    if (d>467 || (d>320 && N(5)==0)) continue;
                    int depth=d<120?135:d<275?96:d<365?65:33;
                    Dot(x,y,0x081824,(byte)(dusk ? depth*3/4 : depth));
                }
            }

            // Light the upper left of a taper rather than drawing a flat line.
            // Rear branches are cooler and two shades darker than exposed wood.
            private void Bough(int x,int y,int tx,int ty,float root,float tip,bool back=false)
            {
                int vx=tx-x, vy=ty-y, square=vx*vx+vy*vy;
                int margin=(int)Math.Ceiling(root)+1;
                for (int j=Math.Min(y,ty)-margin;j<=Math.Max(y,ty)+margin;j++)
                for (int i=Math.Min(x,tx)-margin;i<=Math.Max(x,tx)+margin;i++)
                {
                    float t=Math.Clamp(((i-x)*vx+(j-y)*vy)/(float)square,0,1);
                    float dx=i-x-t*vx, dy=j-y-t*vy;
                    float r=root+(tip-root)*t;
                    float dist=dx*dx+dy*dy;
                    if (dist>r*r) continue;
                    float light=(-dx-dy*.8f)/r;
                    int tone=light>.48f?6:light>.12f?5:light>-.14f?3:2;
                    if (back) tone-=2;
                    if (dist>(r-.7f)*(r-.7f)) tone=0;
                    Dot(i,j,Bark[tone]);
                }
            }

            private void Snapped(int x,int y,int direction)
            {
                Bough(x,y,x+direction*3,y-10,4,3);
                int end=x+direction*3;
                for (int i=-3;i<=3;i++)
                {
                    int cut=y-10+N(5)-2;
                    Rect(end+i,cut,1,6-(cut-y+10),Bark[i<0?4:2]);
                    Rect(end+i,cut,1,2+N(3),Bark[5+N(2)]);
                    Dot(end+i,cut,Bark[7]);
                }
            }

            private void Bole(int top,int elbow)
            {
                // Carry bark ridges around the bend, flaring into the roots.
                for (int y=31;y<=66;y++)
                {
                    int center=y<46 ? top+(elbow-top)*(y-31)/15 : elbow+(24-elbow)*(y-46)/19;
                    int width=5+(y-31)/15+Math.Max(0,y-60)/2;
                    int ridge=(y/6)%3-1;
                    for (int s=-width;s<=width;s++)
                    {
                        int groove=s+ridge;
                        int tone=s<0?4:s<2?3:2;
                        if (s==-width+1 || groove==-2) tone=5;
                        if (groove==-1 || s==width-1 || groove==3) tone=1;
                        if (s==-width+2 && y%13<9) tone=6;
                        if (N(8)==0 && tone>1) tone--;
                        if (Math.Abs(s)==width) tone=0;
                        Dot(center+s,y,Bark[tone]);
                    }
                }
                // Recessed scar with a lip of exposed heartwood.
                for(int i=-5;i<=5;i++)
                {
                    int w=3-Math.Abs(i)/2;
                    Span(elbow-w,i+46,w*2+1,Bark[1]);
                    Span(elbow-w+1,i+46,w*2-1,Bark[0]);
                    Dot(elbow+w,i+46,Bark[i<0?3:5]);
                    if (i>=2) Dot(elbow+w-1,i+46,Bark[6]);
                }
            }

            private void Beard(int x,int y,int length)
            {
                int u=x;
                for (int i=0;i<length;i++)
                {
                    if(i%5==3) u+=N(3)-1;
                    Span(u,y+i,2,Lichen[1]);
                    Dot(u,y+i,Lichen[i%4==2?3:4]);
                    if (N(4)==0) Dot(u-1,y+i,Lichen[5]);
                }
                Dot(u,y+length,Lichen[6]);
            }

            private void Cushion(int x,int y,int radius,int height,bool back=false)
            {
                // Individual moss pillows form a broken edge. Deep shade below,
                // small terraces of lime and straw catching the light above.
                for (int dx=-radius;dx<=radius;dx++)
                {
                    int rise=(int)(height*Math.Sqrt(1-dx*dx/(float)(radius*radius)));
                    int peak=y-rise-N(3), bottom=y+rise/3+N(2);
                    for (int v=bottom;v>=peak;v--)
                    {
                        int d=v-peak;
                        int value=v>=bottom-1 ? 0 : v>=y ? 1 : d<2 ? 5 : d<=rise/2 ? 4 : 2;
                        if (d==0 && dx<=0) value+=1;
                        if (N(5)==0) value+=1;
                        Dot(x+dx,v,Lichen[Math.Max(0,back?value-2:value)]);
                    }
                    if (!back && N(5)==0) Dot(x+dx,peak-1,Lichen[6+N(2)]);
                    if (N(5)==0) Beard(x+dx,bottom-1,3+N(back?5:11));
                }
            }

            private void Brackets(int x,int y,int side)
            {
                for (int k=0;k<3;k++)
                {
                    int w=4+N(3)-k, a=x+side*(k%2)-(side<0?w:0), b=y+k*4;
                    Span(a,b,w,Bark[1]);
                    Span(a-1,b-1,w+1,dusk?0xc86243:0xe57839);
                    Span(a,b-2,w-1,dusk?0x884240:0xa63b22);
                    Span(a,b-1,w-2,Bark[7]);
                    Dot(a,b-2,Bark[6]);
                }
            }

            private void SeparateBack(int dest)
            {
                for (int col=0;col<3;col++)
                {
                    int src=frame+3+col, dst=page+dest+col;
                    for (int row=0;row<H;row++)
                    {
                        int from=(src/Columns*H+row)*Width+src%Columns*W;
                        int to=(dst/Columns*H+row)*Width+dst%Columns*W;
                        Array.Copy(pixels,from,pixels,to,W);
                        Array.Clear(pixels,from,W);
                    }
                }
            }

            // Six postures of the same dead timber. Broken leaders, exposed
            // splinters and bracket fungi keep it distinct from a living tree.
            private void Tree(int shape)
            {
                int bend=shape switch { 0=>20, 1=>27, 2=>18, 3=>29, 4=>22, _=>27 };
                int top=shape switch { 0=>25, 1=>23, 2=>16, 3=>22, 4=>29, _=>18 };
                int fork=shape==3 ? 20 : shape==5 ? 15 : 12;
                int branch=shape==3 ? 9 : shape==5 ? 35 : 31;
                int left=shape==0 ? 28 : shape==5 ? 34 : 22;
                Bough(top,35,branch,fork,5,2,true);
                Bough(branch,fork,branch-4,fork-8,2,1,true);
                Bough(branch,fork,branch+6,fork-6,2,1,true);
                Bough(top,34,11,left,5,3,true);
                Bough(11,left,4,left-11,3,1,true);
                Bough(6,left-8,1,left-8,1.6f,.8f,true);
                Bough(11,left,14,left-11,2,1,true);
                Bough(13,left-9,10,left-13,1.5f,.8f,true);
                Cushion(12,left+3,10,7,true);
                Cushion(33,31,11,7,true);
                Bough(top,35,top+1,23,6,4);
                Snapped(top+1,23,shape%2==0?-1:1);
                Bough(top,35,36,29,5,3);
                Bough(36,29,42,18,3,1.4f);
                Bough(40,22,46,19,1.6f,1);
                Bough(36,29,33,18,2,1);
                if (shape==0 || shape==4)
                {
                    Cushion(35,23,11,8); Cushion(29,16,9,7);
                    Cushion(19,21,11,8); Cushion(11,29,10,8);
                    Beard(6,30,15); Beard(39,24,13);
                }
                else if (shape==5 || shape==1)
                {
                    Cushion(34,27,12,8); Cushion(29,23,7,5);
                    Cushion(10,left,8,5); Beard(42,28,13);
                    Snapped(top+1,21,-1);
                }
                else
                {
                    Cushion(12,21,10,9); Cushion(15,14,8,5);
                    Cushion(37,31,9,4); Beard(6,23,15);
                    Bough(top,28,26,19,4,3);
                    Snapped(26,19,1);
                }
                // Distant roots and a split above the hollow.
                Bough(23,60,10,60,4,1.2f,true);
                Bough(27,61,40,57,4,1.1f,true);
                Bole(top,bend);
                // The middle band contains both a solid trunk and hanging
                // limbs. Keep the far wood behind walkers, then finish the
                // facing branches on transparent tiles above them.
                SeparateBack(RearWood+shape*3);
                Bough(top,36,12,32,4,2);
                Bough(12,32,5,28,2,1);
                int side=shape==3?-1:1;
                Bough(bend+side*3,44,bend+side*11,38,3.5f,2);
                Bough(bend+side*11,38,bend+side*15,39,2,.9f);
                Cushion(top-6,32,7,4);
                Cushion(bend+side*10,38,6,3); Beard(bend+side*12,39,8);
                Brackets(bend-side*4,46,-side);
                if (shape==5 || shape==2) Brackets(top+3,27,1);

                Bough(22,57,15,64,4.5f,3);
                Bough(15,64,4,67,3,1);
                Bough(25,58,32,64,4,3);
                Bough(32,64,41,68,3,1);
                Bough(22,62,18,70,3.5f,1);
                Bough(25,60,27,69,3,1);
                Bough(27,68,32,70,1.5f,.8f);
                Cushion(17,60,5,3);
                for (int k=0;k<20;k++)
                {
                    int x=6+N(36), y=65+N(6);
                    if (x>17 && x<30 && k%3!=0) continue;
                    int tip=x+N(5)-2, h=2+N(5);
                    Stroke(x,y,tip,y-h,Lichen[1],2);
                    Stroke(x,y-1,tip,y-h,Lichen[4+N(2)]);
                    Dot(tip,y-h,Lichen[6]);
                }
            }
        }
    }
}
