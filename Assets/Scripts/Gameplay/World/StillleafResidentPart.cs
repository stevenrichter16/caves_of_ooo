using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Saved identity of an authored Stillleaf Archive resident. After
    /// a load, the chain's conversation verbs are re-registered before the
    /// resident can be spoken to (mirrors MorrowfastResidentPart).</summary>
    public sealed class StillleafResidentPart : Part, IQuestOfferGuard
    {
        public override string Name => "StillleafResident";
        public string ResidentId = "";
        bool IQuestOfferGuard.AllowsOffer(string quest, Entity player) =>
            quest != StillleafArchiveContent.QuestId || StillleafArchiveContent.CanSeekRegister(player);

        public override void OnAfterLoad(SaveReader reader) { StillleafArchiveContent.EnsureRegistered(); }
    }
}
