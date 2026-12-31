using System.Collections.Generic;
using CavesOfOoo.Diagnostics;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// An 80x25 grid of Cells — one screen of the game world.
    /// Mirrors Qud's Zone: entities live in cells, and zones are the
    /// fundamental spatial unit. Qud uses 80x25 (classic terminal size).
    /// </summary>
    public partial class Zone
    {
        public const int Width = 80;
        public const int Height = 25;

        public string ZoneID;

        // Optional last observation for the map. Never used for movement or line of sight.
        internal SeenTerrain[] LastSeenTerrain;

        /// <summary>
        /// Biome-based ambient color tint applied by the lighting system.
        /// Subtle shift: cave=cool blue, desert=warm amber, etc.
        /// </summary>
        public Color AmbientTint = Color.white;

        /// <summary>
        /// The brightness of a cell this zone does not light itself —
        /// 0.0 pitch black, 1.0 full daylight.
        ///
        /// <para><b>Ambient is a property of the place</b> (Felling W0.2).
        /// It used to be one number on the renderer, which is fine for a
        /// world of meadows and caves and impossible for the canon one:
        /// a catacomb village lit by a single cultivated fungal patch, a
        /// dead zone of true dark where the light-ecology collapsed, and
        /// a salt pan at noon are not the same brightness, and the
        /// difference is gameplay — light is the underground's terrain
        /// (Docs/FELLING-WORLD-DESIGN.md §6).</para>
        ///
        /// <para>The default is load-bearing: <c>OnZoneGenerated</c> runs
        /// only at generation time and only for Overworld IDs, so village
        /// interiors, the world-map zone and every test fixture take this
        /// value and nothing else.</para>
        /// </summary>
        public float AmbientLevel = DefaultAmbientLevel;

        /// <summary>
        /// The brightness of an un-authored zone. Shared with
        /// <see cref="LightMap"/> so the renderer and the world can never
        /// disagree about what "ordinary" looks like.
        /// </summary>
        public const float DefaultAmbientLevel = 0.4f;

        /// <summary>
        /// How strongly Urqu-pressure reaches this zone. 0 = none — the
        /// corpus's own Tier-1 baseline (canon: Urqu-bleed is
        /// "distributed, not a region"; the surface starts clean).
        ///
        /// <para>Mirrors <see cref="AmbientLevel"/>'s shape exactly — a
        /// field seeded now and PERSISTED (SaveSystem v6, beside
        /// AmbientLevel), with a real WRITER arriving in a later phase
        /// (W7's per-cell bleed mask, Docs/FELLING-WORLD-DESIGN.md §7.2).
        /// Nothing sets this above 0 in W1/W2 — the flower-charm
        /// instrument that reads it (<see cref="FlowerCharmPart"/>) is
        /// therefore provably dormant right now, which is thematically
        /// correct: the Thinning has not escalated yet at game start.</para>
        /// </summary>
        public float UrquBleedLevel = 0f;

        /// <summary>
        /// G.10 — prevailing wind strength, 0-100. Biases gas dispersal
        /// (frequency, attempt count, direction, thin-gas dissipation) in
        /// <see cref="GasSystem.ProcessGasBehavior"/>. Mirrors Qud's
        /// <c>Zone.CurrentWindSpeed</c> (Gas.cs:216). Default 0 reproduces
        /// the pre-G.10 no-wind dispersal EXACTLY — it is the implicit
        /// gate (CoO has no <c>WindAffectsGasDispersal</c> global setting).
        /// </summary>
        public int CurrentWindSpeed = 0;

        /// <summary>
        /// G.10 — prevailing wind direction: "N","NE","E","SE","S","SW",
        /// "W","NW". Empty / unrecognized ⇒ no directional bias (spread
        /// stays uniform-random even if <see cref="CurrentWindSpeed"/> &gt; 0).
        /// Mirrors Qud's <c>Zone.CurrentWindDirection</c> (Gas.cs:217).
        /// </summary>
        public string CurrentWindDirection = "";

        /// <summary>
        /// The grid of cells, stored as [x, y].
        /// </summary>
        public Cell[,] Cells = new Cell[Width, Height];

        /// <summary>
        /// Quick lookup: entity -> which cell it's in.
        /// </summary>
        private Dictionary<Entity, Cell> _entityCells = new Dictionary<Entity, Cell>();
        // Runtime-only membership, lazily seeded per queried type. Values remain
        // live: callers invoking gameplay callbacks must copy into a scratch list.
        private sealed class PartOwners
        {
            internal readonly List<Entity> Owners = new List<Entity>();
            internal readonly HashSet<Entity> Membership = new HashSet<Entity>();
            internal int Version;
            internal void Set(Entity owner, bool included)
            {
                if (included)
                {
                    if (!Membership.Add(owner)) return;
                    Owners.Add(owner);
                }
                else
                {
                    if (!Membership.Remove(owner)) return;
                    Owners.Remove(owner);
                }
                unchecked { Version++; }
            }
            internal void Clear()
            { Owners.Clear(); Membership.Clear(); unchecked { Version++; } }
        }
        private readonly Dictionary<System.Type, PartOwners> _partOwners = new Dictionary<System.Type, PartOwners>();

        /// <summary>Live, read-only relevant-owner membership. Seeded once per
        /// part type, maintained by physical entry/exit and AddPart/RemovePart.
        /// Never iterate across callbacks that mutate the zone or its parts.
        /// Direct save hydration must finish with RebuildEntityCellsFromCells.</summary>
        public IReadOnlyList<Entity> GetReadOnlyEntitiesWithPart<T>() where T : Part
        {
            var type = typeof(T);
            if (!_partOwners.TryGetValue(type, out var bucket))
            {
                bucket = new PartOwners();
                // The new index is empty. Match derived parts with the typed
                // lookup and only insert hits, in the original owner order.
                foreach (var owner in _entityCells.Keys)
                    if (owner.HasPart<T>()) bucket.Set(owner, true);
                _partOwners.Add(type, bucket);
            }
            return bucket.Owners;
        }

        internal int GetPartMembershipVersion<T>() where T : Part => WatchPartMembership<T>();

        // A receiving callback can change the next source in this very
        // pass. Follow its bucket's version without looking the same type
        // up twice for every pool. A rebuild clears the bucket in place.
        internal ref readonly int WatchPartMembership<T>() where T : Part
        {
            GetReadOnlyEntitiesWithPart<T>();
            return ref _partOwners[typeof(T)].Version;
        }

        // Preserve the exact order of the old full-owner snapshot. Dictionary
        // slots can be reused after removals, so insertion ordinals are not an
        // equivalent order. The snapshot is immutable: callbacks can invalidate
        // the zone's cache while an outer pass still holds its original ranks.
        internal sealed class EntityOrderSnapshot : IComparer<Entity>
        {
            private readonly Dictionary<Entity, int> _ranks;
            internal EntityOrderSnapshot(Dictionary<Entity, Cell> owners)
            {
                _ranks = new Dictionary<Entity, int>(owners.Count);
                foreach (var owner in owners.Keys) _ranks.Add(owner, _ranks.Count);
            }
            internal int RankOf(Entity owner) => owner != null && _ranks.TryGetValue(owner, out int rank) ? rank : -1;
            public int Compare(Entity a, Entity b) => RankOf(a).CompareTo(RankOf(b));
        }
        private EntityOrderSnapshot _entityOrderSnapshot;
        internal EntityOrderSnapshot GetEntityOrderSnapshot()
            => _entityOrderSnapshot ?? (_entityOrderSnapshot = new EntityOrderSnapshot(_entityCells));

        private int _chairVersion, _bedVersion;
        private List<Entity> _idleFurniture;

        // A single roll per owner, even for a combined chair/bed. Only
        // membership changes affect this order. Reservations stay live.
        internal IReadOnlyList<Entity> GetIdleFurniture()
        {
            int chairs = GetPartMembershipVersion<ChairPart>();
            int beds = GetPartMembershipVersion<BedPart>();
            if (_idleFurniture != null && _chairVersion == chairs && _bedVersion == beds)
                return _idleFurniture;

            var seats = _partOwners[typeof(ChairPart)];
            var bunks = _partOwners[typeof(BedPart)];
            var fixtures = new List<Entity>(seats.Owners.Count + bunks.Owners.Count);
            fixtures.AddRange(seats.Owners);
            foreach (var owner in bunks.Owners)
                if (!seats.Membership.Contains(owner)) fixtures.Add(owner);
            if (fixtures.Count > 1) fixtures.Sort(GetEntityOrderSnapshot());
            _chairVersion = chairs;
            _bedVersion = beds;
            return _idleFurniture = fixtures;
        }

        internal void NotifyEntityPartsChanged(Entity owner)
        {
            bool present = _entityCells.ContainsKey(owner);
            foreach (var entry in _partOwners)
                entry.Value.Set(owner, present && HasPartOfType(owner, entry.Key));
        }
        private static bool HasPartOfType(Entity owner, System.Type type)
        {
            for (int i = 0; i < owner.Parts.Count; i++)
                if (type.IsInstanceOfType(owner.Parts[i])) return true;
            return false;
        }

        private sealed class CellOrderComparer : IComparer<Entity>
        {
            private readonly Zone zone;
            internal CellOrderComparer(Zone zone) { this.zone = zone; }
            public int Compare(Entity a, Entity b)
            {
                if (ReferenceEquals(a, b)) return 0;
                var ac = zone.GetEntityCell(a); var bc = zone.GetEntityCell(b);
                if (ac == null) return bc == null ? 0 : -1;
                if (bc == null) return 1;
                int order = ac.X.CompareTo(bc.X); if (order != 0) return order;
                order = ac.Y.CompareTo(bc.Y); if (order != 0) return order;
                return ac.Objects.IndexOf(a).CompareTo(bc.Objects.IndexOf(b));
            }
        }
        private CellOrderComparer _cellOrderComparer;
        internal void SortInCellOrder(List<Entity> owners)
        {
            // A long stretch of water can have 800 displaced thermal owners.
            // With one per coordinate, a fixed-size scatter gives precisely
            // the existing X/Y order with just one location lookup per owner.
            // On any tie (including different elevations) leave the input
            // untouched and use the original object-order comparer.
            if (owners.Count >= 64 && owners.Count <= Width * Height && TryOrderDistinctCells(owners))
                return;
            owners.Sort(_cellOrderComparer ?? (_cellOrderComparer = new CellOrderComparer(this)));
        }

        private bool TryOrderDistinctCells(List<Entity> owners)
        {
            const int slots = Width * Height;
            var cells = System.Buffers.ArrayPool<Entity>.Shared.Rent(slots);
            try
            {
                System.Array.Clear(cells, 0, slots);
                for (int i = 0; i < owners.Count; i++)
                {
                    var owner = owners[i];
                    var cell = GetEntityCell(owner);
                    if (cell == null || (uint)cell.X >= Width || (uint)cell.Y >= Height)
                        return false;
                    int at = cell.X * Height + cell.Y;
                    if (cells[at] != null) return false;
                    cells[at] = owner;
                }
                int next = 0;
                for (int i = 0; i < slots; i++)
                    if (cells[i] != null) owners[next++] = cells[i];
                return true;
            }
            finally { System.Buffers.ArrayPool<Entity>.Shared.Return(cells, clearArray: true); }
        }

        private ZoneSpatialIndex _spatial;
        private ZoneSpatialIndex Spatial => _spatial ?? (_spatial = new ZoneSpatialIndex(this));

        /// <summary>Physical occupants, without duplicating canonical save membership.</summary>
        public CellOccupants GetOccupants(int x, int y) => new CellOccupants(GetCell(x, y));

        public OccupiedCells GetOccupiedCells(Entity entity)
        {
            var anchor = entity == null ? null : GetEntityCell(entity);
            return anchor == null ? default : new OccupiedCells(this, anchor.X, anchor.Y,
                _spatial == null ? entity.GetPart<SpatialFootprintPart>()?.Offsets : _spatial.Offsets(entity),anchor.Level);
        }

        /// <summary>Candidate cells at an anchor, including nulls outside the zone.</summary>
        public OccupiedCells GetOccupiedCells(Entity entity, int anchorX, int anchorY)
            => GetOccupiedCells(entity,anchorX,anchorY,LevelOf(entity));

        public OccupiedCells GetOccupiedCells(Entity entity,int x,int y,WalkLevel level)
            => entity==null ? default : new OccupiedCells(this,x,y,entity.GetPart<SpatialFootprintPart>()?.Offsets,level);

        /// <summary>Checks the complete candidate body without mutation; ignores itself.
        /// ignoreCreatures is used by path searches that deliberately omit actors.</summary>
        public bool CanPlaceFootprint(Entity entity, int x, int y, bool ignoreCreatures = false, Entity ignoring = null, bool allowOperableDoors = false)
            => CanPlaceFootprintCore(entity, x, y, ignoreCreatures, ignoring, allowOperableDoors, false);

        // Only a preview may ignore an undisclosed obstacle. Movement always uses full collision.
        internal bool CanPlaceFootprintForView(Entity entity, int x, int y, bool observedOnly)
            => CanPlaceFootprintCore(entity, x, y, false, null, false, observedOnly);

        private bool CanPlaceFootprintCore(Entity entity, int x, int y, bool ignoreCreatures,
            Entity ignoring, bool allowOperableDoors, bool observedOnly, WalkLevel? level=null)
        {
            if (entity == null || !InBounds(x,y)) return false;
            var cells = GetOccupiedCells(entity, x, y,level ?? LevelOf(entity));
            if (cells.Count == 0) return false;
            bool vegetation = BarrenGroundRules.IsVegetation(entity);
            foreach (var cell in cells)
                if (!AllowsFoot(cell, entity, vegetation, ignoreCreatures, ignoring, allowOperableDoors, observedOnly)) return false;
            return true;
        }

        // For one synchronous A* search without user predicates, the
        // body's shape and vegetation status cannot change between nodes.
        // Placement and navigation still run the same per-cell rules.
        internal bool CanPlanSingleFoot(Cell cell, Entity actor, bool vegetation, bool ignoreCreatures)
            => AllowsFoot(cell, actor, vegetation, ignoreCreatures, null, true, false);

        private bool AllowsFoot(Cell cell, Entity entity, bool vegetation, bool ignoreCreatures,
            Entity ignoring, bool allowOperableDoors, bool observedOnly)
        {
            if (cell == null || (cell.IsFoundation && (!observedOnly || cell.IsVisible))) return false;
            if (surfaceAccess!=null && (!observedOnly || cell.IsVisible) && !KeepsSurfaceAccess(cell,entity)) return false;
            if (vegetation && (BarrenGroundRules.IsBarren(cell) || entity.HasTag("Barren"))) return false;
            var authored = MorrowfastSceneRuntime.BlockingOwner(cell, entity);
            if (authored != null && authored != ignoring && (!observedOnly || cell.ShowsOccupant(authored))) return false;
            foreach (var other in cell.Occupants)
            {
                if (other == null || other == entity || other == ignoring || (ignoreCreatures && other.HasTag("Creature"))) continue;
                if (observedOnly && !cell.ShowsOccupant(other)) continue;
                if (other.HasTag("Solid") || other.GetPart<PhysicsPart>()?.Solid == true
                    || other.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true) return false;
                var door = other.GetPart<DoorPart>();
                if (door?.IsClosed == true && (!allowOperableDoors || !door.CanOperate(entity, this))) return false;
            }
            return true;
        }

        /// <summary>Atomic fixed-body change. Invalid/blocked shapes retain the old body.</summary>
        public bool TryChangeFootprint(Entity entity, string cellsRaw)
        {
            var part = entity?.GetPart<SpatialFootprintPart>();
            var anchor = entity == null ? null : GetEntityCell(entity);
            if (part == null || anchor == null) return false;
            var old = part.CellsRaw;
            part.CellsRaw = cellsRaw;
            if (!RefreshFootprint(entity))
            {
                part.CellsRaw=old;
                if(Diag.IsChannelEnabled("event")) Diag.Record("event","FootprintChangeRejected",entity,
                    payload:new {zone=ZoneID,reason="body-blocked-or-invalid"});
                return false;
            }
            if(Diag.IsChannelEnabled("event")) Diag.Record("event","FootprintChanged",entity,
                payload:new {zone=ZoneID,cells=GetOccupiedCells(entity).Count});
            return true;
        }

        internal bool RefreshFootprint(Entity entity)
        {
            var anchor=GetEntityCell(entity);
            if(anchor==null || !CanPlaceFootprint(entity,anchor.X,anchor.Y)) return false;
            var oldCells=GetOccupiedCells(entity);
            UnprojectPool(entity);
            _spatial?.Unregister(entity);
            if(entity.HasPart<SpatialFootprintPart>()) Spatial.Register(entity,anchor);
            ProjectPool(entity,anchor);
            RecordSpatialChange(entity);
            Noise.LeftCell(this, entity);
            ThrowingRules.OnEntityRelocated(entity);
            PublishFootprintDirty(oldCells,"FootprintChanged");
            PublishFootprintDirty(GetOccupiedCells(entity),"FootprintChanged");
            ZoneRenderHooks.MarkCellDirty(anchor,"FootprintChanged");
            return true;
        }
        internal bool IsFootprintCurrent(Entity entity) => _spatial?.Matches(entity) == true;
        private static void PublishFootprintDirty(OccupiedCells cells,string reason)
        {
            foreach(var cell in cells) ZoneRenderHooks.MarkCellDirty(cell,reason);
        }

        /// <summary>Swap two complete bodies only when both final placements
        /// fit and do not overlap. Validation precedes every canonical/index write.</summary>
        public bool TrySwapEntities(Entity a,Entity b)
        {
            var ac=a==null?null:GetEntityCell(a); var bc=b==null?null:GetEntityCell(b);
            if(ac==null || bc==null || ac.Level!=bc.Level || a==b) return false;
            if (a.HasPart<CargoWreckPart>() || b.HasPart<CargoWreckPart>()) return false;
            if(a.GetPart<MultiCellPilotPropPart>()?.IsStationary==true
                || b.GetPart<MultiCellPilotPropPart>()?.IsStationary==true) return false;
            if(!CanPlaceFootprint(a,bc.X,bc.Y,ignoring:b) || !CanPlaceFootprint(b,ac.X,ac.Y,ignoring:a)) return false;
            var nextA=GetOccupiedCells(a,bc.X,bc.Y);var nextB=GetOccupiedCells(b,ac.X,ac.Y);
            foreach(var x in nextA) foreach(var y in nextB) if(x==y) return false;
            var oldA=GetOccupiedCells(a);var oldB=GetOccupiedCells(b);
            CargoSledSupport.Separate(a);
            CargoSledSupport.Separate(b);
            UnprojectPool(a,b);UnprojectPool(b,a);
            _spatial?.Unregister(a);_spatial?.Unregister(b);
            ac.RemoveObject(a);bc.RemoveObject(b);bc.AddObject(a);ac.AddObject(b);
            _entityCells[a]=bc;_entityCells[b]=ac;
            if(a.HasPart<SpatialFootprintPart>()) Spatial.Register(a,bc);
            if(b.HasPart<SpatialFootprintPart>()) Spatial.Register(b,ac);
            RecordSpatialChange(a);
            RecordSpatialChange(b);
            Noise.LeftCell(this, a);
            Noise.LeftCell(this, b);
            ThrowingRules.OnEntityRelocated(a);ThrowingRules.OnEntityRelocated(b);
            ProjectPool(a,bc);ProjectPool(b,ac);
            PublishFootprintDirty(oldA,"FootprintSwapped");PublishFootprintDirty(oldB,"FootprintSwapped");
            PublishFootprintDirty(nextA,"FootprintSwapped");PublishFootprintDirty(nextB,"FootprintSwapped");
            return true;
        }

        /// <summary>Destination validation precedes source removal. Each zone
        /// publishes its locally consistent membership through existing lifecycle
        /// callbacks; a failed destination placement restores the source.</summary>
        public bool TryTransferEntityTo(Entity entity, Zone destination, int x, int y)
        {
            var source = entity == null ? null : GetEntityCell(entity);
            if (source == null || destination == null || destination.GetCell(x,y) == null) return false;
            if (destination == this) return MoveEntity(entity,x,y);
            if (source.Level!=WalkLevel.Ground || destination.GetCell(x,y).IsFoundation) return false;
            if (entity.HasPart<SpatialFootprintPart>() && !destination.CanPlaceFootprint(entity,x,y)) return false;
            if (BarrenGroundRules.IsVegetation(entity)
                && (BarrenGroundRules.IsBarren(destination.GetCell(x,y)) || entity.HasTag("Barren"))) return false;
            RemoveEntity(entity);
            if (destination.AddEntity(entity,x,y)) return true;
            // No asynchronous work occurs above; this guards future placement gates.
            AddEntity(entity,source.X,source.Y);
            return false;
        }

        /// <summary>Transfer one already-qualified single-cell hauling pair.
        /// Both memberships and indices become coherent before relocation observers
        /// run. This deliberately bypasses removal's grip release, not its ordinary
        /// behavior. Post-commit observer consequences are never rolled back.</summary>
        internal bool TryTransferHaulingPairTo(Entity actor, Entity load, Zone destination, Cell actorTarget, Cell loadTarget)
        {
            var ac = actor == null ? null : GetEntityCell(actor);
            var lc = load == null ? null : GetEntityCell(load);
            if (ac == null || lc == null || actor == load || destination == null || destination == this
                || load.HasPart<SledLoadPart>() || load.GetPart<CargoSledPart>()?.Load != null
                || actorTarget == null || loadTarget == null || actorTarget == loadTarget
                || ac.Level!=WalkLevel.Ground || lc.Level!=WalkLevel.Ground || actorTarget.IsFoundation || loadTarget.IsFoundation
                || actorTarget.ParentZone != destination || loadTarget.ParentZone != destination
                || destination.GetCell(actorTarget.X, actorTarget.Y) != actorTarget
                || destination.GetCell(loadTarget.X, loadTarget.Y) != loadTarget
                || actor.SpatialZone != this || load.SpatialZone != this
                || actor.HasPart<SpatialFootprintPart>() || load.HasPart<SpatialFootprintPart>()
                || actor.HasPart<LiquidPoolPart>() || load.HasPart<LiquidPoolPart>()
                || destination._entityCells.ContainsKey(actor) || destination._entityCells.ContainsKey(load)) return false;
            ac.RemoveObject(actor); lc.RemoveObject(load);
            _entityCells.Remove(actor); _entityCells.Remove(load);
            UnindexEntityTags(actor); UnindexEntityTags(load);
            actorTarget.AddObject(actor); loadTarget.AddObject(load);
            destination._entityCells[actor] = actorTarget; destination._entityCells[load] = loadTarget;
            actor.SpatialZone = destination; load.SpatialZone = destination;
            destination.IndexEntityTags(actor); destination.IndexEntityTags(load);
            _entityOrderSnapshot = null; destination._entityOrderSnapshot = null;
            NotifyEntityPartsChanged(actor); NotifyEntityPartsChanged(load);
            destination.NotifyEntityPartsChanged(actor); destination.NotifyEntityPartsChanged(load);
            RecordSpatialChange(actor);
            RecordSpatialChange(load);
            destination.RecordSpatialChange(actor);
            destination.RecordSpatialChange(load);
            Noise.LeftCell(this, actor);
            Noise.LeftCell(this, load);
            foreach (var owner in new[] { actor, load })
            {
                var expected = owner == actor ? actorTarget : loadTarget;
                if (owner.SpatialZone != destination || destination.GetEntityCell(owner) != expected) continue;
                try { ThrowingRules.OnEntityRelocated(owner); }
                catch (System.Exception ex) { Debug.LogError($"[Rig] Relocation observer failed after committed placement: {ex}"); }
            }
            foreach (var cell in new[] { ac, lc, actorTarget, loadTarget })
            {
                try { ZoneRenderHooks.MarkCellDirty(cell, "RigRelocated"); }
                catch (System.Exception ex) { Debug.LogError($"[Rig] Post-commit dirty observer failed: {ex}"); }
            }
            return true;
        }

        /// <summary>
        /// Tag membership index: tag -> set of entities currently in this
        /// zone with that tag. Drops <see cref="GetEntitiesWithTagNonAlloc"/>
        /// from O(N) full-zone scan to O(matches) iteration.
        ///
        /// <para><b>Sync model.</b> Built up on
        /// <see cref="AddEntity"/> (first-time placement) and torn down on
        /// <see cref="RemoveEntity"/>. Snapshot the entity's tag set at
        /// add time. <see cref="MoveEntity"/> does NOT touch the index —
        /// movement doesn't change tag membership.</para>
        ///
        /// <para><b>Runtime tag mutations.</b> If gameplay code mutates
        /// <c>entity.Tags</c> AFTER the entity is in the zone (e.g. a
        /// mutation grants a "Chimera" tag mid-play), the index won't
        /// see the new tag. Callers performing such mutations should
        /// invoke <see cref="NotifyEntityTagAdded"/> /
        /// <see cref="NotifyEntityTagRemoved"/> to keep the index in
        /// sync. The vast majority of tag queries (most importantly
        /// "Creature" used by AI hostile-scan) hit tags set at blueprint
        /// load — those are captured correctly by the add-time snapshot.
        /// Tier-A scaling fix S1 — see Docs/PERF-SCALING-AUDIT.md.</para>
        /// </summary>
        private readonly Dictionary<string, HashSet<Entity>> _tagIndex
            = new Dictionary<string, HashSet<Entity>>();

        /// <summary>
        /// BIOME-OVERHAUL A2 — generation-time cell claims. Builders
        /// that hand-place structures (LandmarkBuilder stamps) add
        /// their footprint here; PopulationBuilder skips these cells so
        /// random spawns don't land inside authored interiors. Runtime-
        /// only: NOT serialized (population has already run by save
        /// time) and irrelevant to loaded zones.
        /// </summary>
        public readonly HashSet<(int x, int y)> GenReservedCells = new HashSet<(int x, int y)>();
        internal bool GeneratedMireHabitat;
        /// <summary>
        /// PALIMPSEST P2 — durable per-tile state (coatings, residues,
        /// energy, clouds). Sparse: an untouched zone costs one empty
        /// Dictionary against the 2000 Cells the constructor already
        /// allocates.
        ///
        /// <para><b>NOT serialized</b> — like <c>GenReservedCells</c>
        /// above. Persisting it would need SaveWriter.FormatVersion
        /// 4→5, and SaveSystem.cs:133 is a strict-equality check with no
        /// migration path, so every existing save would stop loading.
        /// Tile state decays in 2–8 turns, so losing it across a save is
        /// a small inconsistency against a large cost. Revisit if P7's
        /// Scrape economy makes a tile worth more than a few turns.</para>
        ///
        /// <para>Ticked once per PLAYER turn by
        /// <see cref="ZoneTileStateSystem"/> — deliberately NOT by
        /// TickEnd, which fires once per ACTOR and would make a
        /// coating's lifetime a function of how crowded the zone is.</para>
        /// </summary>
        public readonly ZoneTileState TileState = new ZoneTileState();


        public Zone(string zoneID = null)
        {
            ZoneID = zoneID ?? "Zone";
            // A spill may precede the first rendered frame after Continue.
            // Check only the receiving cell, even before part indices exist.
            if (BeatingCompositionPlan.IsWildernessZone(ZoneID))
                TileState.OnCoatingApplied = (x,y) => SandPrintPart.Wash(GetCell(x,y));
            TileState.OnCoatingConsumed = (x, y, liquid) =>
            {
                FiniteLiquidFilmPart.OnCoatingConsumed(this,x,y,liquid);
                if (liquid=="ice") RiverIcePart.Detach(this,x,y);
            };
            TileState.OnCoatingExpired = (x, y, liquid) =>
            {
                if (liquid=="ice") RiverIcePart.Detach(this,x,y)?.Thaw(this,x,y);
            };
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    Cells[x, y] = new Cell(x, y, this);
                }
            }
        }

        /// <summary>
        /// Get a cell by coordinates. Returns null if out of bounds.
        /// </summary>
        public Cell GetCell(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return null;
            return Cells[x, y];
        }

        /// <summary>
        /// Place an entity at a specific cell position.
        /// If the entity is already in this zone, it is moved.
        /// </summary>
        public bool AddEntity(Entity entity, int x, int y)
            => AddEntity(entity,x,y,LevelOf(entity));

        public bool AddEntity(Entity entity,int x,int y,WalkLevel level)
        {
            if (entity==null) return false;
            var cell=GetCell(x,y,level);
            if (cell==null || cell.IsFoundation) return false;
            if (UpperLayout!=null && GetEntityCell(entity) is Cell existing && existing.Level!=level) return false;
            return PlaceEntity(entity,cell);
        }

        private bool PlaceEntity(Entity entity,Cell cell)
        {
            if (entity.HasPart<CargoWreckPart>() && GetEntityCell(entity) is { } site && site != cell) return false;
            int x=cell.X,y=cell.Y;
            if ((HasMossreach || HasSporewalk || HasSpringwell || HasGleanbank || HasHeadgate || HasBellflower || HasStubble || HasBridleway || HasRillway || HasThornstep || HasWillowbank || HasSprayfall || HasHeartwood || HasBuildingBlocks || HasRimBank || HasLoamyard || (HasDunePass || HasWaystation || HasFirebreak || HasSaltShelf) &&
                (entity.BlueprintName is "Sand" or "DuneCrest")) &&
                GetEntityCell(entity)?.IsFoundation==true) return false;
            if (cell.Level==WalkLevel.Upper && entity.HasPart<LiquidPoolPart>() && !IsBankPool(entity,cell)) return false;
            if (surfaceAccess!=null && !KeepsSurfaceAccess(cell,entity)) return false;
            if (entity.SpatialZone != null && entity.SpatialZone != this) return false;
            bool hasFootprint = entity.HasPart<SpatialFootprintPart>();
            if (hasFootprint && !CanPlaceFootprintCore(entity,x,y,false,null,false,false,cell.Level))
            {
                if (Diag.IsChannelEnabled("event")) Diag.Record("event","FootprintRejected",entity,
                    payload: new { zone=ZoneID, x, y, reason="body-blocked-or-invalid" });
                return false;
            }
            // Refuse before removing a moved plant from its source cell.
            if (BarrenGroundRules.IsVegetation(entity)
                && (BarrenGroundRules.IsBarren(cell) || entity.HasTag("Barren"))) return false;
            if (entity.HasTag("Barren")) BarrenGroundRules.ClearVegetation(this, cell);

            // Distinguish first-time add from a move so the tag index
            // doesn't double-add. _entityCells is the source of truth
            // for "is this entity currently in this zone."
            bool isFreshAdd = !_entityCells.ContainsKey(entity);

            var oldBody = hasFootprint ? GetOccupiedCells(entity) : default;
            // Remove from old cell if already placed
            if (_entityCells.TryGetValue(entity, out Cell oldCell))
            {
                UnprojectPool(entity);
                _spatial?.Unregister(entity);
                if (oldCell != cell) CargoSledSupport.Separate(entity);
                oldCell.RemoveObject(entity);
            }

            cell.AddObject(entity);
            _entityCells[entity] = cell;
            if (isFreshAdd) _entityOrderSnapshot = null;
            entity.SpatialZone = this;
            if (hasFootprint) Spatial.Register(entity,cell);

            // PALIMPSEST P2b — a liquid pool entity PROJECTS into the
            // tile layer, so gameplay has one place to ask "is there
            // water here?". The entity is kept because four systems key
            // off it — the shoreline sprite family, river flow, three
            // worldgen placement vetoes, and MaterialReactionResolver's
            // fire+ice product — but it is no longer the thing that
            // ANSWERS the question.
            ProjectPool(entity, cell);

            if (isFreshAdd)
            {
                IndexEntityTags(entity);
                NotifyEntityPartsChanged(entity);
            }

            RecordSpatialChange(entity, oldCell != cell);
            if (!isFreshAdd && oldCell != cell) Noise.LeftCell(this, entity);
            if (isFreshAdd || oldCell != cell) ThrowingRules.OnEntityRelocated(entity);
            if(hasFootprint)
            {
                PublishFootprintDirty(oldBody,"FootprintMoved");
                PublishFootprintDirty(GetOccupiedCells(entity),"FootprintPlaced");
                ZoneRenderHooks.MarkCellDirty(cell,"FootprintPlaced");
            }
            if (hasFootprint && Diag.IsChannelEnabled("event")) Diag.Record("event","FootprintPlaced",entity,
                payload: new { zone=ZoneID, x, y, cells=GetOccupiedCells(entity).Count });
            return true;
        }

        /// <summary>
        /// Remove an entity from the zone entirely.
        /// </summary>
        public bool RemoveEntity(Entity entity)
        {
            if ((HasDunePass || HasWaystation || HasFirebreak || HasSaltShelf || HasMossreach || HasSporewalk || HasSpringwell || HasGleanbank || HasHeadgate || HasBellflower || HasStubble || HasBridleway || HasRillway || HasThornstep || HasWillowbank || HasSprayfall || HasHeartwood || HasBuildingBlocks || HasRimBank || HasLoamyard) && entity!=null && GetEntityCell(entity)?.IsFoundation==true) return false;
            if (entity?.HasPart<CargoWreckPart>() == true && entity.GetPart<ContainerPart>()?.Contents?.Count > 0) return false;
            // Un-project first: the cell lookup still works here.
            UnprojectPool(entity);
            if (_entityCells.TryGetValue(entity, out Cell cell))
            {
                CargoSledSupport.Separate(entity);
                var oldBody=GetOccupiedCells(entity);
                bool hasFootprint=entity.HasPart<SpatialFootprintPart>();
                _spatial?.Unregister(entity);
                cell.RemoveObject(entity);
                _entityCells.Remove(entity);
                _entityOrderSnapshot = null;
                NotifyEntityPartsChanged(entity);
                if (entity.SpatialZone == this) entity.SpatialZone = null;
                UnindexEntityTags(entity);
                RecordSpatialChange(entity);
                Noise.LeftCell(this, entity);
                ThrowingRules.OnEntityRelocated(entity);
                DragSystem.DetachRemovedEntity(entity);
                if(hasFootprint)
                {
                    PublishFootprintDirty(oldBody,"FootprintRemoved");
                    ZoneRenderHooks.MarkCellDirty(cell,"FootprintRemoved");
                    if(Diag.IsChannelEnabled("event")) Diag.Record("event","FootprintRemoved",entity,
                        payload:new {zone=ZoneID,cells=oldBody.Count});
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Snapshot every tag the entity has and add it to the per-tag
        /// index. Called once when the entity first enters the zone.
        /// </summary>
        private void IndexEntityTags(Entity entity)
        {
            if (entity.Tags == null) return;
            foreach (var kvp in entity.Tags)
            {
                if (!_tagIndex.TryGetValue(kvp.Key, out var set))
                {
                    set = new HashSet<Entity>();
                    _tagIndex[kvp.Key] = set;
                }
                set.Add(entity);
            }
        }

        /// <summary>
        /// Drop every tag association for an entity. Called on
        /// <see cref="RemoveEntity"/>. Iterating the entity's current
        /// tag set is safe even if it was mutated post-add — we just
        /// remove from whichever sets the entity currently appears in.
        /// Misses (tag exists in dict but entity isn't in it) are no-ops.
        /// </summary>
        private void UnindexEntityTags(Entity entity)
        {
            if (entity.Tags == null) return;
            foreach (var kvp in entity.Tags)
            {
                if (_tagIndex.TryGetValue(kvp.Key, out var set))
                    set.Remove(entity);
            }
            // Defensive: also scan the index for any tag set that still
            // references the entity (handles runtime tag mutations that
            // weren't reported via NotifyEntityTagRemoved). Cheap because
            // _tagIndex.Count is bounded by distinct-tag count, not entity
            // count.
            foreach (var kvp in _tagIndex)
                kvp.Value.Remove(entity);
        }

        /// <summary>
        /// Hook for code that mutates <c>entity.Tags</c> at runtime
        /// (mutations granting/revoking tags, conversation actions,
        /// etc). Keeps the tag index in sync. No-op if the entity isn't
        /// in this zone.
        /// </summary>
        public void NotifyEntityTagAdded(Entity entity, string tag)
        {
            if (entity == null || tag == null) return;
            if (!_entityCells.ContainsKey(entity)) return;
            if (!_tagIndex.TryGetValue(tag, out var set))
            {
                set = new HashSet<Entity>();
                _tagIndex[tag] = set;
            }
            set.Add(entity);
        }

        /// <summary>
        /// Companion to <see cref="NotifyEntityTagAdded"/> — call when
        /// removing a tag from an entity already in the zone.
        /// </summary>
        public void NotifyEntityTagRemoved(Entity entity, string tag)
        {
            if (entity == null || tag == null) return;
            if (_tagIndex.TryGetValue(tag, out var set))
                set.Remove(entity);
        }

        /// <summary>
        /// Move an entity to a new position. Returns false if blocked or out of bounds.
        /// </summary>
        public bool MoveEntity(Entity entity, int newX, int newY)
        {
            var old = entity == null ? null : GetEntityCell(entity);
            if(old != null && (old.X != newX || old.Y != newY)
                && entity.GetPart<MultiCellPilotPropPart>()?.IsStationary == true)
            {
                if(Diag.IsChannelEnabled("event")) Diag.Record("event","FootprintRejected",entity,
                    payload:new {zone=ZoneID,reason="stationary",x=newX,y=newY});
                return false;
            }
            if(old != null && entity.HasPart<SpatialFootprintPart>()
                && System.Math.Abs(newX-old.X)==1 && System.Math.Abs(newY-old.Y)==1
                && !CanPlaceFootprint(entity,newX,old.Y) && !CanPlaceFootprint(entity,old.X,newY)) return false;
            Cell target = GetCell(newX, newY,old?.Level ?? WalkLevel.Ground);
            if (target == null) return false;

            // Forced displacement may bypass ordinary collision; it must
            // still stop at the sealed archive. AddEntity remains available
            // for content placement and saved-state reconstruction.
            if (target.IsFoundation || target.HasClosedArchiveBarrier()) return false;

            return entity!=null && PlaceEntity(entity,target);
        }

        /// <summary>
        /// Get the cell an entity is currently in.
        /// </summary>
        public Cell GetEntityCell(Entity entity)
        {
            _entityCells.TryGetValue(entity, out Cell cell);
            return cell;
        }

        /// <summary>
        /// Get the position of an entity as (x, y). Returns (-1, -1) if not found.
        /// </summary>
        public (int x, int y) GetEntityPosition(Entity entity)
        {
            if (_entityCells.TryGetValue(entity, out Cell cell))
                return (cell.X, cell.Y);
            return (-1, -1);
        }

        /// <summary>
        /// Check if coordinates are within zone bounds.
        /// </summary>
        public bool InBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        /// <summary>
        /// Get all entities in the zone (allocates a new list — prefer GetReadOnlyEntities for iteration).
        /// </summary>
        public List<Entity> GetAllEntities()
        {
            var result = new List<Entity>(_entityCells.Count);
            result.AddRange(_entityCells.Keys);
            return result;
        }

        /// <summary>
        /// Non-allocating read-only view of all entities. Callers must not mutate the zone during iteration.
        /// </summary>
        public Dictionary<Entity, Cell>.KeyCollection GetReadOnlyEntities()
        {
            return _entityCells.Keys;
        }

        /// <summary>
        /// Get all entities with a specific tag (allocates a new list).
        /// O(matches) via <see cref="_tagIndex"/>. Prefer
        /// <see cref="GetEntitiesWithTagNonAlloc"/> for hot paths.
        /// </summary>
        public List<Entity> GetEntitiesWithTag(string tag)
        {
            if (!_tagIndex.TryGetValue(tag, out var set))
                return new List<Entity>();
            var result = new List<Entity>(set.Count);
            foreach (var entity in set)
                result.Add(entity);
            return result;
        }

        /// <summary>
        /// Non-allocating variant: fills an existing list with entities matching the tag.
        /// The list is cleared before filling.
        ///
        /// <para>O(matches) via <see cref="_tagIndex"/>. Pre-S1 this was
        /// O(N) full-zone scan + per-entity HashSet lookup, which became
        /// the AI scan bottleneck at >5k entities. Mostly hot for
        /// <c>"Creature"</c> queries (BoredGoal / GuardGoal /
        /// DormantGoal / FindNearestHostile).</para>
        /// </summary>
        public void GetEntitiesWithTagNonAlloc(string tag, List<Entity> result)
        {
            result.Clear();
            if (!_tagIndex.TryGetValue(tag, out var set)) return;
            foreach (var entity in set)
                result.Add(entity);
        }

        /// <summary>
        /// Iterate over all cells. Callback receives (cell, x, y).
        /// </summary>
        public void ForEachCell(System.Action<Cell, int, int> action)
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    action(Cells[x, y], x, y);
                }
            }
        }

        /// <summary>
        /// Get the cell adjacent to (x,y) in a given direction.
        /// Directions: 0=N, 1=NE, 2=E, 3=SE, 4=S, 5=SW, 6=W, 7=NW
        /// </summary>
        public Cell GetCellInDirection(int x, int y, int direction)
            => GetCellInDirection(x,y,direction,WalkLevel.Ground);

        internal Cell GetCellInDirection(int x,int y,int direction,WalkLevel level)
        {
            int dx = 0, dy = 0;
            switch (direction)
            {
                case 0: dy = -1; break;           // N
                case 1: dx = 1; dy = -1; break;   // NE
                case 2: dx = 1; break;             // E
                case 3: dx = 1; dy = 1; break;     // SE
                case 4: dy = 1; break;             // S
                case 5: dx = -1; dy = 1; break;    // SW
                case 6: dx = -1; break;            // W
                case 7: dx = -1; dy = -1; break;   // NW
            }
            return GetCell(x + dx, y + dy, level);
        }

        /// <summary>
        /// Incremented whenever entities are added, removed, or moved.
        /// Used by LightMap to skip recomputation when nothing changed.
        /// </summary>
        public int EntityVersion { get; private set; }

        // Transient and local to this zone. Moving an ordinary body needs
        // only a cell repaint. Moving a wall can hide distant cells too.
        internal int WallLayoutVersion { get; private set; }

        // Allocated only in zones where The Shared Wound has been cast.
        internal List<SharedWoundEffect> WoundLinks;
        internal bool SharingWound;

        private void RecordSpatialChange(Entity entity, bool changed = true)
        {
            EntityVersion++;
            if (changed && WoundLinks is { Count: > 0 }) SharedWoundEffect.Moved(this, entity);
            // A woven screen also casts a distant shadow. Destruction marks
            // its part Gone before removal, so check the height saved on the
            // owner, not the now-open cell. Low hedges stay incremental.
            if (changed && (entity.HasTag("Wall") || entity.BlueprintName=="Hedge"
                && entity.GetIntProperty(SpreadHedgerowLayout.WovenKey)==2))
                unchecked { WallLayoutVersion++; }
        }

        /// <summary>Runtime light-cache epoch for stationary ordinary-door state.
        /// EntityVersion still describes only membership and movement. A loaded
        /// zone starts a fresh cache, so this epoch is not save data.</summary>
        public int DoorOcclusionVersion { get; private set; }
        internal void MarkDoorOcclusionChanged() { unchecked { DoorOcclusionVersion++; } }

        public int EntityCount => _entityCells.Count;

        public void RebuildEntityCellsFromCells()
        {
            RestoreSurfaceAccess();
            // Validate the full saved body graph before replacing any usable index.
            // Duplicate aliases repair deterministically to first X-then-Y anchor;
            // malformed/out-of-bounds geometry rejects the load explicitly.
            var firstAnchors=new Dictionary<Entity,Cell>();
            for(int x=0;x<Width;x++) for(int y=0;y<Height;y++)
                Validate(Cells[x,y]);
            if (upper!=null) foreach (var deck in upper.Values) Validate(deck);

            void Validate(Cell cell)
            {
                if(cell==null) return;
                foreach(var entity in cell.Objects)
                {
                    if (entity==null) continue;
                    if (firstAnchors.TryGetValue(entity,out var prior))
                    {
                        if (prior.Level!=cell.Level) throw new System.IO.InvalidDataException("An entity occupies both floors in "+ZoneID);
                        continue;
                    }
                    if (cell.Level==WalkLevel.Upper && entity.HasPart<LiquidPoolPart>() && !IsBankPool(entity,cell))
                        throw new System.IO.InvalidDataException("Pool on an unsupported floor in "+ZoneID);
                    firstAnchors.Add(entity,cell);
                    var shape=entity.GetPart<SpatialFootprintPart>();
                    if(shape==null) continue;
                    var cells=new OccupiedCells(this,cell.X,cell.Y,shape.Offsets,cell.Level);
                    if(cells.Count==0) throw new System.IO.InvalidDataException("Invalid footprint in zone "+ZoneID);
                    foreach(var occupied in cells)
                        if(occupied==null || occupied.IsFoundation) throw new System.IO.InvalidDataException("Footprint outside zone "+ZoneID);
                }
            }
            _spatial?.Clear();
            foreach (var existing in _entityCells.Keys)
                if (existing.SpatialZone == this) existing.SpatialZone = null;
            _entityCells.Clear();
            _entityOrderSnapshot = null;
            _tagIndex.Clear();
            foreach (var bucket in _partOwners.Values) bucket.Clear();
            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++)
            {
                Cell cell = Cells[x, y];
                if (cell == null) {cell = new Cell(x, y, this); Cells[x, y] = cell;}
                Index(cell);
            }
            if (upper!=null) foreach (var deck in upper.Values) Index(deck);

            void Index(Cell cell)
            {
                cell.ParentZone = this;
                BarrenGroundRules.RepairLoadedCell(cell);
                for (int i = 0; i < cell.Objects.Count;)
                {
                    Entity entity = cell.Objects[i];
                    if(entity==null) {i++;continue;}
                    if(_entityCells.ContainsKey(entity)) {cell.Objects.RemoveAt(i);continue;}
                    _entityCells[entity] = cell;
                    entity.SpatialZone = this;
                    if (entity.HasPart<SpatialFootprintPart>()) Spatial.Register(entity,cell);
                    IndexEntityTags(entity); NotifyEntityPartsChanged(entity); i++;
                }
            }
            _entityOrderSnapshot = null;
        }

        public void SetEntityVersionForLoad(int version)
        {
            EntityVersion = version;
        }

        public override string ToString()
        {
            return $"Zone({ZoneID}) [{EntityCount} entities]";
        }

        /// <summary>
        /// PALIMPSEST P2b — mirrors a <see cref="LiquidPoolPart"/>
        /// entity's liquid into <see cref="TileState"/> as a permanent
        /// coating.
        ///
        /// <para>Written with <see cref="ZoneTileState.Permanent"/>
        /// rather than a duration because the ENTITY owns the pool's
        /// lifetime — a river does not evaporate on a six-turn clock.
        /// Decay must not delete a projection out from under its
        /// source.</para>
        /// </summary>
        private void ProjectPool(Entity entity, Cell cell)
        {
            if (entity == null || cell == null || cell.Level!=WalkLevel.Ground) return;
            var pool = entity.GetPart<LiquidPoolPart>();
            if (pool == null || string.IsNullOrEmpty(pool.LiquidId)) return;
            var film = entity.GetPart<FiniteLiquidFilmPart>();
            foreach (var occupied in GetOccupiedCells(entity))
                if (occupied != null)
                {
                    if (film != null) film.Project(this, occupied);
                    else if (entity.GetPart<TileStateSourcePart>() is { RequiresLiquid: true } surface)
                        surface.RefreshCoating(this, occupied.X, occupied.Y);
                    else TileState.WriteCoating(occupied.X, occupied.Y, pool.LiquidId, ZoneTileState.Permanent);
                }
        }

        /// <summary>Remove the committed body's projection before changing its
        /// index. Another live same-liquid pool still owns a shared wet cell.
        /// A swap excludes both departing owners from that retention check.</summary>
        private void UnprojectPool(Entity entity, Entity alsoLeaving = null)
        {
            if (entity == null) return;
            var pool = entity.GetPart<LiquidPoolPart>();
            var anchor = GetEntityCell(entity);
            if (pool == null || string.IsNullOrEmpty(pool.LiquidId) || anchor == null || anchor.Level!=WalkLevel.Ground) return;
            // During dynamic attachment the new part is already on the entity,
            // but the committed old body is still its single canonical cell.
            // Registered shapes use the spatial index's previous offsets even
            // while CellsRaw has changed or the part is being removed.
            var oldBody = anchor.SpatialAnchors?.Contains(entity) == true
                ? GetOccupiedCells(entity) : new OccupiedCells(this, anchor.X, anchor.Y, null);
            foreach (var cell in oldBody)
            {
                if (cell == null) continue;
                if (entity.HasPart<FiniteLiquidFilmPart>() || entity.GetPart<TileStateSourcePart>()?.RequiresLiquid == true)
                { TileState.RemoveProjectedCoating(cell.X, cell.Y, pool.LiquidId, entity.ID); continue; }
                bool retained = false;
                foreach (var other in cell.Occupants)
                    if (other != null && other != entity && other != alsoLeaving
                        && !other.HasPart<FiniteLiquidFilmPart>() && other.GetPart<TileStateSourcePart>()?.RequiresLiquid != true
                        && other.GetPart<LiquidPoolPart>()?.LiquidId == pool.LiquidId)
                    { retained = true; break; }
                if (!retained) TileState.RemoveUnprojectedCoating(cell.X, cell.Y, pool.LiquidId);
            }
        }
    }
}
