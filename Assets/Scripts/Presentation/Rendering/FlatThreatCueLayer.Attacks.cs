using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatThreatCueLayer
    {
        // Native image pixels, positive Y toward the feet. The motion of a
        // sprite painted on a tile is composed with its normal light and pose.
        static Vector2 Anchor(Cell c) => new(c.X*16+8,c.Y*24+12-ArchwayArt.FootHeight(c));

        void Pose(Entity body, Cell at, float dx, float dy, float angle, float width, float height)
        {
            poses[body] = (at, Matrix4x4.TRS(new Vector3(Round(dx),-Round(dy),0)/16f,
                Quaternion.Euler(0,0,angle),new Vector3(width,height,1)),0,0);
        }

        void Dot(Vector2 p, int color, float opacity = 1)
        {
            int x = RoundToInt(p.x), y = RoundToInt(p.y);
            if (x < 0 || y < 0 || x >= Zone.Width*16 || y >= Zone.Height*24 || opacity <= 0) return;
            if (observed.GetCell(x/16,y/24) is not { IsVisible:true, Explored:true }) return;
            if (!drewInk)
            {
                ink ??= new WeatherPixels(transform,"Wild attack details",AnimatedEntityRenderer.BodySortingOrder+1);
                ink.Begin();
                drewInk = true;
            }
            ink.Rect(x,y,1,1,new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,(byte)RoundToInt(255*Clamp01(opacity))));
        }

        void Stroke(Vector2 from, Vector2 to, int color, float opacity = 1)
        {
            int n = Max(1,CeilToInt(Max(Abs(from.x-to.x),Abs(from.y-to.y))));
            for (int i = 0; i <= n; i++) Dot(Vector2.Lerp(from,to,i/(float)n),color,opacity);
        }

        static float Pulse(float age, float length) => Sin(PI*Clamp01(age/length));

        const float Approach = .12f;

        static bool ClearFlight(Cell origin, Cell mark)
        {
            if (origin.ParentZone != mark.ParentZone || origin.Level != mark.Level) return false;
            int steps = Max(1,Max(Abs(origin.X-mark.X),Abs(origin.Y-mark.Y)));
            for (int i=0; i<=steps; i++)
            {
                float t = i/(float)steps;
                int x = RoundToInt(Lerp(origin.X,mark.X,t)), y = RoundToInt(Lerp(origin.Y,mark.Y,t));
                if (mark.ParentZone.GetCell(x,y,mark.Level) is not { IsVisible:true, Explored:true }) return false;
            }
            return true;
        }

        void Dive(Entity bird, Cell from, Cell mark, WildAttack kind, float age, Cell launch)
        {
            var start = Anchor(from);
            var point = Anchor(mark);
            if (kind == WildAttack.PullUp || Abs(mark.X-from.X)>1 || Abs(mark.Y-from.Y)>1)
            {
                // A roof or a blocked landing turns the bird aside. Nothing
                // strikes through cover or reveals a route through unseen tiles.
                float lift = Pulse(age,.4f);
                Pose(bird,from,0,-6*lift,18*lift,1+.12f*lift,1-.1f*lift);
                for (int i=-1; i<=1; i+=2)
                {
                    var tip = point + new Vector2(i*(3+6*lift),-4-14*age);
                    Stroke(tip,tip+new Vector2(-i*4,3),0xffedba,lift);
                }
                return;
            }

            // Accelerate through the shadow, close both talons, then open
            // the wings and settle on the actual adjacent landing.
            bool miss = kind == WildAttack.Miss;
            var delta = point - start;
            float side = delta.x == 0 ? 1 : Sign(delta.x);
            if (launch != null)
            {
                if (launch.X != mark.X) side = Sign(mark.X-launch.X);
                if (age < Approach)
                {
                    var climb = Anchor(launch)-start + new Vector2(0,-3);
                    var crest = delta + new Vector2(-side*5,miss ? -21 : -29);
                    float u = Clamp01(age/Approach);
                    var arc = Vector2.Lerp(climb,crest,u*(2-u));
                    Pose(bird,from,arc.x,arc.y,side*22*u,1-.30f*u,1+.10f*u);
                    return;
                }
                age -= Approach;
            }
            float dive = Clamp01(age/.135f);
            float bank = InverseLerp(.145f,.385f,age);
            float reach = 1-SmoothStep(0,1,bank);
            float impact = Pulse(age-.105f,.135f);
            float flap = Pulse(age-.14f,.25f);
            float land = Pulse(age-.34f,.12f);
            var offset = delta*reach + new Vector2(-side*5*(1-dive),
                -24*(1-dive*dive)-9*flap+reach*(miss ? 3 : -5)+impact+land);
            Pose(bird,from,offset.x,offset.y,side*(22*(1-dive)-19*flap),
                1-.30f*(1-dive)+.27f*flap+.11f*impact,1+.10f*(1-dive)-.19f*impact-.11f*land);
            var body = start+offset;
            for (int i=-1; i<=1; i+=2)
            {
                var edge = body + new Vector2(i*5,-3);
                if (dive < 1)
                    Stroke(edge,edge+new Vector2(-side*2,-8*dive),0xffefc6,.52f*dive);
                if (age < .24f)
                {
                    var root = body + new Vector2(i*(3-impact),4);
                    var claw = root+new Vector2(i,3);
                    float fade = 1-InverseLerp(.15f,.24f,age);
                    Stroke(root,claw,0x45291f,fade);
                    Stroke(claw,claw+new Vector2(-i,1),0xffce63,fade);
                }
                for (int j=0; j<3; ++j)
                {
                    float u = InverseLerp(.13f+.016f*j,.31f+.055f*j,age);
                    if (u<=0 || u>=1) continue;
                    var grit = point + new Vector2(i*(2+u*(5+j*2)),(miss ? 9 : 2)-4*u*(1-u)*(4+j*2));
                    Dot(grit,miss ? (j==0 ? 0x86502a : 0xe1bb7e) : (j==0 ? 0xfff8db : 0xc1b597),1-u*u);
                }
            }
        }

        void Grip(Entity holder, Cell from, Cell at, bool warden, WildAttack kind, float age, float time)
        {
            var source = Anchor(from);
            var target = Anchor(at);
            var direction = (target-source).normalized;
            float snap = Pulse(age,.26f);
            float close = SmoothStep(0,1,age/.16f);
            float strain = kind == WildAttack.Haul || kind == WildAttack.Strain ? -snap : snap;
            float breath = Sin(time*5 + at.X);
            float reach = 3*strain + .55f*breath;
            Pose(holder,from,direction.x*reach,direction.y*reach+snap,-direction.x*8*strain,1+.08f*snap,1-.14f*snap);
            if (!warden)
            {
                // Two overlapping loops. A constriction pulls the bright
                // ridge inward while the lower turn presses into the ribs.
                var root = source + direction*(5+reach);
                var knot = target - direction*(5-2*snap);
                Stroke(root+Vector2.one,knot+Vector2.one,0x172916);
                Stroke(root,knot,0x508741);
                for (int turn=0; turn<2; turn++)
                {
                    int width = RoundToInt(6+2*(1-close)-1.75f*snap+.45f*breath);
                    for (int x=-width; x<=width; ++x)
                    {
                        float u = x/(float)width;
                        float y = 1 + turn*4 + (turn==0 ? 1 : -1)*u*1.6f + 1.5f*(1-u*u) - 2*snap + .45f*breath;
                        var p = target + new Vector2(x,y);
                        Dot(p+Vector2.up,0x172916);
                        Dot(p,Abs(x)%4==1 ? 0x406f33 : 0x679e46);
                        if (Abs(u)<.75f && (x+turn)%3==0) Dot(p-Vector2.up,0xb7cf65);
                    }
                }
                return;
            }

            // The caiman catches low. Close the teeth around a leg, keep
            // the jaws taut during a haul, then churn the water on drowning.
            var jaw = target + new Vector2(0,5) - direction*3;
            var neck = source + new Vector2(0,4) + direction*(5+reach);
            float gape = 1+3*(1-close)+snap;
            var lip = jaw - Vector2.up*gape;
            Stroke(neck+Vector2.up,jaw+Vector2.up*2,0x202c1d);
            Stroke(neck,jaw+Vector2.up,0xaca676);
            Stroke(neck-Vector2.up,lip-Vector2.up,0x1e2d1d);
            Stroke(neck,lip,0x566239);
            for (int i=-1; i<=1; i+=2)
            {
                Dot(lip+new Vector2(i,1),0xffefca);
                Dot(jaw+new Vector2(i*2,0),0xe1d5a4);
            }
            if (kind is not (WildAttack.Haul or WildAttack.Drown) || age > .44f) return;
            bool wet = kind == WildAttack.Drown;
            foreach (var o in at.Objects)
                if (o.GetPart<LiquidPoolPart>() is { Volume: > 0 }) { wet = true; break; }
            for (int i=-1; i<=1; i+=2)
            for (int j=0; j<(wet ? 5 : 2); j++)
            {
                float u = InverseLerp(.025f*j,.32f+.025f*j,age);
                if (u<=0 || u>=1) continue;
                float height = wet ? 6+2*(j%3) : 2;
                var p = target+new Vector2(i*(3+(4+j)*u),9-4*height*u*(1-u));
                Dot(p,wet ? 0xd7ffef : 0xe2bd84,1-u*u);
                if (!wet) continue;
                Dot(p+Vector2.up,0x59bcb9,1-u);
                if (j==0)
                    Stroke(p+new Vector2(0,4*height*u*(1-u)),target+new Vector2(i*(7+6*u),10),0x9fe2cf,1-u);
            }
        }
    }
}
