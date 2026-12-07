namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a trader needs for their own work (Docs/NPC-LIVELIHOOD-ECONOMY.md). The needs are data
    /// (<see cref="Livelihoods"/>); this part names the row and remembers how far the work has used up what
    /// was bought. Demand is never stored: it is the target less what this trader really holds.
    /// </summary>
    public sealed class LivelihoodPart : Part
    {
        public override string Name => "Livelihood";
        /// <summary>The row in Content/Data/Livelihoods.json.</summary>
        public string Id = "";
        /// <summary>The start of the first day whose use is still to come; -1 before the trader is first seen.</summary>
        public int LastUseTick = -1;

        // Traders at work keep their stock current without being asked.
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == AIBoredEvent.ID) Livelihoods.UseStock(ParentEntity, WorldClock.CurrentTick);
            return true;
        }
    }
}
