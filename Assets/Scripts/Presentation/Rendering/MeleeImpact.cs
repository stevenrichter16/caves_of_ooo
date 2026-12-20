using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal enum ThrustMaterial : byte { Flesh, Metal, Bone, Other }

    // One local clock for both actors, the point, and the sound cues. No
    // pausing simulation or rescheduling the game's combat results.
    internal readonly struct MeleeImpact
    {
        internal const float DaggerDuration = .350f, DaggerContact = .115f / DaggerDuration;
        internal const float SpearContact = .425f, SpearStop = .52f, SpearPush = .59f,
            SpearPull = .67f, SpearClear = .78f, SpearGuard = .86f;
        internal readonly bool Active, North, Spear, Overhead;
        internal readonly float Contact, Stop, Push, Pull, Clear, Guard;
        internal readonly ThrustMaterial Material;
        internal readonly Vector2 Direction, Shift;
        internal readonly float Elapsed, Progress, Compression, Tug, Recoil, Flash, Depth;
        internal readonly int Stain;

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
            ToolFieldGuide.MeleeWeaponVisual weapon, float holdExtension = 0)
        {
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
            Overhead = weapon.IsOverhead;
            bool spear = weapon.IsSpear;
            Spear = spear;
            float Ramp(float start, float end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, progress));
            if (Overhead)
            {
                Contact = weapon.Contact;
                Stop = Contact + OverheadSeat;
                Push = Contact + OverheadWrench;
                Pull = Contact + .207f;
                Clear = Contact + .248f;
                Guard = Mathf.Lerp(Clear, 1, .51f);
                bool hammer = weapon.Motion == ToolFieldGuide.MeleeMotion.HammerSmash;
                bool hard = material == ThrustMaterial.Metal;
                float weight = hard ? .36f : material == ThrustMaterial.Bone ? .76f : 1;
                float seat = Ramp(Contact, Stop);
                float bite = hard ? 0 : hammer ? 1.25f : weapon.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet ? 1.85f : 2.55f;
                Depth = bite * weight * seat * (1 - Ramp(Pull, Clear));
                Compression = weight * seat * (1 - Ramp(Push, Guard));
                Tug = weight * Ramp(Push, Pull) * (1 - Ramp(Clear, Guard));
                Recoil = Ramp(Clear, Guard) * (1 - Ramp(Guard, 1));
                // Keep the lodged edge and the struck row locked together on
                // the pixel grid. The head lifts with the wrench, then drops.
                var motion = direction * (.8f * Compression - 1.25f * Tug + 2.1f * Recoil)
                    + Vector2.up * (1.5f * Tug - (hammer ? 3 : 2) * Compression - 1.4f * Recoil);
                if (north)
                    motion = new Vector2(1.1f * Tug - .85f * Compression - Recoil,
                        1.5f * Tug - (hammer ? 2.6f : 1.8f) * Compression - Recoil);
                Shift = new Vector2(Mathf.Round(motion.x), Mathf.Round(motion.y));
                Flash = progress < Contact ? 0 : .62f * (1 - Ramp(Contact, Stop + .035f))
                    + .2f * Ramp(Pull, Clear) * (1 - Ramp(Clear, Guard));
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
