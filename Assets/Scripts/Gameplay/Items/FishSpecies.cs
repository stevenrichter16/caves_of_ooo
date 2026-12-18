namespace CavesOfOoo.Core
{
    /// <summary>
    /// Which fish a pond holds. Tine's flood-remnant lake supports ordinary lake perch.
    /// The cascade basins of the Stump ("things live in it that live nowhere drier") are unequal
    /// by design: a gorge is three of them along one drainage. One basin in
    /// <see cref="CutlassInEvery"/> is deep enough for the flat-bodied cutlass perch; the
    /// rest give the ordinary lake perch that the weir at Tine wants.
    ///
    /// <para>The species is derived, not stored: the same key the pond's capacity uses
    /// (<see cref="FishStockPart.For"/>) -- the zone and the anchor's cell -- so a basin is
    /// one kind of water for good, through travel, save and a zone that was never loaded,
    /// and no trap can be moved from basin to basin to fish for a better answer. A trap
    /// beside the water names the fish that is due, which is how a fisher finds the deep
    /// basin without being told.</para>
    /// </summary>
    public static class FishSpecies
    {
        public const string Ordinary = "LakePerch", Cutlass = "CutlassPerch";
        /// <summary>One basin in three is cutlass water: common enough to find on a gorge, rare enough to be worth the walk.</summary>
        public const int CutlassInEvery = 3;

        /// <summary>The blueprint a pond's next fish will be. Ordinary when there is no pond.</summary>
        public static string ForPond(Zone zone, Entity anchor)
        {
            if (zone == null || anchor == null || SillPerchRun.Owns(anchor) || zone.ZoneID == TineCompositionPlan.ZoneID) return Ordinary;
            var at = zone.GetEntityCell(anchor);
            string key = zone.ZoneID + ":species:" + (at?.X ?? 0) + "," + (at?.Y ?? 0);
            return FormationSelector.StableIndex(key, CutlassInEvery) == 0 ? Cutlass : Ordinary;
        }

        /// <summary>What to call it in a reader, without building one to ask.</summary>
        public static string NameOf(string blueprint) => blueprint switch
        {
            Cutlass => "cutlass perch",
            Ordinary => "lake perch",
            _ => null,
        };
    }
}
