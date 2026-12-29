using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    // One-based so that DeathAnimationTake can also direct a specific
    // performance. Source retains the attack's own fire death in the mix.
    internal enum PyreTake { BlindReach = 1, HoldFast, Smother, AshCrawl, AshSweep, Source }

    internal sealed partial class DeathArt
    {
        PyreTake pyre = PyreTake.Source;

        // The factory gives many creatures the humanoid tree by default.
        // Require positive identity as well as the actual working anatomy.
        internal static bool CanActOutFire(Entity victim) => CanGesture(victim);

        internal static bool CanGesture(Entity victim)
        {
            if (victim?.GetPart<Body>() is not { } anatomy ||
                MeleeImpact.Surface(victim) != ThrustMaterial.Flesh) return false;
            string shape = victim.GetProperty("Anatomy");
            if (shape is not (null or "" or "Humanoid")) return false;
            if (shape != "Humanoid" && !victim.HasTag("Player") && !victim.HasTag("Humanoid") &&
                victim.GetPart<RenderPart>()?.RenderString != "@" &&
                SpreadBiomeHumanoidSource.ModelId(victim.BlueprintName) == null) return false;
            return anatomy.CountParts("Head") == 1 && anatomy.CountParts("Arm") == 2 &&
                anatomy.CountParts("Hand") == 2 && anatomy.CountParts("Feet") == 1 &&
                LimbSilhouette.Missing(victim) == LimbRegion.None;
        }

        void DrawPyre(float t)
        {
            switch (pyre)
            {
                case PyreTake.BlindReach: BlindReach(t); break;
                case PyreTake.HoldFast: HoldFast(t); break;
                case PyreTake.Smother: Smother(t); break;
                case PyreTake.AshCrawl: AshCrawl(t); break;
                case PyreTake.AshSweep: AshSweep(t); break;
            }
        }

        // Angles are relative to the blow. Work up from a planted heel, so
        // a knee can give under the body without lifting the feet off the dirt.
        (Stance chest, Stance head) PyrePose(float heel, float shin, float thigh,
            float spine, float skull, float rest)
        {
            float span = Lerp(height, Min(22, height * .95f), rest);
            float width = Lerp(radius, Min(4.5f, radius * .72f), rest);
            float knee = body.Hip * .48f;
            float collar = body.Shoulder + .06f;
            var foot = new Vector2(side * heel, 1.8f * Abs(Axis(shin).x) - .5f);
            var boot = BurnPivot(foot, 0, side * shin, width, span);
            var leg = BurnPivot(boot.At(0, knee), knee, side * thigh, width, span);
            var waist = leg.At(0, body.Hip);
            var chest = BurnPivot(waist, body.Hip, side * spine, width, span);
            var head = BurnPivot(chest.At(0, collar), collar, side * skull, width, span);
            // One overlapping row closes the seams as the joints turn.
            BodyPixels(boot, top: knee + .03f);
            BodyPixels(leg, bottom: knee - .02f, top: body.Hip + .03f);
            BodyPixels(chest, left: -.66f, right: .66f, bottom: body.Hip - .02f, top: collar + .02f);
            BodyPixels(head, bottom: collar - .02f);
            return (chest, head);
        }

        // Close the fingers into the fabric. Keep the cuff and knuckles
        // dark even after the rest of the body has caught.
        void Clutch(Vector2 shoulder, Vector2 elbow, Vector2 hand, float wet = 0)
        {
            elbow.y = Max(1, elbow.y);
            hand.y = Max(1, hand.y);
            var sleeve = Skin(0, R(height * .53f));
            if (sleeve.a < 128) sleeve = Ink(0xad6850);
            sleeve = Scorched(sleeve, scorch);
            var arm = (elbow - shoulder).normalized;
            var cuff = new Vector2(arm.y, -arm.x);
            var hem = (hand - elbow).normalized;
            var edge = new Vector2(hem.y, -hem.x);
            Stroke(shoulder + cuff, elbow + cuff, Soot);
            Stroke(shoulder - cuff, elbow - cuff, 0x4b2930);
            Stroke(elbow + edge, hand + edge, Soot);
            Stroke(elbow - edge, hand - edge, scorch < .45f ? 0x784338 : 0x48242b);
            Stroke(shoulder, elbow, (sleeve.r << 16) | (sleeve.g << 8) | sleeve.b);
            Stroke(elbow, hand, scorch < .54f ? 0xc3764a : 0x8d4838);
            Mark(hand + hem, Soot);
            Mark(hand + edge, wet > .5f ? 0x801927 : 0x9c5441);
            Mark(hand - hem, wet > .5f ? 0x97212b : 0xbe6d4c);
            Mark(hand, wet > .5f ? 0xb32b2d : scorch > .66f ? 0x9c5342 : 0xe29b6d);
        }

        // A little soot lifts off the hot cloth, then breaks up. The source
        // stays at the wound and disappears before the corpse is saved.
        void Wisp(Vector2 at, float age, int drift)
        {
            if (age <= 0 || age >= 1 || SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i = 0; i < 6; i++)
            {
                float u = (age - .093f * i) / .53f;
                if (u <= 0 || u >= 1) continue;
                var color = Ink(i % 2 == 0 ? 0x32232b : 0x79635b);
                color.a = (byte)(190 * Bell(0, 1, u));
                int x = R(at.x + drift * (4 * u + 1.35f * Sin(8 * u)));
                int y = R(at.y + u * (12 + i % 3));
                Put(x, y, color);
                Put(x + drift, y + 1, color);
            }
        }

        // A few pixels soak into the ground from a point of contact. The
        // ordinary persistent bloodstain under the body is still independent.
        void Seep(float x, float age, int dir)
        {
            if (blood == 0 || age <= 0) return;
            for (int i = 0; i <= R(6 * age); ++i)
            {
                Dot(x + dir * i, -1, 0x451324);
                if (i != 4) Dot(x + dir * i, 0, i < 3 ? blood : 0x701527);
            }
        }

        // Sample the sleeve from this actor. Two articulated sections keep
        // the elbow bent while the wrist turns or the hand braces on dirt.
        void PyreArm(Vector2 shoulder, Vector2 elbow, Vector2 palm, int dir, float burn, float spread = 0)
        {
            int sample = R(height*.55f);
            Color32 cloth = default;
            for (int x=R(radius*.74f); x>=0 && cloth.a<128; --x) cloth = Skin(dir*x,sample);
            if (cloth.a<128) cloth = Ink(0xad6850);
            int upper = burn>.71f ? 0x823031 : (cloth.r<<16) | (cloth.g<<8) | cloth.b;
            int lower = burn<.31f ? 0xe29d69 : burn<.61f ? 0xfa7451 : burn<.87f ? BoneWhite : 0xb87157;
            var axis = (palm-elbow).normalized;
            var across = new Vector2(axis.y,-axis.x);
            Stroke(shoulder+Vector2.down,elbow+Vector2.down,Soot);
            Stroke(elbow+Vector2.down,palm+Vector2.down,Soot);
            Stroke(shoulder+Vector2.right,elbow+Vector2.right,burn>.42f ? Coal : Soot);
            Stroke(elbow+across,palm+across,burn>.72f ? Coal : Crimson);
            Stroke(shoulder,elbow,upper);
            Stroke(elbow,palm,lower);
            Mark(elbow,burn>.62f ? 0xd58d65 : 0xc35c39);
            Mark(palm-axis,Coal);
            Mark(palm,lower);
            if (spread<=.15f)
            {
                Mark(palm-across,lower);
                return;
            }
            for (int i=-1; i<=1; ++i)
            {
                var tip = palm + (axis*(i==0 ? 3 : 2)+across*(i*2)) * spread;
                tip.y = Max(0,tip.y);
                Stroke(palm,tip,lower);
            }
        }
    }
}
