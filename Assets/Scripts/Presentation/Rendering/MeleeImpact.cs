using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal enum ThrustMaterial : byte { Flesh, Metal, Bone, Other }

    // One local clock for both actors, the point, and the sound cues. No
    // pausing simulation or rescheduling the game's combat results.
    internal readonly partial struct MeleeImpact
    {
        // Last windup keys, in fractions of the time to first contact.
        internal const float StilettoDrive = .69f, SpineDrive = .65f;
        private const float KnifePlungeRate = .8f;
        internal const float DaggerDuration = .350f, DaggerContact = .115f / DaggerDuration;
        internal const float SpearContact = .425f, SpearStop = .52f, SpearPush = .59f,
            SpearPull = .67f, SpearClear = .78f, SpearGuard = .86f;
        internal readonly bool Active, North, Spear, Overhead, HeadStrike, Sword;
        internal readonly Vector2 SwordShoulders;
        internal readonly float Contact, Stop, Push, Pull, Clear, Guard;
        internal readonly ThrustMaterial Material;
        internal readonly Vector2 Direction, Shift;
        internal readonly float Elapsed, Progress, Compression, Tug, Recoil, Flash, Depth;
        internal readonly int Stain;
        internal readonly LimbRegion Loss;
        internal readonly CriticalTake Critical;

        const float OverheadSeat = .055f, OverheadWrench = .14f;
        const float HatchetHoldWindups = 1.2f;

        // Measure the pause from full seating to the first pull on the haft.
        // The stroke already includes some time at rest between these keys.
        internal static float HoldExtension(ToolFieldGuide.MeleeWeaponVisual weapon, ThrustMaterial material)
            => weapon.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet && material != ThrustMaterial.Metal
                ? HatchetHoldWindups * weapon.Contact / weapon.WindupRate - (OverheadWrench - OverheadSeat) : 0f;

        internal static ThrustMaterial Surface(Entity target)
        {
            var material = target.GetPart<MaterialPart>()?.MaterialID;
            if (target.HasTag("Metal") || material is "Metal" or "Iron" or "Brass" or "Steel")
                return ThrustMaterial.Metal;
            if (target.HasTag("Bone") || target.HasTag("Skeleton") || material == "Bone")
                return ThrustMaterial.Bone;
            if (target.HasTag("GhostDeath") || target.HasTag("Bloodless")) return ThrustMaterial.Other;
            return material is "Flesh" or "CharredFlesh" or "Generic" or null
                ? ThrustMaterial.Flesh : ThrustMaterial.Other;
        }

        internal static int Blood(string code) => code switch
        {
            "&G" or "&g" => 0x67882f,
            "&C" or "&c" => 0x278293,
            "&m" or "&M" => 0x862b76,
            "&y" or "&Y" => 0xa97723,
            _ => 0xaa1825
        };

        internal MeleeImpact(float progress, Vector2 direction, bool north, ThrustMaterial material, int stain,
            ToolFieldGuide.MeleeWeaponVisual weapon, float holdExtension = 0, LimbRegion loss = 0, CriticalTake critical = default)
        {
            Critical = critical;
            Loss = progress >= weapon.Contact ? loss : 0;
            Active = true;
            North = north;
            Material = material;
            Stain = stain;
            Direction = direction;
            // These landmarks are fractions of this weapon's presentation.
            // Changing playback speed moves contact, both bodies and audio together.
            Elapsed = progress;
            // Hold the braced pose after the flash. Particles keep their own
            // flight time, and a long frame can cross either end of the pause.
            if (holdExtension > 0)
            {
                float brace = weapon.Contact + .11f;
                if (progress > brace) progress = Mathf.Max(brace, progress - holdExtension);
            }
            Progress = progress = Mathf.Clamp01(progress);
            Sword = weapon.IsSword;
            SwordShoulders = Vector2.zero;
            Overhead = weapon.IsOverhead;
            HeadStrike = weapon.AimsHigh(direction);
            bool spear = weapon.IsSpear;
            Spear = spear;
            float Ramp(float start, float end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, progress));
            if (weapon.IsMace)
            {
                // The ribs move with the flanges for a short check. The head
                // bounces clear while the shoulders are still travelling away.
                Contact = weapon.Contact;
                bool hard = material == ThrustMaterial.Metal;
                Stop = Contact + (hard ? .03f : .075f);
                Push = Pull = Stop + (hard ? 0 : .035f);
                Clear = Pull + .125f;
                Guard = .84f;
                Depth = Tug = 0;
                float weight = hard ? .28f : material == ThrustMaterial.Bone ? .65f : 1;
                Compression = weight * Ramp(Contact, Stop) * (1 - Ramp(Pull, Guard));
                Recoil = Ramp(Pull, Clear) * (1 - Ramp(Clear, .96f));
                var kick = direction * (2 * Compression + 2.2f * weight * Recoil)
                    + Vector2.up * (Mathf.Abs(direction.x) * Compression - weight * Recoil);
                Shift = new Vector2(Mathf.Round(kick.x), Mathf.Round(kick.y));
                Flash = progress < Contact ? 0 : .68f * (1 - Ramp(Contact, Stop + .04f));
                return;
            }
            if (Overhead)
            {
                Contact = weapon.Contact;
                bool glance = material == ThrustMaterial.Metal && weapon.Geometry != ToolFieldGuide.MeleeGeometry.Hatchet;
                Stop = Contact + (glance ? .03f : OverheadSeat);
                Push = Contact + (glance ? .04f : OverheadWrench);
                Pull = Contact + (glance ? .06f : .207f);
                Clear = Contact + (glance ? .12f : .248f);
                Guard = Mathf.Lerp(Clear, 1, .51f);
                bool hammer = weapon.Motion == ToolFieldGuide.MeleeMotion.HammerSmash;
                bool hard = material == ThrustMaterial.Metal;
                float weight = hard ? .36f : material == ThrustMaterial.Bone ? .76f : 1;
                bool hatchet = weapon.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet;
                bool maul = weapon.Geometry == ToolFieldGuide.MeleeGeometry.Maul;
                float seat = Ramp(Contact, Stop);
                float bite = hard ? 0 : hammer ? 1.25f : hatchet ? 1.85f : 3.5f;
                Depth = bite * weight * seat * (1 - Ramp(Pull, Clear));
                Compression = weight * seat * (1 - Ramp(Push, Guard));
                Tug = glance ? 0 : weight * Ramp(Push, Pull) * (1 - Ramp(Clear, Guard));
                Recoil = Ramp(Clear, Guard) * (1 - Ramp(Guard, 1));
                // Keep the lodged edge and the struck row locked together on
                // the pixel grid. The head lifts with the wrench, then drops.
                var motion = direction * (.8f * Compression - 1.25f * Tug + 2.1f * Recoil)
                    + Vector2.up * (1.5f * Tug - (hammer ? 3 : 2) * Compression - 1.4f * Recoil);
                if (north)
                    motion = new Vector2(1.1f * Tug - .85f * Compression - Recoil,
                        1.5f * Tug - (hammer ? 2.6f : 1.8f) * Compression - Recoil);
                if (!hatchet)
                {
                    // Under a hammer the legs collapse. Only a lodged edge
                    // takes the shoulder with it as the hands wrench back.
                    float drop = maul ? 4 : hammer ? 3.5f : 3;
                    float lift = hammer ? 0 : 2.3f * Tug;
                    float drag = hammer ? 0 : 1.8f * Tug;
                    float pressure = hammer ? .55f : 1.6f;
                    float stagger = weight * Recoil;
                    motion = direction * (pressure * Compression - drag + 3.25f * stagger)
                        + Vector2.up * (lift - drop * Compression - 1.2f * stagger);
                    if (north) motion = new Vector2(drag - pressure * Compression - 2 * stagger,
                        lift - drop * Compression - stagger);
                }
                Shift = new Vector2(Mathf.Round(motion.x), Mathf.Round(motion.y));
                Flash = progress < Contact ? 0 : (hatchet ? .62f : .85f) * (1 - Ramp(Contact, Stop + .035f))
                    + .2f * Ramp(Pull, Clear) * (1 - Ramp(Clear, Guard));
                return;
            }
            if (Sword)
            {
                // The first check stops both actors. The shoulder winds
                // against the embedded blade before the cut breaks through.
                bool hard = material == ThrustMaterial.Metal;
                float giveWay = hard ? .26f : material == ThrustMaterial.Bone ? .64f : 1;
                Contact = weapon.Contact;
                Stop = Contact + (hard ? .024f : .046f);
                Push = Stop + (hard ? 0 : .077f);
                Pull = Push + (hard ? 0 : .043f);
                Clear = Pull + .105f;
                Guard = hard ? .73f : .84f;
                float seat = Ramp(Contact, Stop);
                float wrench = Ramp(Push, Pull) * (1 - Ramp(Pull, Clear));
                float rip = Ramp(Pull, Clear) * (1 - Ramp(Clear, Guard));
                Depth = hard ? 0 : giveWay * (3.5f * seat + wrench) * (1 - Ramp(Pull, Clear));
                Compression = giveWay * (1.48f * seat + .2f * wrench) * (1 - Ramp(Pull, Guard));
                Tug = giveWay * wrench;
                Recoil = giveWay * Ramp(Pull, Clear) * (1 - Ramp(Clear, .97f));
                // The wrist turns against resistance without dragging the
                // receiver back and forth. Let the shoulders follow a beat
                // behind the ribs and settle once, without a second kick.
                float brace = giveWay * seat * (1 - Ramp(Clear, .95f));
                float lean = giveWay * Ramp(Contact + .018f, Stop + .034f) * (1 - Ramp(Clear + .018f, .98f));
                var arc = Vector2.up * ((weapon.RisingCut ? 1 : -1) * Mathf.Abs(direction.x));
                var ribs = (direction * 2 + arc) * brace;
                Shift = north ? Vector2.zero : new Vector2(Mathf.Round(ribs.x), Mathf.Round(ribs.y));
                SwordShoulders = (north ? new Vector2(-3, -1) : direction * 3 + arc) * lean;
                Flash = progress < Contact ? 0 : .86f * (1 - Ramp(Contact, Stop + .028f)) + .14f * rip;
                return;
            }
            if (!weapon.IsThrust)
            {
                // A point checks and retracts, an edge cuts across the surface,
                // and a club or glove bounces off it. All three move the same row
                // of the defender that the weapon touches.
                bool point = weapon.IsKnife;
                bool fist = weapon.Motion == ToolFieldGuide.MeleeMotion.UnarmedStrike;
                bool sweep = weapon.Motion == ToolFieldGuide.MeleeMotion.PolearmSweep;
                bool club = weapon.Motion == ToolFieldGuide.MeleeMotion.BluntSwing;
                bool rake = weapon.Geometry == ToolFieldGuide.MeleeGeometry.SaltRake;
                bool hard = material == ThrustMaterial.Metal;
                float weight = hard ? .25f : material == ThrustMaterial.Bone ? .68f : 1;
                Contact = weapon.Contact;
                float drawEnd = weapon.Geometry == ToolFieldGuide.MeleeGeometry.ChoirSpine ? SpineDrive : StilettoDrive;
                float thrust = Contact * (1 - drawEnd);
                Stop = Contact + (hard ? .04f : point ? thrust / KnifePlungeRate : fist ? .048f : sweep ? .055f : .06f);
                Push = Stop;
                Pull = Stop + (hard ? 0 : point ? .075f : rake ? .095f : sweep ? .09f : club ? .054f : .04f);
                Clear = Pull + (point || fist ? .09f : .125f);
                Guard = .86f;
                // Carry the momentum through first contact, then ease to
                // rest at the guard. The struck row yields with the point.
                float t = Mathf.InverseLerp(Contact, Stop, progress);
                float seat = point && !hard ? t * (1 + t * (1 - t))
                    : Ramp(point || fist ? Contact + .023f : Contact, Stop);
                Compression = weight * seat * (1 - Ramp(Pull, Guard));
                Tug = point || rake ? weight * Ramp(Push, Pull) * (1 - Ramp(Pull, Clear)) : 0;
                Recoil = Ramp(Pull, Clear) * (1 - Ramp(Clear, .94f));
                float bite = material switch
                {
                    ThrustMaterial.Flesh => 1,
                    ThrustMaterial.Bone => .32f,
                    ThrustMaterial.Metal => 0,
                    _ => .52f
                };
                Depth = point ? weapon.KnifeDepth(direction) * bite * seat * (1 - Ramp(Pull, Clear)) : 0;
                float force = point ? 1 : rake ? 1.5f : fist ? 2 : 2.5f;
                if (!point) Compression *= fist || sweep ? 1.22f : 1.12f;
                float lift = weapon.Geometry switch
                {
                    ToolFieldGuide.MeleeGeometry.Cudgel => -2,
                    ToolFieldGuide.MeleeGeometry.SaltRake => -1,
                    ToolFieldGuide.MeleeGeometry.Unarmed => 1,
                    ToolFieldGuide.MeleeGeometry.Pipe or ToolFieldGuide.MeleeGeometry.Glaive => 1,
                    _ => 0
                };
                var kick = direction * (force * Compression - (rake ? 3 : 1) * Tug + weight * (force + .5f) * Recoil)
                    + Vector2.up * (lift * Compression * Mathf.Abs(direction.x) - weight * Recoil);
                Shift = new Vector2(Mathf.Round(kick.x), Mathf.Round(kick.y));
                Flash = progress < Contact ? 0 : (point ? .61f : .78f) * (1 - Ramp(Contact, Stop + .045f));
                return;
            }
            Contact = spear ? SpearContact : DaggerContact;
            Stop = spear ? SpearStop : .150f / DaggerDuration;
            Push = spear ? SpearPush : .185f / DaggerDuration;
            Pull = spear ? SpearPull : .220f / DaggerDuration;
            Clear = spear ? SpearClear : .260f / DaggerDuration;
            Guard = spear ? SpearGuard : .285f / DaggerDuration;
            float enter = Ramp(Contact, Stop);
            float shove = Ramp(Push, Pull);
            float release = Ramp(Pull + .018f, Clear);
            float give = material == ThrustMaterial.Metal ? .24f : material == ThrustMaterial.Bone ? .60f : 1;
            float reach = material switch
            {
                ThrustMaterial.Flesh => 1, ThrustMaterial.Metal => 0,
                ThrustMaterial.Bone => .34f, _ => .54f
            };
            float snag = spear ? .736f : .247f / DaggerDuration;
            float rebound = spear ? .852f : .291f / DaggerDuration;
            Depth = ((spear ? 2.35f : 2.5f) * enter + (spear ? 1.45f : 1.6f) * shove)
                * (1 - release) * reach;
            Compression = (.76f * enter + .24f * shove) * (1 - Ramp(snag - .012f, .91f)) * give;
            Tug = Ramp(Pull, snag) * (1 - Ramp(snag, Clear + .034f)) * reach;
            Recoil = Ramp(Clear - .014f, rebound) * (1 - Ramp(rebound, 1));
            float drive = (spear ? 1f : .65f) * enter * (1 - Ramp(Pull, snag)) * give;
            Shift = direction * (drive - 1.6f * Tug + (spear ? 2.25f : 1.8f) * Recoil)
                + Vector2.down * (.85f * Compression);
            Flash = progress < Contact ? 0 : .58f * (1 - Ramp(Contact, Stop))
                + .22f * shove * (1 - Ramp(Pull, snag));
        }
    }
}
