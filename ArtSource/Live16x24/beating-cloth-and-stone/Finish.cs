using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        void Proposal(int r,int i)
        {
            // Each group shares the native footprint. Develop three of the
            // constructions to actual clusters on the same warm floor.
            Clear();
            switch (r)
            {
                case 0:
                    if (i==1) { Indigo(0);break; }
                    Peg(7,14,51,1); Peg(40,14,51,46);
                    for(int x=6;x<=41;x++)
                    {
                        int u=x-6;
                        int lift=i==0?(int)Math.Round(Math.Sin(Math.PI*u/35)*5):0;
                        int end=i==0?34+lift:31+Math.Max(0,9-Math.Min(u,35-u))*2;
                        for(int y=19+lift;y<=end;y++)
                        {
                            int t=y-lift-19;
                            int c=y==end || t==0?Prune:t==1?Iris:t==2?Navy:t==3?Blue:y>=end-2?Navy:
                                i==2 && (u<6 || u>31)?Patch:(x+t)%15<4?Navy:Blue;
                            if (y==end-2 && x%4==1)c=Flax;
                            if (u>10 && u<17 && t>6 && t<12)c=Patch;
                            if (u==11 && t==8)c=Stitch;
                            P(x,y,c);
                        }
                        if (i==0 && u%5==2) { Rect(x,end,1,3,Navy);P(x,end+3,Tallow); }
                    }
                    if(i==2)
                    {
                        Line(4,19,43,19,Soot);Line(4,20,43,20,Tallow);
                        Line(3,32,43,32,Navy);Line(3,31,43,31,Iris);
                        for(int u=0;u<4;u++) Row(10+u*8,33,2,Tallow);
                    }
                    Tie(7,19);Tie(40,19);
                    break;
                case 1:
                    if (i==0) Vein(1);
                    if (i==1) { Prism(5,20,15,3,7); Prism(10,20,6,2,2); Prism(3,20,7,2,-2); }
                    if (i==2) { Prism(2,19,10,2,0); Prism(7,20,19,2,0); Prism(12,20,15,2,1); }
                    break;
                case 2:
                    if (i==0) { Ventifact(0);break; }
                    Bluffs(i==1?3:4);
                    if (i==1)
                    {
                        Plane(Rust,3,18,6,7,13,7,13,10,9,13,10,19);
                        Plane(Iron,6,20,8,12,10,12,9,18);
                        Line(5,11,13,9,Basalt);
                        Line(4,12,7,7,Sun);Row(7,7,6,Flame);
                    }
                    else
                    {
                        Plane(Rust,2,13,5,10,14,9,8,13);
                        Line(2,12,5,10,Sun);Line(5,10,14,9,Flame);
                        Plane(Iron,3,19,5,15,8,16,11,19,8,20);
                        Line(3,19,10,18,Sun);
                    }
                    Row(2,21,9,Iron);P(3,20,Flame);break;
                case 3:
                    if(i==1) { Tuft(1);break; }
                    if(i==0)
                    {
                        Fronds(0);Line(7,20,1,11,Flame);Line(6,17,7,7,Sun);
                        Line(8,18,13,9,Tallow);Line(3,14,1,10,Flax);
                        Line(7,15,8,10,Flax);Line(8,21,12,15,Rust);
                    }
                    else
                    {
                        Fronds(4);Line(1,11,5,18,Flame);Line(0,14,6,20,Sun);
                        Line(2,17,6,19,Tallow);Line(9,16,8,20,Flame);Line(7,21,13,19,Iron);
                        Row(3,20,4,Tallow);P(10,14,Flax);
                    }
                    break;
                case 4:
                    if(i==1) { Flute(0);break; }
                    Ruins(i==0?0:3);
                    Rect(3,18,9,2,Rust);Row(2,18,8,Flame);
                    if (i==0)
                    {
                        Rect(5,8,6,9,Iron);Rect(5,8,3,9,Sun);
                        Row(3,5,10,Tallow);Row(4,6,8,Rust);P(5,10,Flame);
                    }
                    else
                    {
                        Plane(Rust,4,17,6,13,14,4,12,13,8,17);
                        Line(3,12,7,14,Sun);Line(7,13,13,5,Flame);
                        Line(6,16,12,10,Iron);
                    }
                    break;
            }
        }
        // Retain the forked proposal only for the original comparison.
        void Flute(int v)
        {
            Clear();
            // A broken member with an older flaring collar. A broad plinth,
            // a narrow shaft, then two spurs where the grain has split.
            Rect(1,18,14,4,Basalt); Rect(2,17,12,3,Iron);
            Row(2,18,10,Sun);Row(2,19,7,Rust);Row(3,20,9,Basalt);
            Rect(3,15,10,3,Basalt);Row(4,15,8,Tallow);Row(4,16,6,Rust);
            int y=(v&1)==0 ? 2 : 5;
            Plane(Basalt,4,15,4,y+5,2,y+1,4,y,9,y+4,12,y+2,10,11,11,15);
            Plane(Rust,5,14,5,y+5,3,y+2,9,y+5,11,y+4,9,10,10,14);
            Line(5,y+5,5,14,Sun);Line(6,y+6,6,13,Flame);
            Line(8,y+6,8,13,Iron);Line(9,y+5,9,12,Basalt);
            Line(3,y+1,9,y+5,Tallow);Line(9,y+5,11,y+3,Sun);
            P(4,y+1,Flax);P(5,y+2,Flax);
            Row(4,13,5,Tallow);Row(4,14,6,Iron);
            if(v>=2)
            {
                Line(7,9,8,11,Basalt);Line(8,11,5,14,Basalt);
                Line(7,11,5,13,Tallow);
                Row(11,20,4,Rust);Row(12,19,2,Tallow);
            }
        }

        int ConvertTone(int c,int channel)
        {
            if (c==0 || channel==0) return c;
            if (channel==1) return S;
            int l=((c>>16)*3+(c>>8&255)*6+(c&255))/10;
            if (channel==2) return l<75?0x31263a:l<155?0x947075:0xffe5b0;
            return l*0x10101;
        }

        void Blit(int[] target,int w,int cx,int y,int mode)
        {
            for (int v=0;v<height;v++)
            for (int u=0;u<width;u++)
            {
                int c=ConvertTone(Pixels[v*width+u],mode);
                if(c>0) target[(v+y)*w+cx-width/2+u]=c;
            }
        }
        static partial void More(string folder)
        {
            const int w=560,h=212;
            var pixels=new int[w*h];Array.Fill(pixels,0xe4ae85);
            for (int r=0;r<5;r++)
            for (int col=0;col<10;col++)
            {
                var image=r==0?new BeatingForms(48,72):new BeatingForms();
                image.Proposal(r,col%3);
                int mode=col==9?3:col<3?1:col<6?2:0;
                int x=col*56+28, y=r==0?0:34+r*36;
                if (col==9)
                {
                    image.Proposal(r,r==1||r==2?0:1);
                    for (int v=0;v<image.height;v++) Array.Fill(pixels,0xb8b8b8,(v+y)*w+x-26,52);
                }
                image.Blit(pixels,w,x,y,mode);
            }
            Write(Path.Combine(folder,"develop.ppm"),pixels,w,h);

            const int sw=188,sh=102;
            var cards=new int[sw*sh];Array.Fill(cards,0xe7a879);
            for (int i=0;i<3;i++)
            {
                var rig=new BeatingForms(48,72);
                rig.Indigo(i);
                rig.Blit(cards,sw,i*58+36,1,0);
            }
            for(int n=0;n<8;n++)
            {
                var sprite=new BeatingForms();
                if(n==0||n==5) sprite.Vein(n);
                if(n==1||n==4) sprite.Tuft(n);
                if(n==2||n==6) sprite.Ventifact(n);
                if(n==3||n==7) sprite.Flute(n);
                sprite.Blit(cards,sw,15+n*22,68,0);
            }
            Write(Path.Combine(folder,"lineup.ppm"),cards,sw,sh);
        }
    }
}
