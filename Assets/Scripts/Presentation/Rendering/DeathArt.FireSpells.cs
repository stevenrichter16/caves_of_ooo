using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Kindle. Two uneven beats illuminate the veins before the heart
        // springs out. The last artery goes slack as the body pitches away.
        void HeartCoal(float t)
        {
            float beat = Bell(.02f,.18f,t) + 1.4f*Bell(.19f,.35f,t);
            float rip = Ease(.25f,.39f,t), fall = Ease(.46f,.68f,t);
            float down = Phase(.4f,.71f,t), bounce = Bell(.71f,.81f,t);
            var pose = Ground(-side*2*fall,0,side*(11*beat+17*rip-105*fall),
                1+.16f*beat-.48f*fall,1+.08f*beat-.15f*fall);
            var chest = pose.At(.08f*side,.60f);
            scorch = Ease(.17f,.70f,t);
            BodyPixels(pose);
            if (t < .02f) return;
            for (int i=0; i<7; ++i)
            {
                float u = Ease(.03f,.25f,t-i*.008f);
                int dir = i%2==0 ? -1 : 1;
                var fork = pose.At(.35f*dir,.29f+i*.095f);
                var tip = pose.At(.81f*dir,.17f+i*.122f);
                int heat = fall>.25f ? Coal : beat>.62f ? GoldHeat : Crimson;
                Stroke(chest,Vector2.Lerp(chest,fork,u),heat);
                if (u>.5f) Stroke(fork,Vector2.Lerp(fork,tip,2*u-1),fall>.2f ? Soot : Flame);
            }
            if (rip>.15f) Oval(chest,3*rip,2.4f*rip,Coal,Soot,fall<.6f ? Flame : Crimson);
            var heart = Vector2.Lerp(chest,new Vector2(side*12*Size,
                Lerp(height*.74f+3,2,down*down)+2*bounce),rip);
            float slack = Ease(.4f,.68f,t);
            var knuckle = (chest+heart)*.5f+Vector2.down*Min(6*slack,Min(chest.y,heart.y));
            Tendon(chest,knuckle,heart,1,Soot,down<.82f ? Crimson : Coal);
            float throb = Size*(1.4f+beat+Bell(.7f,.81f,t));
            Oval(heart,throb*1.21f,throb,Coal,t>.82f ? 0x852531 : Crimson,t>.82f ? Crimson : GoldHeat);
            Flare(heart,4*beat+11*Bell(.27f,.69f,t)+5*Bell(.7f,.88f,t),side*2,t,3);
            if (blood!=0) Spray(chest,(t-.27f)*Duration,true);
            Cinders(heart,Phase(.34f,.93f,t),1);
        }

        // Ember Spit. The chin drops out of the scorched face. A short
        // cough precedes a long gout of sparks that lands on the ground.
        void LastBreath(float t)
        {
            float gag = Bell(0,.25f,t), cough = Bell(.12f,.29f,t);
            float heave = Bell(.27f,.61f,t), tip = Ease(.53f,.73f,t);
            float burn = Ease(.1f,.36f,t);
            var pose = Ground(side*(1+tip)*heave,0,side*(16*gag-27*heave-90*tip),
                1-.14f*cough-.45f*tip,1-.22f*gag+.11f*heave-.16f*tip);
            scorch = Ease(.09f,.68f,t);
            BodyPixels(pose);
            if (t<.06f) return;
            var jaw = pose.At(-side*.39f,.80f);
            float gape = .55f*cough+heave+.28f*burn;
            Oval(jaw,2*Size*burn,3.4f*Size*gape,Coal,Soot,tip>.2f ? Coal : Flame);
            var chin = jaw+new Vector2(-side*2*gape,-3*gape);
            Stroke(chin,chin+Vector2.right*side*3*gape,tip>.35f ? 0x976049 : BoneWhite);
            if (heave>.3f) Mark(jaw,GoldHeat);
            // Follow each mouthful down the arc. The trailing edge leaves
            // the mouth before the head hits the dirt.
            for (int i=0; i<28; ++i)
            {
                float start = i<6 ? .11f+.009f*i : .29f+.008f*(i-6);
                float u = (t-start)/(.16f+.085f*Noise(i*7));
                if (u<0 || u>1) continue;
                float reach = i<6 ? 6 : 10+7*Noise(i);
                var p = Curve(jaw,jaw+new Vector2(-side*reach,9*Size),
                    new Vector2(-side*reach*Size,1),u);
                p.x += Sin(i*1.8f)*u*2;
                Mark(p+Vector2.down,Crimson);
                Mark(p,i%4==0 ? BoneWhite : GoldHeat);
                if (i%3==1) Flare(p,5*Arch(u),-side*3,t,i);
            }
            for (int i=0; i<3; ++i)
            {
                var spit = new Vector2(-side*(8+4*i)*Size,0);
                if (t<.34f+i*.087f) continue;
                Oval(spit,3,1,Soot,Coal,t<.69f ? Flame : 0x873227);
                Flare(spit,(6+i)*Bell(.37f+i*.085f,.85f+i*.025f,t),-side*2,t,i);
            }
            Cinders(new Vector2(-side*10*Size,1),Phase(.48f,.98f,t),5);
        }

        // Flaming Hands. Finger marks close over the crown and hold it in
        // place while the rest drops. The remaining cords snap one by one.
        void Handprints(float t)
        {
            float seize = Ease(.025f,.19f,t), lift = Ease(.19f,.33f,t);
            float drop = Ease(.32f,.53f,t), release = Phase(.56f,.73f,t);
            float smash = release*release, hop = Bell(.73f,.82f,t);
            float pinch = .32f*Bell(.09f,.44f,t);
            float cut = .72f;
            var lower = Ground(-side*3*drop,4*lift*(1-drop),side*(9*seize-98*drop),
                1-.48f*drop,1-.18f*drop);
            var head = lower.At(0,.86f);
            var high = new Vector2(side*2,height*.89f+6);
            head = Vector2.Lerp(head,high,lift);
            head = Vector2.Lerp(head,new Vector2(8*side,2),smash)+new Vector2(2*side,3)*hop;
            // Re-centre the upper slice about its own middle.
            float angle = side*(9*seize+115*smash), length = height*(1-.25f*smash);
            var upper = new Stance(head-Axis(angle)*length*.36f,angle,radius*(1-pinch-.36f*smash),length);
            scorch = Ease(.13f,.62f,t);
            BodyPixels(lower,top:cut);
            if (drop>0)
            {
                var neck = lower.At(0,cut);
                for (int j=-1; j<=1; ++j)
                {
                    float sever = Ease(.41f+j*.04f,.53f+j*.04f,t);
                    if (sever>=1) continue;
                    var a = neck+Vector2.right*j*2;
                    var b = upper.At(j*.27f,cut);
                    var mid = (a+b)*.5f+Vector2.right*j*4;
                    Tendon(a,mid,b,1-sever,Coal,j==0 ? BoneWhite : Crimson);
                }
                if (blood!=0) Spray(neck,(t-.43f)*Duration,true);
                Flare(neck,9*Bell(.38f,.83f,t),-side*2,t,8);
            }
            BodyPixels(upper,bottom:cut);
            if (t<.03f) return;
            for (int dir=-1; dir<=1; dir+=2)
            {
                var palm = head+new Vector2(dir*upper.Width*(.86f-.46f*seize),-1);
                float hold = seize*(1-Ease(.50f,.64f,t));
                if (hold<=0) continue;
                Oval(palm,2*hold,2*hold,Crimson,Flame,GoldHeat);
                for (int j=0; j<4; ++j)
                {
                    var root = palm+Vector2.right*dir*(j-1);
                    var nail = root+new Vector2(dir*(1-2*seize),(4-Abs(j-1))*hold);
                    Stroke(root,nail,j%2==0 ? GoldHeat : Flame);
                    Mark(nail,BoneWhite);
                    Flare(nail,(6+2*j)*hold,dir*3,t,j+dir);
                }
            }
            Cinders(head,Phase(.23f,.59f,t),8);
            Cinders(new Vector2(side*8,2),Phase(.71f,.99f,t),4);
        }

        // Flame Jet. The face runs down the front of the body in sheets.
        // The jaw hangs open for a beat before the skull sinks in the slag.
        void Furnace(float t)
        {
            float blast = Bell(0,.32f,t), melt = Ease(.11f,.49f,t);
            float knees = Ease(.35f,.59f,t), sink = Ease(.60f,.79f,t);
            var pose = Ground(side*(3*blast+2*knees),0,side*(26*blast-16*knees+12*sink),
                1+.23f*knees,1-.51f*knees-.28f*sink);
            scorch = Ease(.015f,.4f,t);
            for (int i=-2; i<=2; ++i)
            {
                var a = pose.At(.35f*i,.27f+.22f*Noise(i));
                Flare(a,(17-Abs(i)*2)*Bell(.015f,.46f+i*.04f,t),side*(4+6*blast),t,i);
            }
            BodyPixels(pose);
            if (t<.05f) return;
            var face = pose.At(0,.79f);
            float skull = Ease(.09f,.27f,t)*Size*(1-.45f*sink);
            if (skull>.16f)
            {
                Oval(face,4*skull,3.6f*skull,Soot,sink>.4f ? 0x9c5a42 : 0xf4ae60,BoneWhite);
                for (int s=-1; s<=1; s+=2)
                {
                    var eye = face+new Vector2(s*1.7f,.8f)*skull;
                    Oval(eye,skull,skull,Soot,Soot,Coal);
                    if (knees<.7f) Mark(eye,Flame);
                }
                var mouth = face-Vector2.up*2.8f*skull;
                Oval(mouth,2*skull,(1+2*Bell(.23f,.58f,t))*skull,Coal,Soot,Soot);
            }
            for (int i=-4; i<=4; ++i)
            {
                float age = t-.105f-.15f*Noise(i*3);
                if (age<0) continue;
                var lip = face+new Vector2(i*Size,-1-Noise(i));
                var foot = new Vector2(i*Size*2.8f,0);
                var fold = (lip+foot)*.5f+new Vector2(Sign(i)*3,3);
                float run = Phase(0,.23f,age);
                float loose = Ease(.10f,.41f,age);
                var drop = Curve(lip,fold,foot,run*run);
                if (loose<1)
                {
                    var a = Curve(lip,fold,foot,loose*run);
                    Stroke(a,drop,Crimson);
                    Stroke(a+Vector2.right,drop+Vector2.right,i%2==0 ? GoldHeat : Flame);
                    Mark(drop,BoneWhite);
                }
                if (run<1) continue;
                Oval(foot,2.2f*melt,1,Soot,Coal,age<.49f ? Flame : 0x943529);
                Flare(foot,7*Bell(.23f,.52f,age),side*3,t,i);
            }
            Cinders(new Vector2(0,4),Phase(.4f,.98f,t),31);
        }

        // Ember Vein. A white-hot fault runs from heel to crown. Shells
        // peel off either side, leaving the spine upright for a moment.
        void FaultLine(float t)
        {
            float pulse = Bell(0,.26f,t), split = Ease(.19f,.51f,t);
            float reach = Ease(0,.22f,t), topple = Ease(.57f,.79f,t);
            float h = height*(1+.14f*pulse);
            scorch = Ease(.13f,.54f,t);
            for (int dir=-1; dir<=1; dir+=2)
            {
                float curl = Ease(.18f,.53f,t+(dir==side ? .025f : -.025f));
                float angle = dir*(88*curl-9*Bell(.52f,.63f,t));
                float length = h*Lerp(1,Min(.89f,16f/h),curl);
                float w = radius*(1-.27f*curl);
                var foot = new Vector2(dir*3*curl,(w+.5f)*curl);
                var piece = new Stance(foot+Axis(angle)*(length-1)*.5f,angle,w,length);
                BodyPixels(piece,left:dir<0 ? -1 : 0,right:dir<0 ? 0 : 1);
                if (reach<=0) continue;
                for (int i=1; i<=9*reach; ++i)
                {
                    var seam = piece.At(0,i*.1f);
                    var end = piece.At(dir*(.33f+.4f*Noise(i)),i*.1f-.075f);
                    Stroke(seam,end,split>.9f ? Coal : Flame);
                    Mark(seam,split>.8f ? 0xbd5233 : GoldHeat);
                    if (i%3==1) Flare(seam,(6+i*.6f)*Bell(.16f,.7f,t),dir*2,t,i);
                }
            }
            var basePoint = new Vector2(0,1);
            for (int i=1; i<=10; ++i)
            {
                float u = i*.1f;
                if (u>reach) break;
                float bend = Ease(.52f,.77f,t-u*.07f);
                var vertebra = new Vector2(side*(Sin(8*u+5*t)*(1-topple)+u*9*bend),
                    1+u*h*(1-bend)+Arch(u)*2*bend);
                Stroke(basePoint,vertebra,topple>.5f ? Coal : Flame);
                Stroke(vertebra+Vector2.left,vertebra+Vector2.right,
                    u>.94f || i%2==0 ? (topple>.5f ? 0xb87448 : BoneWhite) : (topple>.5f ? 0x773532 : GoldHeat));
                basePoint = vertebra;
            }
            Flare(basePoint,12*Bell(.13f,.65f,t),side*3,t,7);
            Cinders(new Vector2(0,h*.5f),Phase(.17f,.69f,t),14);
            Cinders(new Vector2(side*7,1),Phase(.74f,.98f,t),6);
        }
    }
}
