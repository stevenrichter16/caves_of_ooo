namespace CavesOfOoo.Core
{
    /// <summary>
    /// Terrain that continuously asserts a status onto the tile it
    /// stands on: a brine pool keeps its cell wet, a bed of hot ash
    /// keeps its cell hot, a frost vent keeps its cell cold.
    ///
    /// <para><b>Why this exists.</b> Before it, the tile-state layer
    /// could only be written by abilities — a spell put oil on the
    /// ground, and that was the only way ground ever had a status. So
    /// every reaction in <c>Reactions.json</c> and every propagation
    /// rule was reachable only from something the player had just cast.
    /// The world itself was inert.</para>
    ///
    /// <para>The extracted design conversation
    /// (Docs/STATUS-SYSTEM-MODULAR-LADDER.md §6) names exactly this as
    /// the highest-value next slice — "tile state that shares code with
    /// creature state, plus one residue writer… it would immediately
    /// make the already-built lightning-plus-conductor reaction
    /// reachable from terrain instead of only from creature effects,
    /// which is the greenhouse vignette at the smallest possible
    /// scope."</para>
    ///
    /// <para>That vignette — puddles on the floor, copper pipes
    /// overhead, cast lightning into the water and the arc leaps into
    /// the pipe — needs the puddle to be a real Wet tile that the player
    /// did not create. This part is what makes a room able to explain
    /// itself.</para>
    ///
    /// <para><b>It re-asserts rather than writes once.</b> Coatings
    /// decay every turn; a pool that seeded itself once would dry up and
    /// stop being a pool. Re-asserting each turn is also what makes the
    /// interactions honest in both directions — freeze a brine pool and
    /// it re-wets as it thaws, boil it away with fire and it comes
    /// back, because the pool is still physically there.</para>
    /// </summary>
    public class TileStateSourcePart : Part, IDescribeState
    {
        public override string Name => "TileStateSource";

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;
        public string DescribeState(DescribeContext context)
        {
            string still = DescribeStillHeat(context);
            var owner = ParentEntity;
            var cell = context?.Owner == owner && owner != null ? context.Zone?.GetEntityCell(owner) : null;
            if (Cold <= 0 || cell == null) return still;

            string cold = RadiatesEnergy ? "Water that freezes beneath you can freeze you in place. "
                + "Cold-proofed clothing can shorten the freeze." : null;
            if (RouteWorkMenu.Visible(cell) && ScraperPart.RimeElement(owner) != null)
            {
                const string cue = "A sound blade can shave a rime flake for cold-proofing here or from one step away.";
                cold = cold == null ? cue : cold + " " + cue;
            }
            if (cold == null) return still;
            return still == null ? cold : cold + "\n" + still;
        }

        // Heat users get this line only when they carry suitable material or a still kit,
        // and the site can actually accommodate a still within reach.
        string DescribeStillHeat(DescribeContext context)
        {
            var viewer = context?.Viewer; if (viewer == null || !NaturalHeat.IsSource(ParentEntity)) return null;
            var pack = viewer.GetPart<InventoryPart>(); if (pack == null) return null;
            bool carries = false;
            foreach (var o in pack.Objects)
            {
                if (o == null) continue;
                var vessel = o.GetPart<LiquidVesselPart>();
                if ((vessel != null && vessel.LiquidId == LiquidSettlingPart.Feed && vessel.Volume > 0) || o.GetPart<PackableFixturePart>()?.Kind == CampKinds.Still) { carries = true; break; }
            }
            if (!carries) return null;
            var zone = context.Zone ?? ParentEntity.SpatialZone; var cell = zone?.GetEntityCell(ParentEntity); if (zone == null || cell == null) return null;
            if (!NaturalHeat.StillCanStandNear(zone, cell, LiquidSettlingPart.FireReach)) return null;
            return "A steady heat: a still within " + LiquidSettlingPart.FireReach + " cells settles bog-mire on it with no fuel. It is not hot enough to bake clay.";
        }

        /// <summary>Liquid coating to keep on the cell — "water",
        /// "oil", "brine". Empty for none.</summary>
        public string Coating = "";
        // A finite basin stops wetting the ground when its contents run out.
        public bool RequiresLiquid;

        /// <summary>Legacy water sources on literal aqueous pools describe the
        /// reaction family, not a second liquid. Resolve their actual identity
        /// without treating an independent water spill as pure brine or mire.</summary>
        public string EffectiveCoating
        {
            get
            {
                var pool = ParentEntity?.GetPart<LiquidPoolPart>();
                if (RequiresLiquid) return pool?.Volume > 0 ? pool.LiquidId : "";
                return Coating == "water" && pool != null
                    && LiquidRegistry.Get(pool.LiquidId)?.GroundReactionFamily == "water"
                    ? pool.LiquidId : Coating;
            }
        }


        /// <summary>Turns of coating asserted per refresh. Kept short:
        /// this is a lease the terrain renews, not a permanent stamp, so
        /// destroying the terrain lets the tile dry out on its own.</summary>
        public int CoatingTurns = 3;

        /// <summary>Heat asserted onto the cell each turn (0 = none).
        /// Hot ash and vents use this; it is the same energy an ignition
        /// ability writes, so oil on hot ash catches by the existing
        /// rule rather than a special case.</summary>
        public int Heat = 0;

        /// <summary>Cold asserted onto the cell each turn (0 = none).</summary>
        public int Cold = 0;

        /// <summary>Charge asserted onto the cell each turn (0 = none).
        /// Reserved for live wiring and storm-touched metal; no shipped
        /// blueprint uses it yet.</summary>
        public int Charge = 0;

        /// <summary>Non-liquid mark to keep on the cell — "petals",
        /// "ash". Empty for none. A separate layer from
        /// <see cref="Coating"/> because <see cref="ZoneTileState"/>
        /// itself keeps them separate (residues are not liquids); this
        /// part had no writer for that layer until
        /// Docs/FELLING-W1-W2-PLAN.md SM1 gave it one, for FlowerField's
        /// petal mark.</summary>
        public string Residue = "";

        /// <summary>Turns of residue asserted per refresh. Same lease
        /// model as <see cref="CoatingTurns"/>.</summary>
        public int ResidueTurns = 0;

        /// <summary>
        /// Push this source's ENERGY into the four orthogonally adjacent
        /// tiles as well as its own — a vent breathes outward.
        ///
        /// <para>Coatings never radiate: a pool does not spread, and a
        /// tar seep that oiled its neighbours would creep across the
        /// zone. Only heat, cold and charge cross the boundary.</para>
        ///
        /// <para><b>Why this exists.</b> AshBed and FrostVent both
        /// described interactions they could not perform — "still hot,
        /// water poured on it comes back up as steam" and "breathes
        /// cold, standing water near it will not stay liquid". Neither
        /// was true: heat only propagates from `embers` residue and
        /// there is no cold propagation at all, so a vent could never
        /// touch the puddle beside it. Same defect as the live pipe that
        /// shocked nobody — terrain advertising a rule the engine had no
        /// path to run.</para>
        ///
        /// <para>Energy is capped at <c>ZoneTileState.MaxEnergy</c> by
        /// <c>AddHeat</c>/<c>AddCold</c>/<c>AddCharge</c>, so radiating
        /// every turn saturates rather than accumulating.</para>
        /// </summary>
        public bool RadiatesEnergy = false;

        /// <summary>
        /// Push this source's status onto <paramref name="zone"/> at
        /// (<paramref name="x"/>, <paramref name="y"/>).
        ///
        /// <para>Called by <c>ZoneTileStateSystem.SeedTerrainSources</c>
        /// at the start of each world resolution, BEFORE reactions run —
        /// so a pool that is wet this turn can be electrified this turn
        /// rather than next.</para>
        /// </summary>
        public void Seed(Zone zone, int x, int y)
        {
            if (zone?.TileState == null) return;

            RefreshCoating(zone, x, y);

            if (!string.IsNullOrEmpty(Residue) && ResidueTurns > 0)
                zone.TileState.WriteResidue(x, y, Residue, ResidueTurns);

            SeedEnergyAt(zone, x, y);

            if (!RadiatesEnergy) return;

            // Orthogonal only — a vent warms what it touches, not the
            // diagonals behind a corner.
            SeedEnergyAt(zone, x + 1, y);
            SeedEnergyAt(zone, x - 1, y);
            SeedEnergyAt(zone, x, y + 1);
            SeedEnergyAt(zone, x, y - 1);
        }

        internal void RefreshCoating(Zone zone, int x, int y)
        {
            string coating = EffectiveCoating;
            if (RequiresLiquid)
            {
                // Own just this basin's projection. Drying cannot remove
                // a film or spill left by a different source on this tile.
                if (string.IsNullOrEmpty(coating))
                    zone.TileState.RemoveProjectedCoating(x, y, Coating, ParentEntity.ID);
                else
                    zone.TileState.WriteProjectedCoating(x, y, coating, CoatingTurns, ParentEntity.ID);
            }
            else if (!string.IsNullOrEmpty(coating) && CoatingTurns > 0)
                zone.TileState.WriteCoating(x, y, coating, CoatingTurns);
        }

        private void SeedEnergyAt(Zone zone, int x, int y)
        {
            if (Heat > 0) zone.TileState.AddHeat(x, y, Heat);
            if (Cold > 0) zone.TileState.AddCold(x, y, Cold);
            if (Charge > 0) zone.TileState.AddCharge(x, y, Charge);
        }
    }
}
