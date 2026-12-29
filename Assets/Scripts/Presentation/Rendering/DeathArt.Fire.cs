using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal enum FireFinish
    {
        None, HeartCoal, LastBreath, Handprints, Furnace, FaultLine,
        Backwash, Flashover, Boiler, BrandSplit, SpitRoast, SlowWick
    }

    internal sealed partial class DeathArt
    {
        FireFinish fire;
        float scorch;
        const int Soot = 0x1c101c, Coal = 0x55202a, Crimson = 0xb82a26,
            Flame = 0xf65a23, GoldHeat = 0xffbb39, BoneWhite = 0xffefb3;

        // A lethal packet of heat can drive the humanoid performances even
        // when the source has no signature of its own (e.g. a fire trap).
        // A victim who was merely alight keeps the ordinary burn.
        static bool FatalHeat(DeathStyle style, Damage cause) =>
            style == DeathStyle.Burn && cause != null &&
            (cause.IsHeatDamage() || cause.FatalAffliction == BodyAffliction.Burning) &&
            SpellFxSettings.Mode != SpellFxMode.Off;

        internal static bool CanActOutFire(Entity victim, DeathStyle style, Damage cause) =>
            FatalHeat(style, cause) && CanActOutFire(victim);

        bool HasFirePerformance => pyre != PyreTake.Source || fire != FireFinish.None;

        internal static FireFinish Ignition(DeathStyle style, Damage cause, Entity weapon, string spellId)
        {
            if (!FatalHeat(style, cause)) return FireFinish.None;
            if (cause.BurningTick) return FireFinish.SlowWick;
            if (cause.HasAttribute("Spell"))
                return spellId switch
                {
                    "Pyromancy_Kindle" => FireFinish.HeartCoal,
                    "Pyromancy_EmberSpit" => FireFinish.LastBreath,
                    "Pyromancy_FlamingHands" => FireFinish.Handprints,
                    "Pyromancy_FlameJet" => FireFinish.Furnace,
                    "Pyromancy_EmberVein" => FireFinish.FaultLine,
                    "Pyromancy_Backdraft" => FireFinish.Backwash,
                    "Pyromancy_Conflagration" => FireFinish.Flashover,
                    "Pyromancy_Pyroclasm" => FireFinish.Boiler,
                    _ => FireFinish.None
                };
            if (weapon == null && !cause.HasAttribute("Thrown") && !cause.HasAttribute("Melee"))
                return FireFinish.None;
            if (cause.HasAttribute("Piercing")) return FireFinish.SpitRoast;
            if (cause.HasAttribute("Cutting")) return FireFinish.BrandSplit;
            return FireFinish.None;
        }

        void DrawFire(float t)
        {
            switch (fire)
            {
                case FireFinish.HeartCoal: HeartCoal(t); break;
                case FireFinish.LastBreath: LastBreath(t); break;
                case FireFinish.Handprints: Handprints(t); break;
                case FireFinish.Furnace: Furnace(t); break;
                case FireFinish.FaultLine: FaultLine(t); break;
                case FireFinish.Backwash: Backwash(t); break;
                case FireFinish.Flashover: Flashover(t); break;
                case FireFinish.Boiler: Boiler(t); break;
                case FireFinish.BrandSplit: BrandSplit(t); break;
                case FireFinish.SpitRoast: SpitRoast(t); break;
                case FireFinish.SlowWick: SlowWick(t); break;
            }
        }

        // Retain details from the source sprite even at full carbonisation.
        static Color32 Scorched(Color32 c, float amount)
        {
            int light = c.r + c.g * 2 + c.b;
            return Tone(c, light < 220 ? 0x140f19 : light < 480 ? 0x321923 :
                light < 760 ? 0x55262a : 0x905044, amount);
        }

        // Each tongue bends about a fixed contact pixel. The hot core
        // travels inside the darker outline, with no screen-space flash.
        void Flare(Vector2 root, float height, float lean, float t, int seed)
        {
            if (height < .6f || t >= 1) return;
            float phase = 41*t + 2.1f*seed;
            float wave = Sin(phase);
            int h = Max(1, R(height*(.92f+.105f*wave)));
            float baseWidth = Clamp(height*.21f,.5f,2.7f);
            for (int y = 0; y <= h; ++y)
            {
                float u = (float)y/h;
                float curl = Sin(phase-6*u)*baseWidth*.9f*u;
                int x = R(root.x + lean*u + curl);
                int w = R(baseWidth*(1-u)*(.76f+.42f*Sin(5*u+phase)));
                for (int dx = -w; dx <= w; ++dx)
                {
                    float heat = u + Abs(dx)/(baseWidth+.4f);
                    Dot(x+dx,root.y+y,heat < .23f ? BoneWhite : heat < .53f ? GoldHeat :
                        heat < .95f ? Flame : Crimson);
                }
            }
        }

        // Ambient flecks and smoke clear before the corpse is recorded.
        void Cinders(Vector2 origin, float age, int seed)
        {
            if (age <= 0 || age >= 1 || SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i=0; i<14; ++i)
            {
                float delay = Noise(3*i+seed)*.28f;
                float u = (age-delay)/(.5f+Noise(i+seed*5)*.22f);
                if (u <= 0 || u >= 1) continue;
                float x = origin.x + (Noise(5*i+seed)-.5f)*23*u + Sin(7*u+i)*2;
                float y = origin.y + (11+12*Noise(i+seed))*u;
                if (i%3 == 0)
                {
                    var smoke = Ink(i%2==0 ? 0x45343b : 0x83706a);
                    smoke.a = (byte)(155*Bell(0,1,u));
                    Put(R(x),R(y),smoke);
                    Put(R(x)+1,R(y),smoke);
                    Put(R(x),R(y)+1,smoke);
                }
                else Dot(x,y,u < .28f ? GoldHeat : u < .59f ? Flame : u < .82f ? Crimson : Coal);
            }
        }
    }
}
