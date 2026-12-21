using CavesOfOoo.Core;

namespace CavesOfOoo.Storylets
{
    /// <summary>Optional, read-only veto on a fresh offer by an owner's parts.</summary>
    internal interface IQuestOfferGuard
    {
        bool AllowsOffer(string quest, Entity player);
    }

    /// <summary>
    /// Quest-giver discoverability beacon. On the <c>"Render"</c> event the
    /// ZoneRenderer fires per cell (it reads the event's <c>ColorString</c>
    /// back), this tints the carrying NPC a distinct "quest available" color
    /// while the quest it offers is <b>not yet started</b> (offerable) — so the
    /// player can spot quest-givers among ordinary villagers. Once the quest is
    /// active or completed the override stops and the NPC shows its themed
    /// color again.
    ///
    /// <para>Uses the existing render-event color-mutation hook
    /// (ZoneRenderer.cs ~902-916), so it needs NO overlay tilemap / renderer
    /// wiring. The renderer locks the GLYPH before firing "Render", so this
    /// signals via COLOR only. Native 3D presenters separately consume the
    /// same Quest identity through QuestCueStateQuery for owner-bound available
    /// and ongoing markers, without replacing the NPC's themed material.</para>
    ///
    /// <para>Placed on quest-giver (offerer) NPCs by VillagePopulationBuilder.
    /// The per-cell handler and offer guards must stay allocation-free.</para>
    /// </summary>
    public class QuestBeaconPart : Part
    {
        public override string Name => "QuestBeacon";

        /// <summary>The quest id this NPC offers (e.g. "ClearTheWarren").</summary>
        public string Quest;

        /// <summary>Render color while the quest is offerable (not started).
        /// Bright yellow — a recognizable "quest available" highlight.</summary>
        public string AvailableColor = "&Y";

        internal QuestCueState CueState(StoryletPart journal, Entity player)
        {
            if (journal.IsQuestCompleted(Quest)) return QuestCueState.None;
            if (journal.IsQuestActive(Quest)) return QuestCueState.Active;

            var parts = ParentEntity?.Parts;
            if (parts != null)
                foreach (var part in parts)
                    if (part is IQuestOfferGuard guard && !guard.AllowsOffer(Quest, player))
                        return QuestCueState.None;
            return QuestCueState.Available;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "Render") return true;
            if (string.IsNullOrEmpty(Quest)) return true;

            var sp = StoryletPart.Current;
            if (sp == null) return true;

            if (CueState(sp, StoryletPart.LocalPlayer) == QuestCueState.Available)
                e.SetParameter("ColorString", AvailableColor);

            return true;
        }
    }
}
