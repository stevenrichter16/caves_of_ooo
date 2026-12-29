using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class MyceliumStrikeArt
    {
        readonly struct Palette
        {
            internal readonly int Shadow, Bark, Flesh, Light, Fruit;
            internal Palette(int shadow,int bark,int flesh,int light,int fruit)
                { Shadow=shadow; Bark=bark; Flesh=flesh; Light=light; Fruit=fruit; }
        }

        static Palette Colors(MyceliumKind kind) => kind switch
        {
            MyceliumKind.Sporefan => new(0x102d3b,0x177361,0x6befae,0xf6ffd0,0xccff56),
            MyceliumKind.Bloodroot => new(0x360d28,0x8f1139,0xfa2548,0xffbc9d,0xff5d78),
            MyceliumKind.ChoirCrown => new(0x4a2246,0xae6091,0xffd996,0xfffee0,0xffb72d),
            _ => new(0x291c47,0x714397,0xce89ff,0xf5e7ff,0x68faff)
        };

        void Dot(WeatherPixels layer,Vector2 at,int rgb,float alpha=1)
        {
            int x=RoundToInt(at.x), y=RoundToInt(at.y);
            if (alpha<=.018f || (uint)x>=Zone.Width*16u || (uint)y>=Zone.Height*24u ||
                !Seen(zone.GetCell(x/16,y/24))) return;
            layer.Rect(x,y,1,1,WeatherPixels.Ink(rgb,alpha));
        }

        void Paint(Colony c)
        {
            var ink=Colors(c.Kind);
            float t=c.Age;
            bool blood=c.Kind==MyceliumKind.Bloodroot;
            // A few hot filaments leave the actual edge at contact. Their
            // parent growth then moves behind the bodies and the blade.
            if (t<.23f)
            {
                var origin=c.Center+c.Edge;
                var normal=new Vector2(c.Forward.y,-c.Forward.x);
                for (int i=-2; i<=2; i++)
                {
                    if (reduced && Abs(i)>1) continue;
                    float u=Clamp01(t/.23f);
                    var d=normal*i*4+c.Forward*(8-Abs(i)*3);
                    for (int k=0; k<4; k++)
                    {
                        var p=origin+d*(u*(2-u)+k*.105f);
                        Dot(spores,p,k>1 ? ink.Light : ink.Fruit,1-u*u);
                    }
                }
            }
            // The branches open in sequence. A red sap pulse runs the
            // opposite way, drawing the feeding roots back into the cut.
            for (int pass=0; pass<=1; pass++)
            foreach (var v in c.Threads)
            {
                float age=t-v.Time;
                if (age<0 || reduced && v.Order>1) continue;
                float drain=blood ? .99f-v.Time*.69f : c.Lifetime-.65f+v.Time*.47f;
                float fade=Clamp01((t-drain)/.255f);
                if (fade>=1) continue;
                float a=(1-fade)*(v.Order>1 ? .78f : 1);
                var layer=v.Near && age<.26f ? spores : roots;
                var p=c.Center+v.P;
                if (c.Kind==MyceliumKind.Sporefan)
                    p.y+=Clamp01(age*4)*v.Time*Sin(v.P.x*.09f+age*7)*3;
                if (pass==0)
                {
                    if (v.Order<2)
                    {
                        Dot(layer,p+Vector2.up,ink.Shadow,a*.88f);
                        if (v.Order==0)
                        {
                            Dot(layer,p+Vector2.right,ink.Bark,a);
                            Dot(layer,p+Vector2.up+Vector2.right,ink.Shadow,a*.67f);
                        }
                    }
                    continue;
                }
                int color = age<.05f || blood && Abs(drain-t)<.048f ? ink.Light
                    : age<.108f ? ink.Fruit : v.Order<2 ? ink.Flesh
                    : c.Kind==MyceliumKind.Sporefan ? 0x9cffe6 : v.Order>2 && blood ? ink.Bark : ink.Fruit;
                if (fade>.35f) color=ink.Bark;
                Dot(layer,p,color,a);
            }
            int number=0;
            foreach (var bud in c.Tips)
            {
                int n=number++;
                float age=t-bud.Time;
                if (age<0) continue;
                if (bud.Kind==Fruit.Heart && actors.CrownSeedTaken(c.Target,c.At)) continue;
                float fade=1-InverseLerp(c.Lifetime-.46f,c.Lifetime-.13f,t);
                var p=c.Center+bud.P;
                if (c.Kind==MyceliumKind.Sporefan)
                    p.y+=Clamp01(age*4)*bud.Time*Sin(bud.P.x*.09f+age*7)*3;
                if (bud.Kind==Fruit.Cap) Mushroom(p,age,fade,n,ink);
                else if (bud.Kind==Fruit.Lamp) Lamp(p,age,fade,ink);
                else if (bud.Kind==Fruit.Heart) Heart(p,age,fade,ink);
                else if (bud.Kind==Fruit.Bead && (!blood || t<1.06f-bud.Time*.76f))
                {
                    Dot(roots,p+Vector2.up,ink.Shadow,fade);
                    Dot(roots,p,ink.Fruit,fade);
                    Dot(roots,p+Vector2.down,ink.Light,fade*.88f);
                }
                if (reduced && n%3!=0) continue;
                int count=bud.Kind==Fruit.Cap ? 4 : bud.Kind==Fruit.Lamp ? 2 : 1;
                for (int j=0; j<count; j++) Drift(c,p,age,j,n,ink,bud.Kind);
            }
        }

        void Heart(Vector2 p,float age,float fade,Palette ink)
        {
            int height=RoundToInt(4*SmoothStep(0,1,age/.15f)*fade);
            for (int y=-height; y<=height; y++)
            {
                int w=RoundToInt((height-Abs(y))*.75f);
                for (int x=-w; x<=w; x++)
                {
                    var at=p+new Vector2(x,y);
                    Dot(roots,at+Vector2.up,ink.Shadow,fade);
                    Dot(roots,at,Abs(x)<w ? ink.Light : y>0 ? ink.Bark : ink.Fruit,fade);
                }
            }
            if (reduced) return;
            float pulse=Sin(PI*Clamp01(age/.4f))*fade;
            for (int side=-1; side<=1; side+=2)
                for (int x=4; x<=7; x++)
                    Dot(roots,p+new Vector2(side*x,0),ink.Light,pulse*(8-x)*.25f);
        }

        void Lamp(Vector2 p,float age,float fade,Palette ink)
        {
            float flare=Sin(PI*Clamp01(age/.32f))*fade;
            Dot(roots,p+Vector2.up,ink.Bark,fade);
            Dot(roots,p+Vector2.left,ink.Fruit,fade);
            Dot(roots,p+Vector2.right,ink.Fruit,fade);
            Dot(roots,p+Vector2.down,ink.Fruit,fade);
            Dot(roots,p,ink.Light,fade);
            if (!reduced)
            {
                Dot(roots,p+2*Vector2.left,ink.Light,flare);
                Dot(roots,p+2*Vector2.right,ink.Light,flare);
                for (int k=2; k<5; k++) Dot(roots,p+k*Vector2.down,ink.Light,flare);
            }
        }

        void Mushroom(Vector2 p,float age,float fade,int n,Palette ink)
        {
            float rise=SmoothStep(0,1,age/.16f)*fade;
            int h=RoundToInt((n%3==0 ? 6 : 4)*rise);
            if (h<=0) return;
            for (int i=0; i<h; i++)
            {
                var stem=p+new Vector2(0,-i);
                Dot(roots,stem+Vector2.right,ink.Shadow,fade);
                Dot(roots,stem,ink.Light,fade);
            }
            int w=RoundToInt((n%3==0 ? 3 : 2)*rise);
            var cap=p+new Vector2(0,-h);
            for (int x=-w; x<=w; x++)
            {
                var brim=cap+new Vector2(x,0);
                Dot(roots,brim+Vector2.up,ink.Shadow,fade);
                Dot(roots,brim,x%2==0 ? ink.Fruit : ink.Light,fade);
                if (Abs(x)==w) continue;
                Dot(roots,brim+Vector2.down,ink.Flesh,fade);
                Dot(roots,brim+2*Vector2.down,x==0 || x==-1 ? ink.Light : ink.Bark,fade);
            }
        }

        void Drift(Colony c,Vector2 p,float age,int j,int n,Palette ink,Fruit fruit)
        {
            float delay=fruit==Fruit.Cap ? .17f : .04f;
            float u=Clamp01((age-delay-j*.052f)/(.45f+.067f*(n%4)));
            if (u<=0 || u>=1) return;
            float seed=n*2.4f+j*1.57f;
            var offset=new Vector2(Sin(seed)*u*7+Sin(seed+u*5)*2*u,-(6+3*(n%4))*u);
            if (fruit==Fruit.Cap) offset.y-=5;
            if (c.Kind==MyceliumKind.Bloodroot) offset.y*=2*(1-u);
            if (c.Kind==MyceliumKind.Sporefan) offset+=c.Forward*u*7;
            float a=Sin(u*PI);
            if (j==0 && n%3==0) Dot(spores,p+offset+Vector2.up,ink.Bark,a);
            Dot(spores,p+offset,j%2==0 ? ink.Fruit : ink.Light,a);
        }
    }
}
