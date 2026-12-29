using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SaintsLaceArt
    {
        // Curves in 16x24 sprite pixels, measured from the feet. Each vein
        // knows when its parent reaches the fork, including the return loops.
        enum Thread { Stem, Rib, Silk, Bud, Pearl, Stitch }
        readonly struct Knot
        {
            internal readonly Vector2 At;
            internal readonly float Reach;
            internal readonly Thread Kind;
            internal Knot(Vector2 at, float reach, Thread kind) { At=at; Reach=reach; Kind=kind; }
        }

        static readonly Vector2[] tips = { new(0,-34), new(22,-15), new(0,13), new(-22,-15) };
        static readonly List<Knot>[] fans = { Fan(0), Fan(1), Fan(2), Fan(3) };

        static List<Knot> Fan(int section)
        {
            var ink = new List<Knot>(160);
            int side = section==3 ? -1 : 1;
            Vector2 Point(float x,float y) => new(side*x,y);
            void Dot(int x,int y,float age,Thread kind) => ink.Add(new Knot(Point(x,y),age,kind));
            void Arc(Thread kind,float a,float b,Vector2 from,Vector2 mid,Vector2 to)
            {
                int n=CeilToInt((Vector2.Distance(from,mid)+Vector2.Distance(mid,to))*1.45f);
                var last=Vector2.negativeInfinity;
                for (int j=0; j<=n; j++)
                {
                    float u=j/(float)n;
                    var v=from*((1-u)*(1-u))+mid*(2*u*(1-u))+to*(u*u);
                    var p=Point(Round(v.x),Round(v.y));
                    if (p!=last) ink.Add(new Knot(p,Lerp(a,b,u),kind));
                    last=p;
                }
            }

            // A split hypha tapers into pairs of miniature fronds.
            void Fork(Vector2 p,Vector2 d,float age,int depth)
            {
                Vector2 q=p+d, normal=new(-d.y,d.x);
                Arc(depth>0 ? Thread.Rib : Thread.Silk,age,age+.12f,p,p+d*.6f+normal*.2f,q);
                if (depth==0) return;
                Fork(q,d*.48f+normal*.62f,age+.12f,depth-1);
                Fork(q,d*.64f-normal*.47f,age+.12f,depth-1);
            }
            if (section==0)
            {
                Arc(Thread.Stem,.28f,.95f,new(0,-16),new(-1,-25),new(0,-34));
                for (side=-1; side<=1; side+=2)
                {
                    Arc(Thread.Stem,0,.52f,new(5,-8),new(11,-19),new(5,-23));
                    Arc(Thread.Rib,.52f,.94f,new(5,-23),new(0,-27),new(0,-34));
                    Arc(Thread.Rib,.40f,.83f,new(7,-19),new(12,-21),new(10,-28));
                    Arc(Thread.Silk,.52f,.94f,new(5,-23),new(10,-23),new(10,-28));
                    Arc(Thread.Silk,.46f,.8f,new(0,-21),new(6,-24),new(5,-30));
                    Fork(new(7,-20),new(4,-3),.49f,1);
                    Fork(new(0,-27),new(3,-4),.62f,1);
                    Dot(10,-28,.86f,Thread.Bud);
                    Dot(5,-30,.84f,Thread.Bud);
                    Dot(3,-24,.63f,Thread.Silk);
                }
                side=1;
            }
            else if (section==2)
            {
                for (side=-1; side<=1; side+=2)
                {
                    Arc(Thread.Stem,0,.56f,new(1,-1),new(10,1),new(14,6));
                    Arc(Thread.Rib,.56f,.95f,new(14,6),new(7,5),new(6,11));
                    Arc(Thread.Rib,.12f,.76f,new(4,0),new(9,7),new(1,9));
                    Arc(Thread.Silk,.32f,.87f,new(6,4),new(2,12),new(9,11));
                    Arc(Thread.Silk,.38f,.76f,new(1,5),new(2,7),new(6,6));
                    Arc(Thread.Silk,.42f,.79f,new(10,3),new(15,0),new(19,3));
                    Fork(new(10,6),new(3,3),.59f,2);
                    Dot(6,11,.96f,Thread.Bud);
                    Dot(14,6,.72f,Thread.Bud);
                    Dot(19,3,.84f,Thread.Bud);
                    Arc(Thread.Stitch,.04f,.45f,new(1,-3),new(4,-1),new(6,-4));
                }
                side=1;
                Arc(Thread.Stem,.08f,.95f,new(0,1),new(2,5),new(0,13));
            }
            else
            {
                Arc(Thread.Stem,0,.94f,new(4,-3),new(18,-5),new(22,-15));
                Arc(Thread.Rib,.25f,.92f,new(9,-4),new(8,-13),new(17,-21));
                Arc(Thread.Silk,.43f,.92f,new(14,-7),new(19,-15),new(17,-21));
                Arc(Thread.Rib,.39f,.96f,new(12,-7),new(12,-16),new(22,-15));
                Arc(Thread.Silk,.35f,.82f,new(10,-5),new(17,-1),new(23,-7));
                Arc(Thread.Rib,.64f,.86f,new(18,-10),new(18,-6),new(23,-7));
                Arc(Thread.Silk,.18f,.76f,new(7,-4),new(7,1),new(16,-1));
                Fork(new(10,-11),new(1,-5),.48f,2);
                Fork(new(16,-4),new(4,1),.61f,1);
                Dot(17,-21,.96f,Thread.Bud);
                Dot(23,-7,.89f,Thread.Bud);
                Dot(16,-1,.77f,Thread.Bud);
                Arc(Thread.Stitch,0,.44f,new(1,-6),new(4,-7),new(6,-11));
                Dot(5,-9,.35f,Thread.Stitch);
            }
            ink.Add(new Knot(tips[section],1,Thread.Pearl));
            return ink;
        }

        void Pixel(WeatherPixels layer,Vector2 p,int rgb,float a=1)
        {
            int x=RoundToInt(p.x), y=RoundToInt(p.y);
            if (a<=.02f || (uint)x>=Zone.Width*16u || (uint)y>=Zone.Height*24u ||
                zone.GetCell(x/16,y/24) is not { IsVisible:true, Explored:true }) return;
            layer.Rect(x,y,1,1,WeatherPixels.Ink(rgb,a));
        }

        void Draw(Ward w,Vector2 feet)
        {
            bool reduced=SpellFxSettings.Mode==SpellFxMode.Reduced;
            float fade=w.Wilt<0 ? 0 : Clamp01((now-w.Wilt)/.62f);
            float cast=now-w.CastAt;
            if (cast<.44f)
            {
                for (int i=0; i<12; i++)
                {
                    float t=cast/.44f;
                    float a=i*PI/6+t*.65f;
                    var p=feet+new Vector2(Cos(a)*13*t,Sin(a)*5*t);
                    Pixel(front,p,0xffeb9c,Sin(PI*t));
                }
            }
            for (int i=0; i<4; i++)
            {
                float cut=now-w.Torn[i];
                bool alive=(w.Mask & (1<<i))!=0;
                float age=now-w.Born[i];
                bool breaking=cut<.42f && (!alive || age<0);
                float fold=w.FatalAt != null && !breaking ? SmoothStep(0,1,fade*1.5f) : 0;
                if (breaking || alive && age>=0)
                    DrawFan(i,feet,age,breaking ? cut : -1,fade,w.Repair[i],reduced,fold);
                if (cut<.65f) Scatter(i,feet,cut,reduced);
                if (alive && w.Repair[i] && age>=0 && age<.35f) Mend(i,feet,age);
            }
        }

        void DrawFan(int index,Vector2 feet,float age,float cut,float wilt,bool repair,bool reduced,float fold)
        {
            float growth=cut>=0 ? 2 : age/(repair ? .79f : .60f);
            float sway=Sin(2.1f*now+1.24f*index);
            // Draw all underpainting first. Veins share pixels at each fork.
            for (int pass=0; pass<2; pass++)
            foreach (var k in fans[index])
            {
                if (reduced && k.Kind==Thread.Silk) continue;
                float t=growth-k.Reach;
                if (t<0) continue;
                float opacity=1-Clamp01((wilt-(1-k.Reach)*.74f)*4);
                // On a fatal tear the remaining fans fold into the seam
                // before their light goes out. The struck fan flies free.
                if (fold>0) opacity=1-Clamp01((wilt-.55f+.19f*k.Reach)*2.3f);
                if (opacity<=0) continue;
                bool bud=k.Kind==Thread.Bud || k.Kind==Thread.Pearl;
                var layer=k.Kind==Thread.Stitch ? front : back;
                var p=feet+k.At;
                if (fold>0)
                {
                    p.x-=k.At.x*fold*.9f;
                    p.y-=(k.At.y+4)*fold;
                }
                if (cut>=0)
                {
                    // The tear runs from the impact back to the seam. Droplets
                    // of light lift off the broken ends before they fall away.
                    float split=Clamp01((cut-.06f-(1-k.Reach)*.105f)*5);
                    opacity=1-split;
                    if (opacity<=0) continue;
                    p+=new Vector2(Sign(k.At.x)*split*2,-split*4);
                }
                else if (t<.14f)
                    p+=(k.At-new Vector2(0,-5))*(-.085f*(1-t/.14f));
                if (!reduced && k.Reach>.7f) p.y+=sway*(k.Reach-.7f)*2.4f;
                if (pass==0)
                {
                    if (k.Kind!=Thread.Silk) Pixel(layer,p+Vector2.up,0x412344,opacity*.82f);
                    if (k.Kind==Thread.Stem) Pixel(layer,p+Vector2.right,0x593052,.66f*opacity);
                    continue;
                }
                float shimmer=Cos(2*PI*(now*.56f-k.Reach*.92f-index*.24f));
                int color=k.Kind switch
                {
                    Thread.Silk => 0xe49eea,
                    Thread.Rib => 0xffd5cb,
                    Thread.Stitch => 0xffe3a1,
                    _ => 0xffefbb
                };
                if (cut>=0)
                {
                    color=cut<.085f ? 0xfffceb : 0xff83a3;
                    if (k.Kind==Thread.Stem || bud) layer=front;
                }
                else if (wilt>0) color=0xb892c1;
                else if (t<.22f)
                {
                    color=repair ? 0x84ffd0 : 0xfffdda;
                    if (repair && k.Kind==Thread.Stem) layer=front;
                }
                else if (shimmer>.94f) color=0xb6ffdf;
                if (k.Kind==Thread.Silk && cut<0) opacity*=.78f;
                Pixel(layer,p,color,opacity);
                if (!bud) continue;
                bool pearl=k.Kind==Thread.Pearl;
                int gold=cut>=0 ? 0xffaa99 : 0xffb33e;
                Pixel(layer,p+Vector2.down,gold,opacity);
                if (pearl)
                {
                    // A small amber fruiting body marks each intact tip.
                    Pixel(layer,p+Vector2.left,0xe28649,opacity);
                    Pixel(layer,p+Vector2.right,0xe28649,opacity);
                    Pixel(layer,p+Vector2.up,0x94456f,opacity);
                    Pixel(layer,p+Vector2.left+Vector2.down,gold,opacity);
                    Pixel(layer,p+Vector2.right+Vector2.down,gold,opacity);
                    Pixel(layer,p+Vector2.down*2,0xffeda2,opacity);
                    Pixel(layer,p,0xfffee5,opacity);
                    if (shimmer>.93f) Pixel(layer,p+Vector2.down*3,0xfffad3,opacity);
                }
                if (reduced || cut>=0) continue;
                float f=Repeat(now*.67f+index*.53f+k.At.x*.37f+k.At.y*.127f,1);
                var mote=p+new Vector2(Sin(f*5+k.At.x)*2,-2-9*f);
                Pixel(front,mote,pearl ? 0xffecad : 0xc7ffed,Sin(f*PI)*opacity);
            }
        }

        // A repairing fan draws sap down its living neighbour and across
        // the wearer's seam before the smaller branches unfurl.
        void Mend(int index,Vector2 feet,float age)
        {
            var start=tips[(index+3)%4];
            float side=index is 0 or 3 ? -1 : 1;
            for (int j=0; j<8; j++)
            {
                float t=Clamp01((age-j*.014f)/.27f);
                var p=feet+Vector2.Lerp(start,new Vector2(side*6,-6),t);
                p.x+=side*Sin(t*PI)*6;
                Pixel(front,p,j<2 ? 0xf3ffe1 : 0x83ffce,Sin(t*PI));
            }
        }

        void Scatter(int index,Vector2 feet,float age,bool reduced)
        {
            var end=tips[index];
            var dir=(end+new Vector2(0,9)).normalized;
            var cross=new Vector2(dir.y,-dir.x);
            // The short flash sits where the weapon enters the weave.
            // It remains visible even with a creature on the adjacent tile.
            float flare=Clamp01(age/.21f);
            var seam=feet+new Vector2(0,-9)+dir*10;
            if (flare<1 && !reduced)
                for (int j=-1; j<=1; j++)
                for (int d=0; d<6; d++)
                {
                    var splinter=dir*(2-Abs(j)*3)+cross*(j*3);
                    var p=seam+splinter*(.15f*d+flare*1.75f);
                    Pixel(front,p+Vector2.up,0xa14557,1-flare);
                    Pixel(front,p,d<3 ? 0xffb14c : 0xfff6bc,1-flare*flare);
                }
            for (int j=0; j<(reduced ? 6 : 20); j++)
            {
                float t=Clamp01((age-.013f*(j%5))/(.35f+.05f*(j%6)));
                if (t<=0 || t>=1) continue;
                float fan=Sin(2.4f*j+index);
                float reach=(4+7*(j%4))*t*(2-t);
                var p=Vector2.Lerp(seam,feet+end,j%3*.5f)+cross*(fan*(1+reach*.8f))+dir*(reach*.48f);
                p.y+=t*(23*t-15-(j%3)*3);
                float opacity=1-t*t;
                Pixel(front,p,j%3==0 ? 0xffd365 : j%2==0 ? 0xf2ace3 : 0xfff6d5,opacity);
                if (j%3==0) Pixel(front,p+Vector2.up,0x984b71,opacity);
            }
        }
    }
}
