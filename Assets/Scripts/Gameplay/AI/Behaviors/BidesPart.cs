using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Lets the quarry come to it (Docs/SYSTEMIC-DEPTH.md §S52): a snake in the litter, a spider under a low roof. With <see cref="Follows"/> it keeps that far behind and waits there; with
    /// <see cref="Mirrors"/> it comes on only while the quarry moves. Hurt it from a distance and it is done waiting.
    /// </summary>
    public sealed class BidesPart : HabitPart
    {
        public override string Name => "Bides";

        /// <summary>Anyone this near is worth getting up for.</summary>
        public int Reach = 2;
        /// <summary>How near it comes before it waits; 0 for where it is.</summary>
        public int Follows;
        /// <summary>It stops waiting once the quarry is below this percent of its health; 0 for never.</summary>
        public int Weakened;
        /// <summary>Turns of waiting after which it goes and looks for something easier; 0 for never.</summary>
        public int Patience;
        public bool Mirrors;
        /// <summary>Never goes after anyone. Hurt from where it cannot reach, it backs away.</summary>
        public bool Rooted;

        /// <summary>Turns it has waited since it last had reason to move, and since this hunt began.</summary>
        public int Held, Waited;
        public int QuarryX, QuarryY;
        public bool Roused;

        internal override string Habit => Rooted ? "rooted" : Mirrors ? "mirrors" : Follows > 0 ? "trails" : "bides";
        internal override void HuntBegan() { Held = Waited = 0; Roused = false; QuarryX = QuarryY = -1; }

        protected override bool Act(KillGoal hunt, Entity quarry, Zone zone, Cell at, Random rng, int gap)
        {
            if (gap <= Reach) { Held = 0; return false; }
            if (Hurt)
            {
                if (Rooted) { if (gap != Unseen) AIHelpers.TryStepAway(ParentEntity, zone, at.X, at.Y, hunt.LastSeenX, hunt.LastSeenY); return true; }
                return Rouse("is done waiting.");
            }
            // One that comes along behind has to look for whoever it has lost. One that lies in wait stays put.
            if (gap == Unseen) return Follows == 0 && !Mirrors;
            if (Roused) return false;
            if (Weakened > 0 && quarry.GetStat("Hitpoints") is Stat hp && hp.Value * 100L < (long)hp.Max * Weakened) return Rouse("has waited long enough.");
            if (Mirrors)
            {
                bool moved = hunt.LastSeenX != QuarryX || hunt.LastSeenY != QuarryY; QuarryX = hunt.LastSeenX; QuarryY = hunt.LastSeenY;
                if (moved) { Held = 0; return false; }
            }
            if (Follows > 0 && gap > Follows) return false;
            if (++Held == 2) Show("Waits", quarry, zone);
            if (Patience > 0 && ++Waited > Patience) { Say("lets " + Whom(quarry) + " be, for now."); hunt.GiveUp("no-opening", new SlinkOffGoal(hunt.LastSeenX, hunt.LastSeenY)); }
            return true;
        }

        bool Rouse(string words) { if (!Roused && Held > 0) Say(words); Roused = true; Held = 0; return false; }

        internal override string Posture(Zone zone)
        {
            var hunt = ParentEntity?.GetPart<BrainPart>()?.FindGoal<KillGoal>();
            if (Held == 0 || hunt?.Target == null || hunt.Abandoned) return null;
            bool watchingYou = !hunt.Searching && hunt.Target.HasTag("Player");
            if (Mirrors) return watchingYou ? "Standing still, as you are." : "Standing still.";
            if (Follows > 0) return "Keeping its distance.";
            if (Rooted) return "Sitting where it is.";
            return watchingYou ? "Lying still, waiting for you to come closer." : "Lying still, waiting.";
        }
    }
}
