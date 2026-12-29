using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SharedWoundArt
    {
        // Native ground pixels, Y down. A branch remembers where it joins
        // the trunk and how long a signal needs to reach its growing tip.
        struct ThreadPixel
        {
            internal int X,Y;
            internal float Along,Branch;
            internal int Order;
            internal bool Bud;
        }

        static Vector2 Foot(Cell c) => new(c.X*16+8,c.Y*24+21-ArchwayArt.FootHeight(c));
        static Vector2 Cross(Vector2 v) => new(-v.y,v.x);

        // Geometry stays put between turns. Smaller forks inherit the tangent
        // of the parent and curl back towards it like a fruiting fan.
        static void Trace(Spoke s, Cell from, Cell to)
        {
            s.From=from; s.To=to;
            s.Ink.Clear();
            Vector2 a=Foot(from), b=Foot(to);
            Vector2 tangent=(b-a).normalized, side=Cross(tangent);
            float length=s.Length=(b-a).magnitude;
            uint seed=WeatherPixels.Mix((uint)(from.X*13+from.Y*987+to.X*31+to.Y*741));
            float Sample()
            {
                seed=WeatherPixels.Mix(seed+37);
                return (seed&65535)/65535f;
            }
            float curve=(Sample()>.5f ? -1 : 1)*Min(length*.115f,8);
            float phase=Sample()*PI*2;
            void Mark(Vector2 p, float u, float d, int order, bool bud)
            {
                int x=RoundToInt(p.x), y=RoundToInt(p.y);
                if (!bud && s.Ink.Count>0)
                {
                    var last=s.Ink[s.Ink.Count-1];
                    if (x==last.X && y==last.Y && order==last.Order) return;
                }
                s.Ink.Add(new ThreadPixel { X=x, Y=y, Along=u, Branch=d, Order=order, Bud=bud });
            }
            void Fork(Vector2 p, Vector2 v, int sign, float size, float u, float d, int order)
            {
                var dir=(v*(.56f+Sample()*.39f) + Cross(v)*sign*(.75f+Sample()*.45f)).normalized;
                int steps=Max(2,RoundToInt(size));
                float bend=sign*(.062f+Sample()*.12f);
                for (int i=1; i<=steps; i++)
                {
                    p+=dir;
                    dir=(dir-bend*Cross(dir)).normalized;
                    Mark(p,u,d+i,order,i==steps && (order==1 || Sample()<.48f));
                    if (order<3 && size>=5 && (i==steps/2 || i==steps*4/5))
                        Fork(p,dir,i==steps/2 ? sign : -sign,size*(.4f+.22f*Sample()),u,d+i,order+1);
                }
            }
            int count=CeilToInt(length*1.6f);
            int hand=Sample()>.5f ? 1 : -1;
            float split=4;
            for (int i=0; i<=count; i++)
            {
                float u=i/(float)count;
                float bow=Sin(PI*u);
                float distance=u*length;
                float arc=bow*(curve*Sin(PI*u+phase)+1.6f*Sin(distance*.22f+phase)+.38f*Sin(distance*.66f));
                var p=Vector2.Lerp(a,b,u)+side*arc;
                Mark(p,u,0,0,false);
                if (distance<split || distance>length-3) continue;
                float size=Min(16,length*.36f)*(.64f+.47f*Sample());
                Fork(p,tangent,hand,size,u,0,1);
                hand=-hand;
                split+=5.6f+Sample()*4.4f;
            }
        }

        void Pixel(WeatherPixels layer, int x, int y, int rgb, float alpha=1)
        {
            if (alpha<=.02f || (uint)x>=Zone.Width*16u || (uint)y>=Zone.Height*24u ||
                !Seen(zone.GetCell(x/16,y/24))) return;
            layer.Rect(x,y,1,1,WeatherPixels.Ink(rgb,alpha));
        }

        void DrawThread(Spoke s)
        {
            float age=now-s.Born-.28f, pulseAge=now-s.Pulse;
            float fade=s.Fading<0 ? 0 : (now-s.Fading)/.55f;
            bool reduced=SpellFxSettings.Mode==SpellFxMode.Reduced;
            if (pulseAge>=0 && pulseAge<1) age=Max(age,1.6f);
            for (int layer=0; layer<2; ++layer)
            foreach (var px in s.Ink)
            {
                if (reduced && px.Order>1) continue;
                float life=age-s.Growth*px.Along-px.Branch*.014f;
                if (life<0) continue;
                int x=px.X, y=px.Y;
                int hash=(x*41+y*61)&63;
                float dark=Clamp01((fade-.68f*(1-px.Along)+.01f*px.Branch)*2.5f);
                float a=(1-dark)*(px.Order==0 ? 1 : px.Order==1 ? .82f : .60f);
                if (layer==0)
                {
                    if (px.Order<=1) Pixel(mat,x,y+1,0x351932,.69f*a);
                    if (px.Order==0) Pixel(mat,x+1,y,0x43223c,.64f*a);
                    continue;
                }
                float lag=pulseAge-s.Transit*(s.Reverse ? 1-px.Along : px.Along)-px.Branch*.007f;
                float beat=Cos(2*PI*(now*.62f-px.Along*1.2f-px.Branch*.037f));
                bool hot=lag>=-.016f && lag<.43f;
                int ink=px.Order switch
                {
                    0 => hash<23 ? 0xe0b576 : 0xffe3a9,
                    1 => hash<18 ? 0xb38285 : 0xe6bf96,
                    _ => hash<24 ? 0xd396c4 : 0xeee5c1
                };
                if (dark>0) ink=0xa875ae;
                else if (hot)
                {
                    ink=lag<.038f ? 0xffe6ac : lag<.088f ? 0xff6335 : lag<.29f ? 0xfa132e : 0xac1c40;
                    a=1;
                    if (px.Order==0)
                    {
                        Pixel(mat,x,y+1,0x650b27,1-lag);
                        Pixel(mat,x,y-1,0xff1335,1-lag*2.4f);
                    }
                }
                else if (life<.09f || beat>.952f) { ink=0xafffd4; a=1; }
                else if (px.Bud) { ink=beat>0 ? 0xabedb6 : 0xe0a2f0; a=.97f; }
                Pixel(mat,x,y,ink,a);
                if (!px.Bud || reduced) continue;
                if (px.Order==1) Pixel(mat,x+1,y-1,hot ? 0xfd5267 : 0xe6aafa,a*.85f);
                // Only a few tips sporulate at once. A severed tip releases
                // its last mote and leaves the ground below it untouched.
                float u=fade>0 ? dark : Repeat(now*.52f+hash*.13f,1);
                if (fade<=0 && (hash%5!=0 || u>.66f)) continue;
                float t=fade>0 ? u : u/.66f;
                Pixel(motes,x+RoundToInt(Sin(t*6+hash)*2),y-RoundToInt(t*9),
                    hot ? 0xff7054 : fade>0 ? 0xc393cf : 0xbdffcf,.86f*Sin(t*PI));
            }
        }

        void DrawEnd(Spoke s, bool root)
        {
            Vector2 p=Foot(root ? s.From : s.To);
            int x=(int)p.x,y=(int)p.y;
            float age=now-s.Born-(root ? 0 : s.Growth+.28f);
            if (root && age<.29f)
            {
                float t=Clamp01(age/.28f);
                int h=RoundToInt(24*(1-t*t));
                x+=RoundToInt(Sin(t*PI*2)*3);
                Pixel(motes,x-1,y-h+1,0x773989);
                Pixel(motes,x,y-h-2,0xb997ef,.65f);
                Pixel(motes,x-1,y-h,0xe49fe9);
                Pixel(motes,x,y-h,0xffffcf);
                Pixel(motes,x,y-h-1,0xc3ffb1);
                Pixel(motes,x+1,y-h,0xdca0e9);
                return;
            }
            if (age<0) return;
            float a=s.Fading<0 ? 1 : Clamp01(1-(now-s.Fading)*2);
            float spread=SmoothStep(0,1,age/.24f);
            for (int i=0; i<8; i++)
            {
                float offset=i*.7854f+.15f*Sin(i+now*2);
                float r=(4+i%3+Sin(now*3+i)*.55f)*spread;
                int dx=RoundToInt(Cos(offset)*r),dy=RoundToInt(Sin(offset)*r*.45f);
                Pixel(mat,x+dx,y+dy+1,0x672d53,a);
                Pixel(mat,x+dx,y+dy,i%2==0 ? 0xbeffce : 0xf1c494,a);
                float t=Repeat(now*.6f+i*.618f+x*.1f,1);
                if (i%2!=0 || SpellFxSettings.Mode==SpellFxMode.Reduced) continue;
                int sx=x+RoundToInt((i<4 ? 1 : -1)*(5+Sin(i+6*t)*2));
                int sy=y-RoundToInt(t*(14+i));
                Pixel(motes,sx,sy,i%4==0 ? 0xf0bafa : 0xc1ffd1,Sin(PI*t)*a*spread);
            }
        }

        void Burst(Cell at, float age)
        {
            Vector2 p=Foot(at);
            int drops = SpellFxSettings.Mode==SpellFxMode.Reduced ? 4 : 12;
            for (int i=0; i<drops; i++)
            {
                float t=Clamp01((age-.009f*(i%4))/.34f);
                int side=i%2==0 ? 1 : -1;
                float r=(3+i%5)*t*(2-t);
                int x=(int)p.x+side*RoundToInt(2+r);
                int y=(int)p.y-RoundToInt(3+4*t*(1-t)*(4+i%6));
                Pixel(motes,x,y+1,0x791638,1-t);
                Pixel(motes,x,y,t<.22f ? 0xffe7a5 : 0xff414c,1-t*t);
            }
        }
    }
}
