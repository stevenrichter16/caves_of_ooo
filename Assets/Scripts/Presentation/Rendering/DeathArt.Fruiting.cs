using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal enum FinalBloom
    {
        None, FernLung, RunningStitch, Taproot, BriarSnare, Reliquary,
        Bellwether, WidowsVeil, PuffballLitter, BurialShroud, Heartstrings
    }

    internal sealed partial class DeathArt
    {
        FinalBloom bloom;

        // Read the live host, the actual killing hand and the spell in transit.
        // A linked creature killed directly is not a recipient of its own echo.
        internal static FinalBloom Fruiting(Entity victim, DeathStyle style, Entity blade, bool echo, bool torn)
        {
            if (SpellFxSettings.Mode == SpellFxMode.Off || IsCreatureStyle(style) ||
                style is DeathStyle.Burn or DeathStyle.Dissolve or DeathStyle.Shock or DeathStyle.Freeze or DeathStyle.Poison)
                return FinalBloom.None;
            if (style is not (DeathStyle.BloomWarden or DeathStyle.BloomHound) &&
                !victim.HasTag("Fungal") && victim.GetPart<MaterialPart>()?.MaterialID != "Fungal")
                return FinalBloom.None;
            if (echo) return FinalBloom.Heartstrings;
            if (torn) return FinalBloom.BurialShroud;
            bool beast = victim.GetProperty("Anatomy") == "Quadruped";
            return MyceliumGraft.Read(blade) switch
            {
                MyceliumKind.Sporefan => beast ? FinalBloom.RunningStitch : FinalBloom.FernLung,
                MyceliumKind.Bloodroot => beast ? FinalBloom.BriarSnare : FinalBloom.Taproot,
                MyceliumKind.ChoirCrown => beast ? FinalBloom.Bellwether : FinalBloom.Reliquary,
                MyceliumKind.FairyRing => beast ? FinalBloom.PuffballLitter : FinalBloom.WidowsVeil,
                _ => FinalBloom.None
            };
        }

        void DrawBloom(float t)
        {
            switch (bloom)
            {
                case FinalBloom.FernLung: FernLung(t); break;
                case FinalBloom.RunningStitch: RunningStitch(t); break;
                case FinalBloom.Taproot: Taproot(t); break;
                case FinalBloom.BriarSnare: BriarSnare(t); break;
                case FinalBloom.Reliquary: Reliquary(t); break;
                case FinalBloom.Bellwether: Bellwether(t); break;
                case FinalBloom.WidowsVeil: WidowsVeil(t); break;
                case FinalBloom.PuffballLitter: PuffballLitter(t); break;
                case FinalBloom.BurialShroud: BurialShroud(t); break;
                case FinalBloom.Heartstrings: Heartstrings(t); break;
            }
        }

        const int Husk = 0x401c38, Pith = 0xffebbb, Sap = 0xe13b5c;

        // Each curve is sampled in body space. Return its growing tip so the
        // next branch or fruit follows the stem even while the host folds.
        Vector2 Tendon(Vector2 root, Vector2 bend, Vector2 top, float growth, int dark, int ink)
        {
            int n = Max(1,CeilToInt(((bend-root).magnitude+(top-bend).magnitude)*growth*1.65f));
            Vector2 p = root;
            for (int i=0; i<=n; ++i)
            {
                p = Curve(root,bend,top,growth*i/n);
                Mark(p+Vector2.down,dark);
                Mark(p,ink);
            }
            return p;
        }

        // A short envelope of coloured spores. It expires well before the
        // corpse is sampled. Persistent gas belongs to the simulation.
        void Shed(Vector2 p,float age,int color,int seed)
        {
            if (age <= 0 || age >= .64f || SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i=0; i<9; ++i)
            {
                float u = age/(.36f+.27f*Noise(7*i+seed));
                if (u >= 1) continue;
                float x = (Noise(i*3+seed*12)-.5f)*20*u;
                float y = (8+8*Noise(i+seed))*u*(2-1.4f*u);
                Dot(p.x+x,p.y+y,i%3==1 ? Pith : color);
            }
        }
    }
}
