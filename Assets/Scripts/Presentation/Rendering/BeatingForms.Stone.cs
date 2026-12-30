using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Core=0x544362, Violet=0x83799c, Mist=0xc4bfd1,
            Sugar=0xf6e7d6, Glint=0xfffef1, Mint=0xb2e0db;

        // The hard crystal has an oblique cleavage face and a glass edge.
        // Spent sockets and brine flakes never borrow this vertical glint.
        void Prism(int x,int y,int h,int w,int lean)
        {
            int a=x+lean,b=y-h;
            Plane(Core,x-w,y-1,a-w,b+3,a,b,a+w,b+2,x+w,y,x,y+1);
            if(w>=2)
            {
                Plane(Violet,x,y,a,b+2,a+w-1,b+3,x+w-1,y-1);
                Plane(Sugar,x-w+1,y-2,a-w+1,b+3,a,b+1,x,y-1);
                Line(a-w+1,b+3,a,b+1,Glint);
                Line(a,b+1,a+w-1,b+2,Mint);
                Line(a,b+2,x,y-3,Glint);
                Line(x+1,y-4,x+w-1,y-6,Mist);
                Line(a-w+1,b+5,x-w+1,y-2,Mist);
                P(x-1,y-3,Mint);
            }
            else Line(a,b+2,x,y-1,Sugar);
        }

        internal void Vein(int variation)
        {
            Clear();
            Plane(Core,0,19,6,17,14,18,15,20,12,22,3,22,0,21);
            Row(3,21,10,Violet);Row(7,21,3,Mist);
            bool left=(variation&1)==0;
            if (left)
            {
                Prism(11,18,11+(variation>>1)*2,2,1);
                Prism(6,19,17,3,1);
                Prism(3,20,7,2,-1);
                Prism(10,20,6,2,-1);
            }
            else
            {
                Prism(4,18,11,2,-2);
                Prism(9,20,18-(variation>>1),3,-1);
                Prism(12,20,8,2,1);
                Prism(6,20,5,1,0);
            }
            P(1,19,Mist); P(4,21,Sugar); P(7,20,Glint); P(14,20,Mint);
        }

        const int Basalt=0x4a2b3a, Iron=0x723a46, Rust=0xa45349,
            Sun=0xd87952, Flame=0xf4a95a, Rim=0xffd487;
        internal void Ventifact(int v)
        {
            Clear();
            switch(v)
            {
                case 1: Knuckle(); return;
                case 3: WindTable(); return;
                case 4: Lamina(); return;
                case 5: SplitFin(); return;
                case 6: Notch(); return;
                case 7: Plough(); return;
            }
            bool split=v==2;
            int cut=split?3:5;
            int tip=split?15:14;
            // Undercut facets in a shared prevailing direction. The heavier
            // foot and the second, lower break hold the stone to its square.
            Plane(Basalt,0,19,1,14,5,10,tip-2,cut+1,tip,cut,tip-1,cut+6,11,14,12,17,15,19,14,21,3,22);
            Plane(Iron,2,19,2,15,tip-2,cut+5,10,15,10,17,6,20);
            Plane(Rust,1,17,4,12,tip-1,cut+1,tip-2,cut+4,10,12,4,18);
            Plane(Sun,1,15,5,10,tip-1,cut+1,12,cut+4,7,13,5,13);
            Line(2,14,6,10,Flame);Line(6,10,tip-1,cut+1,Flame);
            Line(tip-4,cut+2,tip-1,cut+1,Rim);
            Line(4,16,tip-3,cut+5,Basalt);
            Line(6,16,tip-3,cut+6,Iron);
            if (split)
            {
                Plane(Basalt,0,18,3,13,8,7,9,11,6,16,2,20);
                Plane(Rust,1,17,7,9,6,13,2,18);
                Line(1,16,6,10,Flame);
            }
            Plane(Basalt,5,21,10,16,15,15,13,20,10,21);
            Plane(Rust,7,20,10,17,14,16,12,19);
            Line(8,19,13,16,Sun);
            P(10,17,Flame); P(14,20,Iron);
            Row(2,20,3,Rust); P(2,19,Flame);
        }

        internal void Flute(int v)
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

        internal void Tuft(int v)
        {
            Clear();
            if(v is 1 or 3 or 4 or 6 or 7 or 9 or 10 or 11) { Fan(v); return; }
            int h=6+v%4, tilt=v/4;
            // Dark interstices, bent straw and a pale awn at the away end.
            // Low stalks radiate from the same rooted clump in every pose.
            Row(4,21,7,Iron);
            for (int i=0;i<6;i++)
            {
                int x=i*3, y=h+(i==0?5:i==5?9:i==4?5:i==1?2:i==3?4:1);
                if (i==1 && tilt==2) y+=5;
                if (i==2 && tilt==1) y+=3;
                int b=6+i/2, top=Math.Max(0,x-tilt);
                int elbow=(top+b*2)/3;
                Line(b,20,elbow+1,y+4,Basalt);
                Line(elbow+1,y+4,top,y+1,Iron);
                Line(b-1,20,elbow,y+4,0xa35739);
                Line(elbow,y+4,top,y+1,0xd28b41);
                if(i==0 || i==2 || i==4)
                {
                    Line(elbow,y+3,top,y,Flame);
                    Line(elbow-1,y+2,top,y,Flax);
                    P(top,y,0xffde8a);
                }
            }
            Line(7,21,3,17,Basalt);Line(7,19,4,16,0xe89940);
            Line(8,20,11,15,Iron);Line(8,19,11,14,Flame);
            Line(7,20,2,19,Sun);P(1,18,Flax);
            Line(9,20,14,18,Rust);Row(12,18,3,Tallow);
            P(8,20,Basalt);P(6,19,Iron);
        }
    }
}
