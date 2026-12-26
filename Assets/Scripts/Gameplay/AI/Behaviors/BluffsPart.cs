using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Makes a show of itself before it fights (Docs/SYSTEMIC-DEPTH.md §S52). It comes within a few cells and stops there: whoever backs away is let go, and whoever stays, comes nearer or
    /// hurts it is charged.
    /// </summary>
    public sealed class BluffsPart : HabitPart
    {
        public override string Name => "Bluffs";

        public int Within = 4, Turns = 4;
        /// <summary>Turns spent beating the ground on this hunt, and how far off the quarry was when it began.</summary>
        public int Beats, FromGap;
        public bool Settled;

        internal override string Habit => "bluffs";
        internal override void HuntBegan() { Beats = FromGap = 0; Settled = false; }

        protected override bool Act(KillGoal hunt, Entity quarry, Zone zone, Cell at, Random rng, int gap)
        {
            if (Settled) return false;
            if (Hurt) return Charge();
            if (Beats == 0 ? gap > Within : gap == Unseen) return false;
            if (Beats == 0) { FromGap = gap; Say("beats the ground and looks " + Whom(quarry) + " in the eye."); Noise.Mark(ParentEntity); }
            else if (gap > FromGap)
            {
                Settled = true; Say("lets " + Whom(quarry) + " go."); Show("LetGo", quarry, zone);
                hunt.GiveUp("let-go", new SlinkOffGoal(hunt.LastSeenX, hunt.LastSeenY)); return true;
            }
            else if (gap < FromGap || Beats >= Turns) return Charge();
            Beats++; return true;
        }

        bool Charge() { Settled = true; if (Beats > 0) Say("charges."); return false; }

        internal override string Posture(Zone zone) => Beats > 0 && !Settled && Hunting ? "Beating the ground." : null;
    }
}
