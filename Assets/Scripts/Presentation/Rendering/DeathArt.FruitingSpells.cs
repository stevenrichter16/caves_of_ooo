using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Fronds curl inward after the ward breaks. The two shuttles cross
        // in front of the bearer, binding the feet first and the mouth last.
        void BurialShroud(float t)
        {
            float jerk=Bell(0,.27f,t);
            float bind=Ease(.1f,.84f,t);
            float fall=Ease(1.01f,1.39f,t);
            float bounce=Bell(1.39f,1.53f,t);
            float twitch=Bell(.81f,.96f,t);
            var host=Ground(-side*2*fall,Size*(bind*(1-fall)*4+1.4f*bounce),
                side*(jerk*22-twitch*9-fall*89+10*bounce),1-.25f*bind-.18f*fall,1+.12f*bind-.26f*fall);
            BodyPixels(host,.32f*bind);
            for (int k=-1; k<=1; k+=2)
            {
                float u=Ease(.08f,.53f,t);
                if (u<=0) continue;
                var foot=host.At(0,.03f);
                var end=host.At(k*(1.2f-.22f*bind),.49f);
                var outer=host.At(k*(3-1.7f*bind),.27f);
                Tendon(foot,outer,end,u,0x583152,0xebb0e7);
                var top=host.At(0,1.04f);
                if (u>=1) Tendon(end,host.At(k*1.37f,.9f),top,Ease(.53f,.91f,t),Husk,Pith);
                for (int j=0; j<6; ++j)
                {
                    float reach=Ease(.09f+j*.112f,.28f+j*.112f,t);
                    if (reach<=0) break;
                    float v=.04f+.147f*j;
                    float w=.54f+.6f*Sin(v*PI);
                    var a=host.At(w*k,v);
                    var b=host.At(-w*k,v+.145f);
                    var p=Tendon(a,host.At(-.24f*k,v),b,reach,Husk,k>0 ? 0xafffe2 : Pith);
                    if (reach<1) Oval(p,1,1,0xbe598d,0xffbd47,Pith);
                    else if (j%2==1) Mark(a,0xffbc4c);
                }
                // The two ends of the last stitch flower and separate.
                var root=host.At(0,.96f);
                float unpick=Ease(.79f,1.06f,t);
                if (unpick<=0) continue;
                var sprig=host.At(k*(1.36f-fall),1.05f+.27f*(1-fall));
                var bud=Tendon(root,host.At(k*1.83f,1.1f),sprig,unpick,Husk,0xffc6df);
                Cap(bud.x,bud.y,.58f,twitch);
                Shed(new Vector2(k*5,height+6),t-.92f,0x96ffda,k+3);
            }
            Dust(t-1.36f,-side);
        }

        // A transmitted beat pulls the two halves of the host apart. The
        // filaments rebound towards the heart, then spill like cut strings.
        void Heartstrings(float t)
        {
            float beat=Bell(0,.31f,t)+.53f*Bell(.33f,.55f,t);
            float pull=Ease(.15f,.54f,t);
            float rip=Bell(.52f,.78f,t);
            float snap=Ease(.6f,.92f,t);
            float land=Ease(.76f,1.12f,t);
            float slack=Ease(.97f,1.54f,t);
            float extent=Min(11,Size*9);
            var heart=new Vector2(0,Lerp(height*.5f+8*pull+4*rip,2,land));
            for (int k=-1; k<=1; k+=2)
            {
                float angle=k*(12*beat+20*pull+70*land);
                float x=k*(pull*extent+3*rip-2*slack);
                var half=Ground(x,Size*(beat*3+6*pull*(1-land)),angle,1-.33f*land,1-.44f*land);
                // Each outer edge becomes the foot of its half as it turns.
                // Keep the cut surface above ground for the corpse sample.
                BodyPixels(half,.32f*land,k<0 ? -1 : 0,k<0 ? 0 : 1);
                for (int j=0; j<5; ++j)
                {
                    float age=t-j*.045f;
                    if (age<=0) continue;
                    var a=half.At(k*.25f*land,.21f+j*.15f);
                    var b=Vector2.Lerp(heart,new Vector2(k*(extent+2*j),1+j%3),Ease(.59f,.97f,age));
                    var loop=new Vector2(k*(3+1.4f*j+6*rip),
                        Lerp(heart.y+(j-1.7f)*(6*pull+2*rip),2+(j%2)*4,slack));
                    var tip=Tendon(a,loop,b,Ease(0,.26f,age),Husk,j%2==0 ? 0xff4949 : 0xffb18c);
                    if (age>.63f && j%2==0) Cap(tip.x,tip.y,.42f,rip);
                    if (age>.26f && age<.61f) Mark(Curve(a,loop,b,Phase(.26f,.61f,age)),Pith);
                }
            }
            float size=1+2*beat+2*pull-2*snap;
            Oval(heart,size,size+1,Husk,0xe31d44,0xffb6a5);
            Mark(heart,Pith);
            Shed(new Vector2(0,height*.5f+8),t-.58f,0xff5045,3);
            if (blood!=0) Spray(heart,t-.66f,true,true);
            Dust(t-1.12f,side);
        }
    }
}
