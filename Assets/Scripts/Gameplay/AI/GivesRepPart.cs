using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// When an entity with this part dies, the killer gains/loses reputation
    /// with relevant factions. Attached to faction creatures via blueprints.
    ///
    /// On death by player, for each faction that hears of it from a witness (<see cref="KillWitness"/>):
    /// - Player loses Value reputation with victim's faction
    /// - Player gains Value/2 reputation with factions hostile to victim's faction
    /// A killing nobody saw changes nothing.
    /// </summary>
    public class GivesRepPart : Part
    {
        public override string Name => "GivesRep";

        /// <summary>
        /// Base reputation change when this entity is killed.
        /// </summary>
        public int Value = 10;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "Died")
            {
                var killer = e.GetParameter("Killer") as Entity;
                if (killer == null || !killer.HasTag("Player")) return true;

                string victimFaction = FactionManager.GetFaction(ParentEntity);
                if (string.IsNullOrEmpty(victimFaction) || victimFaction == "Player") return true;

                var seen = KillWitness.Of(ParentEntity, killer, e.GetParameter<Zone>("Zone"));
                bool blamed = Value != 0 && KillWitness.Teller(seen, victimFaction) != null;
                var pleased = new List<string>();
                int gain = Value / 2;
                var allFactions = FactionManager.GetAllFactions();
                for (int i = 0; gain > 0 && i < allFactions.Count; i++)
                    if (allFactions[i] != victimFaction
                        && FactionManager.GetFactionFeeling(allFactions[i], victimFaction) <= FactionManager.HOSTILE_THRESHOLD
                        && KillWitness.Teller(seen, allFactions[i]) != null)
                        pleased.Add(allFactions[i]);

                if (Value != 0) KillWitness.Report(ParentEntity, killer, seen, blamed || pleased.Count > 0);
                if (blamed) PlayerReputation.Modify(victimFaction, -Value);
                foreach (string faction in pleased) PlayerReputation.Modify(faction, gain);
            }
            return true;
        }
    }
}
