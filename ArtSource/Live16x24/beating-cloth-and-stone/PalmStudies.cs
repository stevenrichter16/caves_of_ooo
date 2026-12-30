using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void PalmShapes(int v)
        {
            void Blade(int x,int y,int a,int b,int tip,int end,int w)
            {
                int k=tip>x?1:-1;
                Plane(S,x,y,a-w*k,b,a,b-1,a+w*k,b,tip,end,a,b+3,x,y+w);
            }
            void Stem(int x,int y)
            {
                Plane(S,19,45,x,y,x+3,y+1,26,44);
            }
            switch(v)
            {
                case 0: // broad fan, radial
                    Stem(23,30);
                    for(int i=-16;i<=16;i+=4)
                        Plane(S,23,31,21+i,6+i*i/21,26+i,4+i*i/21,24+i/2,25);
                    break;
                case 1: // low thorn rosette
                    for(int i=-21;i<=21;i+=6)
                        Plane(S,23,43,18+i/2,24+i*i/31,22+i,5+i*i/15,25+i/2,21+i*i/24,28,42);
                    break;
                case 2: // stilted, two heads
                    Stem(15,15); Stem(32,21);
                    foreach(var (x,y) in new[]{(15,15),(33,21)})
                    {
                        Blade(x,y,x-7,y-5,x-14,y+3,3);Blade(x,y,x+8,y-8,x+13,y+4,2);
                        Blade(x,y,x-8,y-1,x-12,y+13,3);Blade(x,y,x+9,y+1,x+9,y+11,3);
                        Blade(x,y,x-3,y-8,x-2,y-12,2);
                    }
                    break;
                case 3: // skirt, heavy old leaves draping down
                    Stem(21,18);
                    Plane(S,6,38,10,22,22,16,36,20,43,32,38,29,37,39,29,25,26,37,21,28,16,40,15,32);
                    Blade(21,18,8,12,1,23,4);
                    Blade(21,18,32,7,45,14,4);
                    Blade(21,18,16,6,9,4,3);
                    Blade(21,18,38,13,47,28,3);
                    break;
                case 4: // offset pinwheel
                    Stem(20,17);
                    Blade(20,17,12,7,4,11,4);
                    Blade(20,17,26,6,32,2,3);
                    Blade(20,17,35,9,43,17,4);
                    Blade(20,17,37,16,46,29,4);
                    Blade(20,17,34,21,36,39,4);
                    Blade(20,17,16,24,15,36,3);
                    Blade(20,17,8,16,1,26,3);
                    Blade(20,17,10,20,6,32,2);
                    break;
                default: // wind flag
                    Stem(28,21);
                    for(int i=0;i<4;i++)
                        Blade(29,21,16+i,5+7*i,3-i,7+9*i,3);
                    Blade(29,21,37,8,40,5,3); Blade(30,21,38,17,41,25,3);
                    break;
            }
        }

        static void StudyPalms(string folder)
        {
            const int w=330,h=54;
            var image=new int[w*h];
            Array.Fill(image,0xf1c492);
            for(int s=0;s<6;s++)
            {
                var f=new BeatingForms(48,48);
                f.PalmShapes(s);
                for(int y=0;y<48;y++)
                for(int x=0;x<48;x++)
                    if(f.Pixels[y*48+x]!=0)image[(y+3)*w+4+55*s+x]=S;
            }
            Write(Path.Combine(folder,"palms.ppm"),image,w,h);
            image=new int[3*h*3*h];
            Array.Fill(image,0xf1c492);
            for(int form=0;form<3;form++)
            {
                var f=new BeatingForms(48,48);
                f.Palm(form);
                for(int pass=0;pass<3;pass++)
                for(int y=0;y<48;y++)
                for(int x=0;x<48;x++)
                {
                    int c=f.Pixels[y*48+x];
                    if(c==0)continue;
                    int l=((c>>16)*3 + ((c>>8)&255)*6 + (c&255))/10;
                    image[(pass*h+y+3)*3*h+3+h*form+x]=pass switch
                    {
                        0=>S,1=>l<80 ? S : l<144?0x826572:0xf9e8b7,_=>c
                    };
                }
            }
            Write(Path.Combine(folder,"dates.ppm"),image,3*h,3*h);

            // Heavy trunk tilt, a downward recoil, then a low delayed
            // bend of the outer leaves. Compare against stationary roots.
            var strip=new int[8*h*3*h];
            Array.Fill(strip,0xf1c492);
            var palm=new BeatingForms(48,48);
            palm.Palm(0);
            for(int trial=0;trial<3;trial++)
            for(int step=0;step<8;step++)
            for(int y=0;y<48;y++)
            for(int x=0;x<48;x++)
            {
                double t=Math.PI*step/4, flex=Math.Clamp((39-y)/33d,0,1);
                double push=Math.Sin(t);
                int vx=trial switch
                {
                    0=>(int)Math.Round(flex*4*push),
                    1=>(int)Math.Round(2*push*flex),
                    _=>(int)Math.Round(2.7*Math.Sin(t-.8*flex)*flex*flex*(3-2*flex))
                };
                int vy=trial==1 ? (int)Math.Round(3*flex*Math.Sin(t-.65)):0;
                int u=x-vx, v=y-vy;
                if((uint)u>=48 || (uint)v>=48)continue;
                int ink=palm.Pixels[v*48+u];
                if(ink!=0)strip[(trial*h+y+3)*8*h+4+h*step+x]=ink;
            }
            Write(Path.Combine(folder,"frond-motion.ppm"),strip,8*h,3*h);
        }
    }
}
