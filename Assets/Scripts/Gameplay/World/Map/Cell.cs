using System.Collections.Generic;
using Unity.Profiling;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A single tile position in a Zone. Holds a stack of entities.
    /// Mirrors Qud's Cell: entities are layered by render order,
    /// and the cell tracks properties like solidity from its contents.
    /// </summary>
    public class Cell
    {
        private static readonly ProfilerMarker ArchiveBarrierMarker = new ProfilerMarker("COO.World.ArchiveBarrier");
        // Readonly: the tile-state readout keys the sparse store by these
        // and trusts they match the zone's array index (Zone.cs fills
        // Cells[x,y] = new Cell(x,y)). Nothing ever mutated them; making
        // that a compile-time fact keeps it true (adversarial review S1).
        public readonly int X;
        public readonly int Y;
        public readonly WalkLevel Level;
        public bool IsFoundation { get; internal set; }
        public Zone ParentZone;

        /// <summary>
        /// True if this cell has ever been in the player's field of view.
        /// </summary>
        public bool Explored;

        /// <summary>
        /// True if this cell is currently visible to the player.
        /// Reset each turn by the FOV system.
        /// </summary>
        public bool IsVisible;

        /// <summary>
        /// True when this cell is under a roof — inside a village building,
        /// or anywhere in a dungeon (wz &gt; 0) zone. Set at zone-generation
        /// time by VillageBuilder (interior floor cells) and
        /// OverworldZoneManager.OnZoneGenerated (every cell in an underground
        /// zone). Persists for the cell's lifetime; if the zone unloads and
        /// re-runs generation, the flag gets re-set.
        ///
        /// <para>Consumed by MoveToInteriorGoal / MoveToExteriorGoal as a
        /// per-cell predicate target. Future weather / curfew systems can
        /// gate "safe from rain" and "daylight pressure" rules on it.</para>
        ///
        /// <para>Note: this is a CoO adaptation. Qud uses a zone-level
        /// IsInside flag plus InteriorZone pocket dimensions; since our
        /// buildings are walls+floor in the same 80×25 zone, we encode
        /// the same concept per-cell.</para>
        /// </summary>
        public bool IsInterior;

        /// <summary>
        /// All entities at this position, ordered by render layer (lowest first).
        /// </summary>
        public List<Entity> Objects = new List<Entity>(4);

        // Runtime-only derived bodies. Objects remains one canonical anchor.
        internal List<Entity> SpatialOwners;
        internal List<Entity> SpatialAnchors;
        public CellOccupants Occupants => new CellOccupants(this);

        public Cell(int x, int y, Zone zone = null) : this(x,y,zone,WalkLevel.Ground) { }

        internal Cell(int x,int y,Zone zone,WalkLevel level)
        {
            Level=level;
            X = x;
            Y = y;
            ParentZone = zone;
        }

        /// <summary>
        /// Add an entity to this cell. Maintains render layer sort order.
        /// </summary>
        public void AddObject(Entity entity)
        {
            int layer = GetRenderLayer(entity);
            int insertIndex = Objects.Count;
            for (int i = 0; i < Objects.Count; i++)
            {
                if (GetRenderLayer(Objects[i]) > layer)
                {
                    insertIndex = i;
                    break;
                }
            }
            Objects.Insert(insertIndex, entity);
        }

        /// <summary>
        /// Remove an entity from this cell.
        /// </summary>
        public bool RemoveObject(Entity entity)
        {
            return Objects.Remove(entity);
        }

        /// <summary>
        /// True for a Solid tag or a closed, opted-in archive barrier.
        /// Ordinary Physics-only furniture keeps its existing semantics.
        /// </summary>
        public bool IsSolid() => IsSolid(visibleOnly: false);

        // The caller has established occupancy. A visible footprint edge can
        // be in sight even when the entity's anchor is around a corner.
        internal bool ShowsOccupant(Entity entity) =>
            IsVisible && Explored && entity?.GetPart<RenderPart>()?.Visible == true;

        internal bool IsSolid(bool visibleOnly) => CheckSolid(visibleOnly,false);

        // Actor perception uses Solid tags, while shadowcasting uses wall
        // tags. Both see the same live woven hedge. Keep targeting separate.
        internal bool BlocksActorSight() => CheckSolid(false,true);

        private static bool TallHedge(Entity o) => o.BlueprintName=="Hedge"
            && o.GetIntProperty(SpreadHedgerowLayout.WovenKey)==2
            && o.GetPart<DestructiblePart>() is { Gone:false, HP:>0 };

        private bool CheckSolid(bool visibleOnly,bool sight)
        {
            if (IsFoundation && !sight && (!visibleOnly || IsVisible)) return true;
            var owner = MorrowfastSceneRuntime.BlockingOwner(this);
            if (owner != null && (!visibleOnly || ShowsOccupant(owner))) return true;
            var occupants = Occupants;
            for (int i = 0; i < occupants.Count; i++)
            {
                var entity = occupants[i];
                if (visibleOnly && !ShowsOccupant(entity)) continue;
                if (entity.HasTag("Solid") || entity.GetPart<DoorPart>()?.IsClosed == true
                    || entity.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true || sight && TallHedge(entity))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// True when something here would stop a move into this cell.
        ///
        /// <para><b>Not the same as <see cref="IsSolid"/>,</b> which tests
        /// the <c>Solid</c> tag plus opted-in closed archive barriers.
        /// The movement gate additionally honors <c>PhysicsPart.Solid</c>,
        /// and blueprints use both ordinary spellings:
        /// walls and trees carry the tag, while the haulable furniture sets
        /// only the Part field. A caller that asks <c>IsSolid</c> when it
        /// means "can I move here" silently walks through the second group.
        /// </para>
        ///
        /// <para>Four private copies of this rule already exist
        /// (<c>DisposeOfCorpseGoal</c>, <c>AILayRunePart</c>,
        /// <c>LandmarkBuilder</c>, <c>SkillCombatHelpers</c>). This is the
        /// first shared one; consolidating those is deliberately left out of
        /// the slice that introduced it.</para>
        /// </summary>
        public bool BlocksMovement(Entity ignoring = null) => CheckMovement(ignoring, false);

        // For a preview on a disclosed cell. A hidden body must neither
        // block the observed line nor change the label on a farther target.
        internal bool VisiblyBlocksMovement(Entity ignoring) => CheckMovement(ignoring, true);

        private bool CheckMovement(Entity ignoring, bool visibleOnly)
        {
            if (IsFoundation) return true;
            var owner = MorrowfastSceneRuntime.BlockingOwner(this, ignoring);
            if (owner != null && (!visibleOnly || ShowsOccupant(owner))) return true;
            for (int i = 0; i < Occupants.Count; i++)
            {
                var o = Occupants[i];
                if (o == null || o == ignoring || (visibleOnly && !ShowsOccupant(o))) continue;
                if (o.HasTag("Solid")) return true;
                var physics = o.GetPart<PhysicsPart>();
                if (physics != null && physics.Solid) return true;
                if (o.GetPart<DoorPart>()?.IsClosed == true || o.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true) return true;
            }
            return false;
        }

        /// <summary>
        /// True for a Wall tag or a closed archive barrier (including its door).
        /// </summary>
        public bool IsWall() => Barrier(false);

        // A tall woven hedge casts a shadow without acquiring wall tags,
        // masonry memory or digging actions. Removal takes the cover with it.
        internal bool BlocksSight() => Barrier(true);

        private bool Barrier(bool sight)
        {
            if (MorrowfastSceneRuntime.BlockingOwner(this, opaqueOnly: true) != null) return true;
            // Most of the 2,000 cells scanned from an open bank contain
            // only single-cell objects. Their physical occupancy is already
            // in order. Keep the combined walk for every footprint.
            if (SpatialAnchors == null && SpatialOwners == null)
            {
                for (int i = 0; i < Objects.Count; i++)
                    if (Blocks(Objects[i], sight)) return true;
            }
            else
            {
                foreach (var o in Occupants)
                    if (Blocks(o, sight)) return true;
            }
            return false;
        }

        private static bool Blocks(Entity owner, bool sight)
            => owner.HasTag("Wall") || ClosedBarrier(owner) || sight && TallHedge(owner);

        // The clear-terrain case dominates both shadow casting and lamplight.
        // Probe the two barrier types in a single pass. Keep the first part
        // of each kind, matching GetPart even on duplicate-part fixtures.
        private static bool ClosedBarrier(Entity owner)
        {
            DoorPart door = null;
            SealedLibraryBarrierPart archive = null;
            var parts = owner.Parts;
            for (int i=0; i<parts.Count; ++i)
            {
                var part = parts[i];
                if (part is DoorPart hinge) door ??= hinge;
                else if (part is SealedLibraryBarrierPart seal) archive ??= seal;
            }
            return door?.IsClosed == true || archive?.IsClosed == true;
        }

        /// <summary>Specific closed-archive collision, used by movement paths
        /// that intentionally bypass ordinary obstacles. No allocations.</summary>
        public bool HasClosedArchiveBarrier() => HasClosedArchiveBarrier(false);

        internal bool HasClosedArchiveBarrier(bool observedOnly)
        {
            using (ArchiveBarrierMarker.Auto())
            {
                for (int i = 0; i < Occupants.Count; i++)
                    if ((!observedOnly || ShowsOccupant(Occupants[i]))
                        && Occupants[i]?.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true) return true;
                return false;
            }
        }

        /// <summary>
        /// Get the topmost visible entity (highest render layer).
        /// </summary>
        public Entity GetTopVisibleObject()
        {
            Entity best = null;
            int layer = int.MinValue;
            foreach (var entity in Occupants)
            {
                var render = entity.GetPart<RenderPart>();
                if (render != null && render.Visible && render.RenderLayer >= layer)
                { best = entity; layer = render.RenderLayer; }
            }
            return best;
        }

        /// <summary>
        /// Get all entities with a specific tag.
        /// </summary>
        public List<Entity> GetObjectsWithTag(string tag)
        {
            var result = new List<Entity>();
            for (int i = 0; i < Occupants.Count; i++)
            {
                if (Occupants[i].HasTag(tag))
                    result.Add(Occupants[i]);
            }
            return result;
        }

        /// <summary>
        /// Check if any entity with the given tag exists in this cell.
        /// </summary>
        public bool HasObjectWithTag(string tag)
        {
            for (int i = 0; i < Occupants.Count; i++)
            {
                if (Occupants[i].HasTag(tag))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Check if a specific part type exists on any entity here.
        /// </summary>
        public bool HasObjectWithPart<T>() where T : Part
        {
            for (int i = 0; i < Occupants.Count; i++)
            {
                if (Occupants[i].HasPart<T>())
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Is this cell empty (no entities)?
        /// </summary>
        public bool IsEmpty()
        {
            return Occupants.Count == 0;
        }

        /// <summary>
        /// Is this cell passable (not solid)?
        /// </summary>
        public bool IsPassable()
        {
            return !IsSolid();
        }

        private static int GetRenderLayer(Entity entity)
        {
            var render = entity.GetPart<RenderPart>();
            return render?.RenderLayer ?? 0;
        }

        public override string ToString()
        {
            return $"Cell({X},{Y}) [{Occupants.Count} objects]";
        }
    }
}
