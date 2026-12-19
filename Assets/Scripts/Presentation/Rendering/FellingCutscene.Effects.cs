using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FellingCutscene
    {
        // Frame-independent ballistic trajectories. Each type has a bounded
        // channel, with no allocations, emission backlog or gameplay RNG.
        readonly SpriteRenderer[] motes=new SpriteRenderer[39], chips=new SpriteRenderer[24],
            gifts=new SpriteRenderer[9], fallLeaves=new SpriteRenderer[110], cloud=new SpriteRenderer[64];
        readonly SpriteRenderer[] mist=new SpriteRenderer[17];
        SpriteRenderer flash, shade;

        void PrepareEffects()
        {
            void Pool(SpriteRenderer[] pool,Sprite image,int depth)
            {
                for(int i=0;i<pool.Length;i++) pool[i]=Layer(image.name,image,depth);
            }
            Pool(motes,art.Leaf,34);
            Pool(chips,art.Chip,86);
            Pool(gifts,art.Star,87);
            Pool(fallLeaves,art.Leaf,88);
            Pool(cloud,art.Dust,36);
            Pool(mist,art.Glow,30);
            flash=Layer("Contact flash",art.Glow,85);
            shade=Layer("Nightfall",art.Shade,98,0,0,lens.transform);
            shade.transform.localPosition=Vector3.forward*10;
        }

        static void Particle(SpriteRenderer s,float x,float y,float size,float angle,Color color)
        {
            s.transform.localPosition=At(x,y);
            s.transform.localScale=new Vector3(size,size,1);
            s.transform.localEulerAngles=new Vector3(0,0,angle);
            s.color=color;
        }

        void Effects(float t,int n,float since,float turn)
        {
            for(int i=0;i<mist.Length;i++)
            {
                float drift=7*t+i*67+Progress(turn,10,84)*61;
                var s=mist[i];
                s.transform.localPosition=At(Mathf.Repeat(drift,660)-300,i*29%128-70+3*Mathf.Sin(i+t*.62f));
                s.transform.localScale=new Vector3(3+i%3,.24f+i%4*.09f,1);
                s.color=new Color(.46f,.59f,.72f,.11f+.06f*Mathf.Sin(i+t));
            }
            for(int i=0;i<motes.Length;i++)
            {
                var s=motes[i];
                float phase=t*(.08f+i%7*.008f)+i*.618f;
                float u=Mathf.Repeat(phase,1);
                float x=(i*89%347)-189+42*u+8*Mathf.Sin(phase*16);
                float y=132-231*u;
                float glint=.5f+.5f*Mathf.Sin(phase*28);
                s.sprite=i%4==0?art.Leaf:art.Star;
                Particle(s,x,y,i%4==0?.75f:.26f+glint*.38f,90*Mathf.Floor(15*u),
                    new Color(.74f,.81f,.96f,glint*.48f));
            }
            float sign=n>3?1:-1;
            flash.enabled=since<.22f;
            if (flash.enabled) Particle(flash,sign*18,0,.93f,0,
                new Color(1,.57f,.37f,Progress(since,0,.055f)*(1-since/.22f)));
            for(int i=0;i<chips.Length;i++)
            {
                var s=chips[i];
                float u=since*(1+i%7*.11f);
                s.enabled=u<.69f;
                if (!s.enabled) continue;
                Particle(s,sign*(17+(20+i*37%84)*u),1+(39+i*23%104)*u-216*u*u,
                    1,720*u+i*42,new Color(1,1,1,1-Progress(u,.45f,.69f)));
            }
            for(int i=0;i<gifts.Length;i++)
            {
                var s=gifts[i];
                float u=(since-i*.022f)*1.55f;
                s.enabled=u>=0 && u<1 && n>0;
                if (!s.enabled) continue;
                var pos=actors[n-1].Body.transform.localPosition*16;
                var color=(Color)FellingArt.Rgb(Gifts[n-1]);
                color.a=.67f*(1-u*u);
                Particle(s,Mathf.Lerp(16*sign,pos.x,u)+4*Mathf.Sin(i*2+u*6),
                    Mathf.Lerp(2,pos.y+25,u)+(13+i%5*3)*Mathf.Sin(u*Mathf.PI),i%4==0?1:.53f,0,color);
            }

            float wind=Progress(turn,0,84);
            for(int i=0;i<fallLeaves.Length;i++)
            {
                var s=fallLeaves[i];
                float u=t-(Impact-2.85f+i*37%155*.018f);
                s.enabled=u>=0 && u<1.85f;
                if (!s.enabled) continue;
                float x=(i*127%211)-97+wind*126+15*Mathf.Sin(i+5*u);
                float y=115+i*41%68-66*wind-37*u-30*u*u;
                Particle(s,x,y,.8f+i%3*.28f,i+u*410,new Color(.78f,.69f,.68f,1-Progress(u,1.15f,1.85f)));
            }

            for(int i=0;i<cloud.Length;i++)
            {
                var s=cloud[i];
                float u=t-Impact-i%6*.038f;
                s.enabled=u>=0 && u<1.37f;
                if (!s.enabled) continue;
                float x=10+i*79%165;
                float y=(i*37%63-32)*x/112;
                float w=Ease(Progress(u,0,1.38f));
                Particle(s,x+(x-52)*.58f*u,y+Mathf.Sign(y)*29*u+25*u-16*u*u,
                    .7f+u*(1.4f+i%3*.54f),i%35-17,new Color(1,1,1,.95f*(1-w)));
            }
        }
    }
}
