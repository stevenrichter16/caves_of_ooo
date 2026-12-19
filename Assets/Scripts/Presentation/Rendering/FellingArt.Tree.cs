using System;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class FellingArt
    {
        static readonly int[] Wood={0x0d101c,0x1b1724,0x30202e,0x4b3037,0x6e4141,0x975646,0xc17a57,0xe6a477};
        static readonly int[] Green={0x080f1c,0x101c2e,0x142b3c,0x204153,0x355869,0x4f727a,0x799798,0xadc1b0};

        // Taper a rib along a cubic, lighting the same edge through each bend.
        // Coordinates are in stage pixels. Small side branches take the same
        // bark grooves as the bole, but lose the finest veins at their tips.
        void Rib(Plate p,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float width,float tip,int shade=0,bool sap=false)
        {
            int steps=(int)((Vector2.Distance(a,b)+Vector2.Distance(b,c)+Vector2.Distance(c,d))*2)+1;
            for(int i=0;i<=steps;i++)
            {
                float t=(float)i/steps,u=1-t;
                var pos=a*(u*u*u)+b*(3*t*u*u)+c*(3*t*t*u)+d*(t*t*t);
                var v=((b-a)*(u*u)+(c-b)*(2*t*u)+(d-c)*(t*t)).normalized;
                var normal=new Vector2(-v.y,v.x);
                float r=Mathf.Lerp(width,tip,t);
                float ridge=.36f+.12f*Mathf.Sin(t*9);
                for(float j=-r;j<=r;j+=.5f)
                {
                    float f=j/r;
                    float side=f*(normal.x>0?-1:1);
                    float g=side-ridge;
                    int tone=side<-.65f ? 1 : side<-.25f ? 2 : side<.12f ? 3 : side<.65f ? 5 : 4;
                    if (r>3)
                    {
                        if (Mathf.Abs(g)<.08f || Mathf.Abs(g+.88f)<.09f) tone-=2;
                        if (Mathf.Abs(g-.19f)<.08f || Mathf.Abs(g+.76f)<.08f) tone++;
                        if (!sap && N(15)==0) tone--;
                    }
                    int x=Mathf.RoundToInt(pos.x+j*normal.x),y=Mathf.RoundToInt(pos.y+j*normal.y);
                    if (sap)
                    {
                        if (r>2 && Mathf.Abs(g)*r<.63f && (t<.7f || N(3)==0))
                            p.Dot(x,y,t<.2f?0xffb286:0xed5139);
                    }
                    else p.Dot(x,y,Wood[r-Mathf.Abs(j)<.61f?0:Mathf.Clamp(tone+shade,1,7)]);
                }
            }
        }

        Sprite Roots()
        {
            var p=new Plate(288,160,144,80);
            // Worn footpath, flat slabs and scatter left between the roots.
            for(int i=0;i<1900;i++)
            {
                float a=N(6283)*.001f,r=.91f+N(23)*.01f;
                int x=(int)(r*76*Mathf.Cos(a)),y=-10+(int)(r*54*Mathf.Sin(a));
                p.Line(x,y,x+N(4),y,N(2)==0?0x281e22:0x855351,1,(byte)(40+N(55)));
            }
            // Fork some roots back into the circle. Vary the length and
            // height of the shoulders so they leave room around the cast.
            void Runner(int x,int y,int ex,int ey,int lift,int thickness)
            {
                int side=Math.Sign(ex);
                Rib(p,new(x,y),new(x+side*22,y+lift),new(ex-side*22,ey-lift),new(ex,ey),thickness,.65f,-1);
            }
            Runner(-38,7,-83,38,-3,3);
            Runner(32,9,74,45,-6,4);
            Runner(-5,0,-106,24,28,10);
            Runner(9,0,99,27,27,10);
            Runner(-7,-5,-59,2,18,8);
            Runner(10,-9,60,1,20,7);
            Runner(-48,-17,-87,-42,-15,3);
            Runner(42,-15,94,-41,-13,4);
            Runner(-16,-5,-88,-16,-29,6);
            Runner(13,-8,79,-20,-20,6);
            Runner(-16,-16,-50,-48,-4,5);
            Runner(12,-14,53,-50,-5,5);
            Runner(-1,-15,-12,-41,-12,5);
            for(int i=0;i<75;i++)
            {
                int side=N(2)*2-1,x=side*(22+N(81)),y=N(65)-39;
                p.Line(x,y,x+side*2,y+1,0x222431);
                p.Line(x,y+1,x+side,y+2,N(3)==0?0x916955:0x3f6263);
            }
            return p.Bake(owned,"Root web");
        }

        Sprite Foot()
        {
            var p=new Plate(150,67,75,46);
            for(int y=-21;y<=4;y++)
            {
                int w=21+Math.Max(0,-y-5)/2;
                for(int x=-w;x<=w;x++) p.Dot(x,y,Wood[1+N(3)]);
            }
            for(int i=-3;i<=3;i++)
            {
                float x=i*6;
                Rib(p,new(x,2),new(x,-19),new(x*2,-11),new(x*3.8f,-32+2*i*i),6,.5f);
            }
            return p.Bake(owned,"Buttresses");
        }

        Sprite Heartwood()
        {
            var p=new Plate(56,28,28,14);
            for(int y=-10;y<=10;y++)
            for(int x=-24;x<=24;x++)
            {
                float r=Mathf.Sqrt(x*x+6*y*y);
                if(r>23) continue;
                int grain=(int)(Mathf.Sqrt((x+3)*(x+3)+6*y*y)+Mathf.Sin(x*.7f+y)*.6f);
                p.Dot(x,y,r>21?Wood[1]:r>19?Wood[3]:grain%4==0?0x752f35:0xc5805e);
            }
            for(int i=0;i<8;i++)
            {
                int x=N(33)-16;
                p.Line(x,3,x+N(3),7+N(7),Wood[3],3);
                p.Line(x,3,x,6+N(6),Wood[7]);
            }
            return p.Bake(owned,"Riven heartwood");
        }

        Sprite Bole(bool sap)
        {
            var p=new Plate(264,190,132,12);
            void Limb(int x,int y,int bx,int by,int cx,int cy,int ex,int ey,float w,float tip,int shade=0)
                => Rib(p,new(x,y),new(bx,by),new(cx,cy),new(ex,ey),w,tip,shade,sap);

            // Old forks curve back into the crown, carrying long secondary
            // leaders. Leave windows of daylight through the lower branches.
            Limb(-5,40,-54,72,-41,112,-89,126,12,1,-1);
            Limb(-40,91,-73,98,-78,73,-114,97,6,.5f,-1);
            Limb(7,32,41,50,38,96,76,134,14,1,-1);
            Limb(45,92,65,98,94,85,106,117,6,.5f,-1);
            Limb(0,0,-16,58,26,95,-4,162,21,3);
            Limb(-4,87,-16,123,-55,103,-52,146,10,1);
            Limb(1,100,6,121,35,111,43,157,9,1);
            Limb(13,0,38,50,-37,57,-26,127,9,1);
            Limb(-12,0,-39,63,41,52,21,134,10,2);
            Limb(-6,22,-33,63,-77,26,-110,87,10,.9f);
            Limb(-65,51,-74,65,-59,69,-78,91,4,1);
            Limb(-91,65,-99,69,-114,60,-124,76,3,.5f);
            Limb(6,18,31,74,92,24,112,101,10,1);
            Limb(69,54,83,69,64,81,91,92,5,1);
            Limb(90,64,104,69,108,61,124,83,3,.5f);
            Limb(-18,0,-8,26,16,36,1,88,5,1);
            Limb(4,0,-24,40,-2,32,6,68,6,1);
            return p.Bake(owned,sap?"Living seams":"The Tree");
        }

        internal Sprite Pendant(int length)
        {
            var p=new Plate(8,length+9,4,length+8);
            int end=-length;
            p.Line(0,0,0,end,0x241927,2);
            p.Line(0,0,0,end,0x9f6244);
            p.Line(0,end,0,end-5,0x481f2b,3);
            p.Line(-2,end-3,2,end-3,0x69302b,2);
            p.Line(0,end,0,end-5,0xd34e2c);
            p.Line(-1,end-2,1,end-2,0xff8c4e);
            p.Line(0,end-2,0,end-4,0xffdfa2);
            p.Dot(0,end-7,0xf5875d);
            return p.Bake(owned,"Seed pod");
        }

        Sprite Scar(int count)
        {
            var p=new Plate(60,64,30,16);
            for(int x=-22;x<=22;x++)
            {
                int y=(int)(.008f*x*x)+((x+24)/4%2);
                int w=x<0 ? Math.Min(count,3) : Math.Max(0,count-3);
                int cut=(int)(w*(.72f+Mathf.Abs(x)/12f));
                p.Line(x,y-cut,x,y+cut,0x271325);
                if (cut>0) p.Dot(x,y-cut,0xc33122);
                if (cut>2) p.Line(x,y-1,x,y+2,0xfa5635);
                p.Dot(x,y,cut>0?0xffdfb6:0xcb7758);
            }
            for(int i=0;i<count;i++)
            {
                int x=i<3?-19+6*i:19-6*(i-3);
                int h=9+((i*13)%7)+count*3;
                for(int y=2;y<h;y++)
                {
                    x+=((y*13+7*i)%9-4)/2;
                    p.Dot(x-1,y,0xbc4621);
                    p.Dot(x,y,y<13?0xffb399:0xed4128);
                }
            }
            return p.Bake(owned,"Cut "+count);
        }

        Sprite Foliage(int form)
        {
            var p=new Plate(100,64,50,32);
            // Overlapping fans have lit upper planes and a ragged, shaded
            // underside. Place the lowest fans first so their rims stay dark.
            for(int j=0;j<43;j++)
            {
                int x=N(59)-29;
                int y=-13+j*26/43+N(8)-x*x/125;
                int r=5+N(9);
                for(int v=-r*2/3;v<=r*2/3;v++)
                {
                    int w=r-v*v*2/r+N(3);
                    for(int u=-w;u<=w;u++)
                    {
                        int k=(v*4-u)/r+2+(form%3)+(j>30?1:0);
                        if (N(4)==0) k+=N(3)-1;
                        if (Math.Abs(u)==w || v==-r*2/3) k=1;
                        p.Dot(x+u,y+v,Green[Mathf.Clamp(k,0,7)]);
                    }
                }
                for(int k=0;k<30;k++)
                {
                    int u=x+N(2*r)-r,v=y+N(r+4)-r/2-1;
                    int tone=Math.Clamp((v-y)*4/r+2+form%3,1,6);
                    int slope=N(2)*2-1;
                    p.Line(u,v,u+slope*2,v+1,Green[tone-1]);
                    p.Line(u,v+1,u+slope,v+2,Green[tone+1]);
                }
                if(j<13)
                {
                    int end=y-N(13)-4;
                    p.Line(x,y,x,end,Green[1]);
                    p.Line(x,end,x+1,end-1,Green[5]);
                }
            }
            return p.Bake(owned,"Crown spray "+form);
        }
    }
}
