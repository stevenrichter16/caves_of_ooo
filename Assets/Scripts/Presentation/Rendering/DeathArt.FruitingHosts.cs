using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // A pair of fans unfurl through the chest on the last breath. The
        // smaller fronds open only after their rib has reached the fork.
        void FernLung(float t)
        {
            float draw = Bell(.03f,.62f,t), flinch = Bell(0,.23f,t);
            float tear = Ease(.24f,.47f,t), fall = Ease(.76f,1.22f,t);
            float wither = Ease(1.1f,1.68f,t);
            var pose = Ground(side*2*fall,0,side*(23*flinch-14*draw+86*fall),
                1+.21f*draw-.48f*fall,1+.12f*draw-.12f*fall);
            BodyPixels(pose,.27f*fall);
            if (t<.11f) return;
            var seam = pose.At(0,.61f);
            Stroke(pose.At(0,.61f-.21f*tear),pose.At(0,.61f+.17f*tear),blood==0 ? Sap : blood);
            for (int i=0; i<6; ++i)
            {
                int hand = i%2==0 ? -side : side;
                int layer = i/2;
                float age = t-.15f-.052f*i;
                if (age<=0) continue;
                float unfold = Ease(0,.36f,age);
                float reach = 1-.57f*wither;
                float span = (11+layer*4)*Size;
                var end = seam+new Vector2(hand*span*reach, Size*(17-8*layer)*(1-wither)+2*wither);
                var elbow = seam+new Vector2(hand*3, Size*(17-4*layer)*reach);
                var p = Tendon(seam,elbow,end,unfold,0x163537,wither>.65f ? 0x367566 : 0x43edb2);
                for (int j=0; j<5; ++j)
                {
                    float u=.25f+.14f*j;
                    if (u>=unfold) break;
                    var a = Curve(seam,elbow,end,u);
                    var axis = Vector2.Lerp(elbow-seam,end-elbow,u).normalized;
                    var b = a+(axis*3+new Vector2(-axis.y,axis.x)*(j%2==0 ? 4 : -4))
                        *Ease(u,u+.16f,unfold)*reach;
                    Stroke(a,b,wither>.42f ? 0x5a9082 : 0x95ffcc);
                    if (wither<.2f) Mark(b,0xdeff62);
                }
                if (unfold>.78f) Cap(p.x,p.y,.42f,Bell(.31f,.55f,age));
                Shed(end,age-.42f,0xcdff66,i);
            }
            if (blood!=0) Spray(seam,t-.29f,true,true);
            Dust(t-1.22f,side);
        }

        // Feeding roots pull the feet apart and lift the victim. A second
        // contraction yanks the body down into the rootstock.
        void Taproot(float t)
        {
            float wrench = Bell(0,.29f,t), up = Ease(.18f,.66f,t);
            float slam = Ease(.79f,1.01f,t), recoil = Bell(1.01f,1.2f,t);
            float weight = up*(1-slam), sink = Ease(1.19f,1.65f,t);
            float lift = Size*(13*weight+3*recoil);
            var pose=Ground(side*(wrench*3+slam*2),lift,side*(21*wrench-10*weight+8*recoil),
                1-.21f*weight+.31f*slam,1-.14f*wrench+.18f*weight-.53f*slam-.29f*sink);
            int red = blood==0 ? Sap : blood;
            for (int j=-2; j<=2; ++j)
            {
                float age=t-.055f*Abs(j);
                if (age<=0) continue;
                float sprout=Ease(0,.28f,age);
                var a=new Vector2(j*(8-3*sink)*Size,0);
                var b=pose.At(.31f*j,.45f);
                var bend=new Vector2(j*(3+3*weight),lift*(.84f-.22f*Abs(j))+3);
                Tendon(a,bend,b,sprout,Husk,red);
                Tendon(a+Vector2.right,bend+Vector2.right,b,sprout,0x631538,weight>.4f ? 0xffabab : 0xd8324f);
                if (age>.28f && j!=0)
                {
                    var knot=Curve(a,bend,b,.36f);
                    var fork=knot+new Vector2(Sign(j)*4,3+3*weight-3*slam);
                    Stroke(knot,fork,0xfe726e);
                    Mark(fork,Pith);
                }
            }
            BodyPixels(pose,.37f*slam);
            if (t<.22f) return;
            for (int i=-1; i<=1; ++i)
            {
                var a=pose.At(i*.5f,0);
                var b=pose.At(i*.83f,.86f);
                var tip=Tendon(a,a+new Vector2(i*4,5),b,Ease(.24f,.73f,t),Husk,Sap);
                if (t>.61f) Cap(tip.x,tip.y,.5f,recoil);
                if (slam>.2f) Shed(new Vector2(i*7,1),t-.95f,0xf83856,i+3);
            }
            if (blood!=0) Spray(new Vector2(0,2),t-.97f,true);
            Dust(t-1,side);
        }

        const float SeedDrop = .45f;
        internal bool HasSeed(float t) => bloom == FinalBloom.Reliquary && t>=SeedDrop;

        // The bright seed from the sword descends into the sternum.
        // A pair of antlers support the slack body until the gold breaks.
        void Reliquary(float t)
        {
            float hit=Bell(0,.25f,t), catchSeed=Ease(SeedDrop,.76f,t);
            float hang=Ease(.36f,.88f,t), snap=Ease(1.06f,1.31f,t);
            float bounce=Bell(1.31f,1.49f,t), fold=Ease(1.28f,1.72f,t);
            float hold=hang*(1-snap);
            var host=Ground(0,(9*hold+2*bounce)*Size,side*(18*hit-9*hold+89*snap-9*bounce),
                1-.43f*snap,1+.12f*hold-.18f*snap);
            var chest=host.At(0,.6f);
            for (int k=-1; k<=1; k+=2)
            {
                float grow=Ease(.27f,.86f,t);
                if (grow==0) break;
                var root=host.At(k*.7f,.53f);
                var tip=new Vector2(k*(13+4*fold)*Size,(32-28*fold)*Size);
                var bend=new Vector2(k*(21-3*fold)*Size,15-12*fold);
                Tendon(root,bend,tip,grow,Husk,0xffbd59);
                for (int j=0; j<4; ++j)
                {
                    float u=.28f+.19f*j;
                    if (grow<=u) continue;
                    var a=Curve(root,bend,tip,u);
                    var twig=a+new Vector2(k*(j%2==0 ? 6 : -5)*(1-.68f*fold),6-5*fold);
                    var end=Tendon(a,new Vector2(twig.x,a.y+1),twig,Ease(u,u+.16f,grow),0x733752,0xffdf88);
                    if (grow>u+.12f)
                    {
                        Oval(end,1,1,0xac5035,0xffac32,Pith);
                        Shed(end,t-1.03f-.036f*j,0xffca47,j+k*4);
                    }
                }
            }
            BodyPixels(host,.4f*snap);
            if (t>=SeedDrop)
            {
                var seed=Vector2.Lerp(new Vector2(0,37),chest,catchSeed);
                float swell=Bell(.72f,1.09f,t);
                float bright=1-catchSeed+swell;
                Oval(seed,1+2*bright,2+2*bright,Husk,0xffac32,Pith);
                Stroke(seed-Vector2.up*swell*3,seed+Vector2.up*swell*3,0xffffdd);
                Shed(new Vector2(0,17),t-1.03f,0xffdc50,12);
            }
            Dust(t-1.29f,side);
        }

        // The caps on the ring feed a single stalk through the back. Its
        // skirt of gills opens overhead, then sags and covers the remains.
        void WidowsVeil(float t)
        {
            float kneel=Ease(.06f,.45f,t), arch=Bell(.36f,.72f,t);
            float collapse=Ease(.91f,1.24f,t), close=Ease(1.05f,1.66f,t);
            float rise=Ease(.28f,.7f,t), open=Ease(.58f,.87f,t);
            var host=Ground(0,0,side*(32*kneel-56*arch+58*collapse),
                1-.46f*collapse,1-.35f*kneel+.17f*arch+.2f*collapse);
            BodyPixels(host,.38f*collapse);
            if (t<=.27f) return;
            var basePt=host.At(0,.6f);
            var top=Vector2.Lerp(basePt,new Vector2(-side*(3-5*close),(24-19*close)*Size),rise);
            Tendon(basePt,new Vector2(-side*6,top.y),top,1,Husk,0xb16be8);
            Tendon(basePt+Vector2.right,new Vector2(-side*5,top.y),top+Vector2.right,1,0x723d99,0x9cffff);
            float billow=Bell(.61f,.94f,t);
            int span=Max(1,R((3*rise+(14-8*close)*open+2*billow)*Size));
            for (int x=-span; x<=span; ++x)
            {
                float u=x/(float)span;
                float bell=1-u*u;
                int y=R(top.y+bell*open*3-u*side*close*1.6f);
                int high=R(y+bell*(2+rise*3)*(1-.36f*close));
                float px=top.x+x;
                int gill=R(open*(1-close)*(3+(Abs(x)%4==1 ? 8 : Abs(x)%2==0 ? 3 : 1)));
                for (int j=0; j<gill; ++j)
                    Dot(px+Sin(j*.44f+u*4+t*6)*j*.15f,y-j,j==gill-1 ? 0x76ffff : j<4 ? 0x58347d : 0xb9a0f0);
                Dot(px,y-1,Husk);
                Dot(px,y,Abs(x)%3==0 ? 0xffd5fe : 0x73ffff);
                for (int j=y+1; j<=high; ++j)
                    Dot(px,j,j==high ? 0xeacbff : x%6==0 && j==high-1 ? Pith : 0x9450d2);
                Dot(px,high+1,Husk);
            }
            for (int j=-1; j<=1; ++j)
                Shed(new Vector2(j*12*Size,20*Size),t-.83f-.04f*j,0x86ffff,j+4);
        }
    }
}
