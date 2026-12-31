using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>Visible static travel materials for current Sodden district and
    /// ordinary wilderness graphs. Borrows immutable textures and the current-owner selector;
    /// owns cached tiles/sprites only. No generation, state writes or admission expansion.</summary>
    public sealed class FlatPixelSoddenTravelCatalog : IDisposable
    {
        public const string ResourcePath = "Sprites/Live16x24/sodden-travel";
        public const string GroundResourcePath = "Sprites/Live16x24/sodden-ground";
        const int Width = 16, Height = 24;
        readonly FlatPixelFallbackCatalog selector;
        readonly Tile[] travel, reeds, grass, stoneFloor, masonry, fenGround, brush;
        readonly Tile acid;
        Func<Zone, bool> admits = IsSupportedZone;
        /// <summary>Make this instance draw Sodden's ordinary sinkhole surfaces
        /// (FlatPixelSiteAdmission) instead of the wilderness, with exactly the same rules and art.</summary>
        internal FlatPixelSoddenTravelCatalog AdmittingSites()
        { admits = zone => FlatPixelSiteAdmission.IsOrdinarySite(zone, BiomeType.Sodden); return this; }
        bool disposed;
        // Canonical authored addresses only: bounded metadata, never cached world
        // approval. Mutable receiving-world authority is checked on every lookup.
        static readonly Dictionary<string, Vector2Int> coordinates = BuildCoordinates();
        static Dictionary<string, Vector2Int> BuildCoordinates()
        {
            var result = new Dictionary<string, Vector2Int>(StringComparer.Ordinal);
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    string id = WorldMap.ToZoneID(x, y);
                    if (SoddenDistrictPlan.IsSupportedZone(id) || SoddenCompositionPlan.IsWildernessZone(id))
                        result.Add(id, new Vector2Int(x, y));
                }
            return result;
        }

        public FlatPixelSoddenTravelCatalog(FlatPixelFallbackCatalog borrowedSelector)
            : this(Resources.Load<Texture2D>(ResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelSillEnvelopeCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelCellarFloorCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.CellarResourcePath), borrowedSelector,
                Resources.Load<Texture2D>(GroundResourcePath),
                Resources.Load<Texture2D>("Sprites/Environment/acid_pond"),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.VegetationResourcePath)) { }

        /// <summary>Each injected group is independent. Null/wrong-size groups
        /// never reload Resources. Borrowed dependencies are not changed or disposed.</summary>
        public FlatPixelSoddenTravelCatalog(Texture2D atlas28, Texture2D opening10,
            Texture2D sill24, Texture2D floors4, Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector)
            : this(atlas28, opening10, sill24, floors4, cellar9, borrowedSelector, null) { }

        public FlatPixelSoddenTravelCatalog(Texture2D atlas28, Texture2D opening10,
            Texture2D sill24, Texture2D floors4, Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector,
            Texture2D ground36)
            : this(atlas28, opening10, sill24, floors4, cellar9, borrowedSelector, ground36, IsSupportedZone) { }

        /// <summary>Optional approved AcidPool surface and DryBrush reuse. Older injected
        /// constructors do not load either group. AcidPond semantics are not aliased.</summary>
        public FlatPixelSoddenTravelCatalog(Texture2D atlas28, Texture2D opening10,
            Texture2D sill24, Texture2D floors4, Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector,
            Texture2D ground36, Texture2D acid16, Texture2D vegetation4)
            : this(atlas28, opening10, sill24, floors4, cellar9, borrowedSelector, ground36,
                IsSupportedZone, acid16, vegetation4) { }

        /// <summary>The same Sodden art and rules for another admitted area (ordinary settlements).</summary>
        internal FlatPixelSoddenTravelCatalog(Texture2D atlas28, Texture2D opening10,
            Texture2D sill24, Texture2D floors4, Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector,
            Texture2D ground36, Func<Zone, bool> admission)
            : this(atlas28, opening10, sill24, floors4, cellar9, borrowedSelector, ground36, admission, null, null) { }
        FlatPixelSoddenTravelCatalog(Texture2D atlas28, Texture2D opening10,
            Texture2D sill24, Texture2D floors4, Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector,
            Texture2D ground36, Func<Zone, bool> admission, Texture2D acid16, Texture2D vegetation4)
        {
            selector = borrowedSelector; admits = admission;
            if (selector == null || admits == null) return;
            travel = Frames(atlas28, 28, "travel");
            reeds = Frames(opening10, 10, "reeds");
            grass = Frames(sill24, 24, "grass");
            stoneFloor = Frames(floors4, 4, "floor");
            masonry = Frames(cellar9, 9, "stone");
            fenGround = Frames(ground36, 36, "fen ground");
            brush = Frames(vegetation4, 4, "dry brush");
            acid = AcidFrame(acid16);
        }

        public static bool IsSupportedZone(Zone zone)
        {
            if (zone?.ZoneID == null || !coordinates.TryGetValue(zone.ZoneID, out var point)) return false;
            var manager = WorldLocationContext.For(zone);
            if (manager?.CachedZones == null || !manager.CachedZones.TryGetValue(zone.ZoneID, out var current)
                || !ReferenceEquals(current, zone)) return false;
            var map = manager.WorldMap;
            if (map?.Tiles == null || map.POIs == null
                || map.Tiles.GetLength(0) != WorldMap.Width || map.Tiles.GetLength(1) != WorldMap.Height
                || map.POIs.GetLength(0) != WorldMap.Width || map.POIs.GetLength(1) != WorldMap.Height) return false;
            // Saved lair identity outlives mutable map labels. This query neither
            // creates a ledger nor generates or adopts a graph during rendering.
            return map.GetBiome(point.x, point.y) == BiomeType.Sodden
                && map.GetPOI(point.x, point.y) == null
                && !LairStacks.HasSavedColumn(manager, zone.ZoneID);
        }

        /// <summary>Peat works static memory only: keep the selector's remembered
        /// StoneFloor or StoneWall frame. Grass stays on fallback: no durable
        /// last-seen surface records distinguish it from underlying wet ground. Never read hidden condition,
        /// tile state, adjacent cells or other occupants; the caller dims once.</summary>
        public bool TryResolveRemembered(Zone zone, int x, int y, Entity owner,
            out Tile groundTile, out Tile wallTile)
        {
            groundTile = null; wallTile = null;
            if (disposed || selector == null || owner == null || zone?.ZoneID != SoddenDistrictPlan.WorksZoneID
                || !IsSupportedZone(zone) || !admits(zone)) return false;
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.ParentZone != zone || cell.X != x || cell.Y != y
                || !cell.Explored || cell.IsVisible || !selector.TryResolve(zone, x, y, out var selected)
                || !selected.Remembered || !ReferenceEquals(selected.Owner, owner)) return false;
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || render.RenderLayer != 0 || physics == null || physics.Takeable
                || physics.InInventory != null || physics.Equipped != null || HasForeignMeaning(owner, false)
                || owner.HasPart<BrainPart>() || owner.HasPart<Body>()
                || owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")
                || owner.HasPart<StackerPart>() || owner.HasPart<SpatialFootprintPart>()
                || !string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant)) return false;
            if (owner.BlueprintName == "StoneFloor")
            {
                if (!owner.HasTag("Terrain") || owner.HasTag("Wall") || owner.HasTag("Barren")
                    || owner.HasTag("Vegetation") || owner.HasPart<MaterialPart>()
                    || owner.HasPart<ThermalPart>() || owner.HasPart<DestructiblePart>()
                    || render.RenderString != "." || render.GlyphVariants != "...,.'`") return false;
                groundTile = stoneFloor == null ? null : stoneFloor[GroundVariantAt(x, y)];
            }
            else if (owner.BlueprintName == "StoneWall")
            {
                if (!owner.HasTag("Wall") || owner.HasTag("Vegetation") || render.RenderString != "#"
                    || !EmptyVariants(render) || !Material(owner, "Stone") || Owned<DestructiblePart>(owner) == null) return false;
                wallTile = masonry == null ? null : masonry[8];
            }
            return groundTile != null || wallTile != null;
        }

        public bool TryResolveForeground(Zone zone, int x, int y, Entity owner, out Tile tile)
        {
            tile = null;
            if (owner?.BlueprintName is not ("AcidPool" or "DryBrush" or "Duckboard" or "MirePool"
                or "PeatBank" or "DeadTree" or "Reeds" or "StoneWall")) return false;
            if (!ReadyCell(zone, x, y, out var cell) || !Selected(zone, x, y, owner)) return false;
            if (owner.BlueprintName == "AcidPool")
            {
                if (!TryAcidOwner(zone, x, y, out var pool, out _) || !ReferenceEquals(pool, owner)) return false;
                tile = acid; return true;
            }
            if (owner?.BlueprintName == "DryBrush")
            {
                if (!IsSupportedZone(zone) || !FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(owner)) return false;
                tile = brush == null ? null : brush[3]; return tile != null;
            }
            int frame = ForegroundFrame(owner, zone.TileState.Get(x, y), x, y);
            if (frame < 0) return false;
            if (owner.BlueprintName == "Reeds") tile = reeds == null ? null : reeds[frame];
            else if (owner.BlueprintName == "StoneWall") tile = masonry == null ? null : masonry[8];
            else if (owner.BlueprintName == "MirePool" && fenGround != null)
                tile = MireTile(zone, x, y, owner);
            else if (travel != null)
            {
                if (owner.BlueprintName == "Duckboard")
                {
                    if (!IsDisclosedBoard(zone, cell, owner, out var board) || !ReferenceEquals(board, owner)) return false;
                    frame = BoardMask(zone, x, y);
                }
                tile = travel[frame];
            }
            return tile != null;
        }

        /// <summary>Only actual ordinary lower material. Live coating/hazard,
        /// cultivated soil or another disclosed ground owner outranks dry ground.</summary>
        public bool TryResolveGround(Zone zone, int x, int y, out Tile tile, out Entity floor)
        {
            tile = null; floor = null;
            if (!ReadyCell(zone, x, y, out var cell)) return false;
            var state = zone.TileState.Get(x, y);
            if (IsSoleAcid(state) && TryAcidOwner(zone, x, y, out _, out var acidFloor))
            { floor = acidFloor; tile = fenGround[FenGroundVariantAt(zone, x, y)]; return true; }
            bool fixture = false, dew = false;
            // Owner-local cultivation is checked below with disclosed owned parts.
            // The gameplay helper ignores Render visibility and would leak hidden owners.
            Entity grassOwner = null, stoneOwner = null;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner)) continue;
                // OrdinaryFloor already rejects invalid ownership, competing
                // materials and fixture roles for these two base materials.
                if (owner.BlueprintName == "Grass")
                {
                    if (grassOwner != null || !OrdinaryFloor(owner, true)) return false;
                    grassOwner = owner;
                    continue;
                }
                else if (owner.BlueprintName == "StoneFloor")
                {
                    if (stoneOwner != null || !OrdinaryFloor(owner, false)) return false;
                    stoneOwner = owner;
                    continue;
                }
                // Hidden/foreign/custodied owners cannot disclose themselves by
                // erasing visible ground. Independent actual tile state still wins.
                if (VisiblePhysicalOwner(owner))
                {
                    // Audited ordinary fixtures retain their actual grass beneath
                    // independent live hazard marks. Sites stay separate.
                    if ((IsSupportedZone(zone) || owner.BlueprintName=="PeatBog" && PeatWorksRelief.IsSpivenor(zone))
                        && (FlatPixelSpreadEnvironmentCatalog.IsEligibleFixture(owner)
                        || owner.BlueprintName=="BrinePool" && PeatWorksRelief.Supports(zone) && !PeatWorksRelief.IsCopse(zone.ZoneID)
                            && FlatPixelKitchenBrineCatalog.HasBrineBody(owner)
                            && (FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(state)
                                || owner.GetPart<LiquidPoolPart>().Volume==0 && (state==null || state.Coatings.Count==0))))
                    { if (fixture) return false; fixture = true; }
                    else if (owner.BlueprintName=="Greatdew"
                        && (zone.ZoneID==PeatWorksRelief.OilCut || PeatWorksRelief.IsSpivenor(zone))
                        && FlatPixelGreatdewCatalog.HasNativeForm(owner))
                    {
                        // The plant is a trigger above the soil. Keep real grass
                        // beneath it without overriding liquid, gas or other traps.
                        if (dew) return false;
                        dew = true;
                    }
                    else if (!(IsSupportedZone(zone) && FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(owner))
                        && CompetingGround(owner, state, x, y)
                        && !PeatWorksRelief.SpireGroundOwner(zone,cell,owner)) return false;
                }
            }
            if (dew && (fixture || grassOwner == null || stoneOwner != null)) return false;
            if (state != null && !state.IsEmpty && !fixture) return false;
            if (fixture && (grassOwner == null || stoneOwner != null)) return false;
            if (stoneOwner != null)
            { floor = stoneOwner; tile = stoneFloor == null ? null : stoneFloor[GroundVariantAt(x, y)]; }
            else if (grassOwner != null)
            {
                floor = grassOwner;
                tile = fenGround != null ? fenGround[FenGroundVariantAt(zone, x, y)]
                    : grass == null ? null : grass[20 + GroundVariantAt(x, y)];
            }
            if (tile != null) return true;
            floor = null; return false;
        }

        /// <summary>Caller still authorizes the examine document. Only the same
        /// disclosed world subject can borrow this native image; board
        /// portraits use isolated frame0 rather than revealing neighboring geometry.</summary>
        public bool TryGetSubjectSprite(Zone zone, Entity owner, int x, int y, out Sprite sprite)
        {
            sprite = null;
            if (owner?.BlueprintName == "AcidPool")
            {
                if (!TryAcidOwner(zone, x, y, out var pool, out _) || !ReferenceEquals(pool, owner)) return false;
                sprite = acid.sprite; return true;
            }
            if (owner?.BlueprintName == "Duckboard")
            {
                if (travel == null || !TryBoardOwner(zone, x, y, out var board) || !ReferenceEquals(board, owner)) return false;
                sprite = travel[0].sprite; return sprite != null;
            }
            if (owner?.BlueprintName == "MirePool")
            {
                if (!ReadyCell(zone, x, y, out _)) return false;
                // Preserve the already-selected subject contract, including merged
                // same-liquid sources. Only the new covered route requires a sole pool.
                if (Selected(zone, x, y, owner))
                { if (ForegroundFrame(owner, zone.TileState.Get(x, y), x, y) < 0) return false; }
                else if (!TryMireOwner(zone, x, y, out var pool) || !ReferenceEquals(pool, owner)) return false;
                var tile = fenGround != null ? fenGround[Owned<LiquidPoolPart>(owner).Volume == 0 ? 20 : 4]
                    : travel == null ? null : travel[ForegroundFrame(owner, zone.TileState.Get(x, y), x, y)];
                sprite = tile == null ? null : tile.sprite; return sprite != null;
            }
            if (!ReadyCell(zone, x, y, out _) || !Selected(zone, x, y, owner)) return false;
            if (TryResolveForeground(zone, x, y, owner, out var foreground))
            { sprite = foreground.sprite; return sprite != null; }
            if (TryResolveGround(zone, x, y, out var ground, out var floor) && floor == owner)
            { sprite = ground.sprite; return sprite != null; }
            return false;
        }

        // Exact ordinary surface admission only. A native acid body requires its
        // real quiet grass backing, one live liquid owner and no competing surface.
        public Tile CoveredAcid(Zone zone, int x, int y)
            => TryAcidOwner(zone, x, y, out var pool, out _) && !Selected(zone, x, y, pool) ? acid : null;
        bool TryAcidOwner(Zone zone, int x, int y, out Entity pool, out Entity floor)
        {
            pool = null; floor = null;
            if (acid == null || fenGround == null || !ReadyCell(zone, x, y, out var cell)
                || !AcidSurface(zone,cell,out pool,out floor)
                || !(IsSupportedZone(zone) || PeatWorksRelief.IsSpivenor(zone))) return false;
            return selector.TryResolve(zone, x, y, out var selected)
                && !selected.Remembered && AcidVisibleUnder(zone,cell,pool,selected.Owner);
        }

        // The relief pass already knows the district. Use the exact same
        // physical checks for a visible acid neighbor as for its own tile.
        internal static bool AcidVisibleUnder(Zone zone, Cell cell, Entity pool, Entity selected)
            => ReferenceEquals(selected,pool)
                || BoardCover(selected) && Placed(zone,cell,selected) && VisiblePhysicalOwner(selected);

        internal static bool AcidSurface(Zone zone,Cell cell,out Entity pool,out Entity floor)
        {
            pool = null; floor = null;
            if (cell == null || cell.ParentZone != zone || !cell.Explored || !cell.IsVisible
                || !IsSoleAcid(zone.TileState.Get(cell.X, cell.Y))) return false;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (owner.BlueprintName == "AcidPool")
                { if (pool != null || !EligibleAcid(owner)) return false; pool = owner; }
                else if (owner.BlueprintName == "Grass")
                { if (floor != null || !OrdinaryFloor(owner, true) || HasForeignMeaning(owner, false)) return false; floor = owner; }
                else if (!BoardCover(owner)) return false;
            }
            return pool != null && floor != null;
        }
        internal static bool IsSoleAcid(ZoneTileState.TileState state)
            => state != null && state.Coatings.Count == 1 && state.Coatings[0].Id == "acid"
                && state.Coatings[0].Turns == ZoneTileState.Permanent && string.IsNullOrEmpty(state.Coatings[0].ProjectionOwnerId);
        static bool EligibleAcid(Entity owner)
        {
            if (!PlainOwner(owner) || HasForeignMeaning(owner, true) || !owner.HasTag("Terrain")
                || owner.HasTag("Wall") || owner.HasTag("Vegetation") || owner.HasTag("Solid")
                || owner.HasPart<Body>() || owner.HasPart<BrainPart>() || owner.GetStat("Hitpoints") != null
                || owner.HasPart<TileStateSourcePart>() || owner.HasPart<BurnOffGasPart>() || owner.HasPart<DestructiblePart>()
                || owner.HasPart<StairsDownPart>() || owner.HasPart<StairsUpPart>()) return false;
            var r = Owned<RenderPart>(owner); var p = Owned<PhysicsPart>(owner); var m = Owned<MaterialPart>(owner);
            var l = Owned<LiquidPoolPart>(owner); var t = Owned<ThermalPart>(owner);
            return r.RenderString == "~" && r.ColorString == "&G" && r.RenderLayer == 1
                && EmptyVariants(r) && string.IsNullOrEmpty(r.BackgroundColor) && !p.Solid
                && Owned<ExaminablePart>(owner) != null && m != null && m.MaterialID == "Acid"
                && m.Combustibility == 0 && m.Conductivity == 0 && m.Porosity == 0
                && m.HasMaterialTag("Liquid") && m.HasMaterialTag("Acid")
                && l != null && l.LiquidId == "acid" && l.Volume > 0 && NeutralThermal(owner)
                && float.IsFinite(t.VaporTemperature) && t.Temperature < t.VaporTemperature;
        }
        static Tile AcidFrame(Texture2D texture)
        {
            if (texture == null || texture.width != 16 || texture.height != 16) return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
            sprite.name = "Live16x24 Sodden acid surface"; sprite.hideFlags = HideFlags.HideAndDontSave;
            var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name; tile.sprite = sprite;
            tile.hideFlags = HideFlags.HideAndDontSave; tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None;
            return tile;
        }

        /// <summary>Exact independent coating truth, including a depleted pool
        /// body which still owns a wet film. Mixtures, ice and expired layers refuse.</summary>
        internal static bool IsSoleLiveMire(ZoneTileState.TileState state)
            => state != null && state.Coatings.Count == 1
                && state.Coatings[0].Id == "bog-mire" && state.Coatings[0].Turns > 0;

        bool ReadyCell(Zone zone, int x, int y, out Cell cell)
        {
            cell = null;
            if (disposed || selector == null || admits == null || !admits(zone)) return false;
            cell = zone.GetCell(x, y);
            return cell != null && cell.ParentZone == zone && cell.X == x && cell.Y == y
                && cell.Explored && cell.IsVisible;
        }
        bool Selected(Zone zone, int x, int y, Entity owner)
            => owner != null && selector.TryResolve(zone, x, y, out var selected)
                && !selected.Remembered && ReferenceEquals(selected.Owner, owner);
        /// <summary>Use the existing lower decoration layer only while a real actor/item
        /// covers the board. The selected foreground and independent floor/hazards stay intact.</summary>
        public Tile CoveredBoard(Zone zone, int x, int y)
        {
            if (travel == null || !TryBoardOwner(zone, x, y, out var board) || Selected(zone, x, y, board)) return null;
            return travel[BoardMask(zone, x, y)];
        }
        int BoardMask(Zone zone, int x, int y)
        {
            int mask = 0;
            if (TryBoardOwner(zone, x, y - 1, out _)) mask |= 1;
            if (TryBoardOwner(zone, x + 1, y, out _)) mask |= 2;
            if (TryBoardOwner(zone, x, y + 1, out _)) mask |= 4;
            if (TryBoardOwner(zone, x - 1, y, out _)) mask |= 8;
            return mask;
        }
        bool TryBoardOwner(Zone zone, int x, int y, out Entity board)
        {
            board = null;
            if (!ReadyCell(zone, x, y, out var cell)
                || !selector.TryResolve(zone, x, y, out var selected) || selected.Remembered) return false;
            return IsDisclosedBoard(zone,cell,selected.Owner,out board);
        }

        // A settlement can use the exact same test below its own visible
        // occupant without loading a second travel catalog or guessing by name.
        internal static bool IsDisclosedBoard(Zone zone, Cell cell, Entity selectedOwner, out Entity board)
        {
            board = null;
            if (cell==null || !cell.Explored || !cell.IsVisible || cell.ParentZone!=zone) return false;
            int x=cell.X, y=cell.Y;
            foreach (var owner in cell.Occupants)
            {
                // Hidden owners cannot reveal themselves by removing a disclosed board.
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (owner.BlueprintName == "Duckboard")
                {
                    if (board != null || ForegroundFrame(owner, zone.TileState.Get(x, y), x, y) != 0) return false;
                    board = owner;
                }
                else if (!BoardCover(owner) && (owner.HasTag("Solid") || Owned<PhysicsPart>(owner).Solid)) return false;
            }
            return board != null && (ReferenceEquals(selectedOwner, board)
                || BoardCover(selectedOwner) && Placed(zone, cell, selectedOwner) && VisiblePhysicalOwner(selectedOwner));
        }
        internal static bool BoardCover(Entity owner)
            => owner != null && (owner.HasTag("Player") || owner.HasTag("Creature") || owner.HasTag("Item")
                // Remains inherit PhysicalObject, not Item. Keep the surface
                // beneath them just as we do for other loose objects.
                || owner.HasTag("Corpse") && Owned<PhysicsPart>(owner) is {Takeable:true, Solid:false});

        /// <summary>A disclosed canonical pool remains water beneath a real actor/item.
        /// The caller sets RepresentedMire only when this actual tile is submitted.</summary>
        public Tile CoveredMire(Zone zone, int x, int y)
        {
            if (!TryMireOwner(zone, x, y, out var pool) || Selected(zone, x, y, pool)) return null;
            return MireTile(zone, x, y, pool);
        }
        Tile MireTile(Zone zone, int x, int y, Entity pool)
        {
            if (fenGround == null) return travel == null ? null : travel[ForegroundFrame(pool, zone.TileState.Get(x, y), x, y)];
            int mask = 0;
            if (MireAt(zone, x, y - 1)) mask |= 1;
            if (MireAt(zone, x + 1, y)) mask |= 2;
            if (MireAt(zone, x, y + 1)) mask |= 4;
            if (MireAt(zone, x - 1, y)) mask |= 8;
            return fenGround[(Owned<LiquidPoolPart>(pool).Volume == 0 ? 20 : 4) + mask];
        }
        bool TryMireOwner(Zone zone, int x, int y, out Entity pool)
        {
            pool = null;
            if (!ReadyCell(zone, x, y, out var cell)
                || !selector.TryResolve(zone, x, y, out var selected) || selected.Remembered) return false;
            var state = zone.TileState.Get(x, y);
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (owner.BlueprintName == "MirePool")
                {
                    if (pool != null || ForegroundFrame(owner, state, x, y) < 0) return false;
                    pool = owner;
                }
                else if (!BoardCover(owner) && (owner.HasTag("Solid") || Owned<PhysicsPart>(owner).Solid
                    || CompetingGround(owner, state, x, y))) return false;
            }
            return pool != null && (ReferenceEquals(selected.Owner, pool)
                || BoardCover(selected.Owner) && Placed(zone, cell, selected.Owner) && VisiblePhysicalOwner(selected.Owner));
        }

        // In the wild the common two-owner cell has just one visible
        // backdrop, selected by the ordinary glyph resolver, and a native
        // pool. The pool rules out a second ground material. Join it to
        // the current four disclosed neighbours just like the full path.
        internal bool TryPaintPool(Zone zone,int x,int y,Entity owner,out Tile tile)
        {
            tile=null;
            if (fenGround==null || !ReadyCell(zone,x,y,out var cell) ||
                cell.SpatialOwners!=null || cell.SpatialAnchors!=null ||
                cell.Objects.Count!=2 || cell.Objects[1]!=owner ||
                !PlainMire(owner,zone.TileState.Get(x,y),out _,out _)) return false;
            var grass=cell.Objects[0];
            if (!PlainGrass(grass) || !Placed(zone,cell,grass)) return false;
            tile=MireTile(zone,x,y,owner);
            return tile!=null;
        }

        static bool MireAt(Zone zone, int x, int y)
        {
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.ParentZone != zone || cell.X != x || cell.Y != y
                || !cell.Explored || !cell.IsVisible) return false;
            // A real actor standing in water does not turn it into shore. Only
            // current disclosed physical pool owners count; no hidden-owner probe.
            Entity pool = null;
            foreach (var owner in cell.Occupants)
            {
                if (owner.BlueprintName != "MirePool" || !Placed(zone, cell, owner)
                    || !VisiblePhysicalOwner(owner)) continue;
                if (pool != null || ForegroundFrame(owner, zone.TileState.Get(x, y), x, y) < 0) return false;
                pool = owner;
            }
            return pool != null;
        }

        /// <summary>A Duckboard, Reeds or PeatBank the Sodden would draw natively, by exactly its
        /// rule (none of the three reads tile state). Shared with ordinary settlements.</summary>
        internal static bool IsSettlementFixture(Entity owner, int x, int y)
            => (owner?.BlueprintName == "Duckboard" || owner?.BlueprintName == "Reeds" || owner?.BlueprintName == "PeatBank")
                && ForegroundFrame(owner, null, x, y) >= 0;

        // Most of a visible fen is one standing floor with or without
        // a second pool. Read the current owners even if neither square
        // was dirtied. A tie goes to the last object, as in VisibleOwner.
        // None of these part types has a changing tint in NeedsRender.
        internal static bool StillFenOwner(Cell cell,out Entity result)
        {
            result=null;
            var objects=cell.Objects;
            if (cell.SpatialOwners!=null || cell.SpatialAnchors!=null || objects.Count is not (1 or 2))
                return false;
            var grass=objects[0];
            var floor=grass.Parts;
            if (grass.BlueprintName!="Grass" || floor.Count!=3 ||
                floor[0] is not RenderPart { Visible:true } a ||
                floor[1] is not PhysicsPart { Takeable:false } || floor[2] is not ExaminablePart ||
                grass.HasTag("Item") || grass.HasTag("Corpse")) return false;
            if (objects.Count==2)
            {
                var pool=objects[1];
                var body=pool.Parts;
                if (pool.BlueprintName!="MirePool" || body.Count!=9 ||
                    body[0] is not RenderPart { Visible:true } b ||
                    body[1] is not PhysicsPart { Takeable:false } ||
                    body[2] is not ExaminablePart || body[3] is not MaterialPart ||
                    body[4] is not LiquidPoolPart || body[5] is not ThermalPart ||
                    body[6] is not TileStateSourcePart || body[7] is not DestructiblePart ||
                    body[8] is not BurnOffGasPart || pool.HasTag("Item") || pool.HasTag("Corpse")) return false;
                if (b.RenderLayer>=a.RenderLayer) { result=pool; return true; }
            }
            result=grass;
            return true;
        }

        // A plain unobstructed mire with liquid above freezing always
        // takes rain as water and can bubble. Reread the live parts proven
        // by StillFenOwner on each observation. A different order, cover,
        // footprint, actor or effect falls through to each system's full
        // rules (in particular ice can still take rain).
        internal static bool OpenWater(Zone zone, Cell cell)
        {
            if (cell.Objects.Count!=2 || cell.Level!=WalkLevel.Ground || !WeatherPixels.Exposed(zone,cell,false) ||
                !StillFenOwner(cell,out var owner) || owner!=cell.Objects[1] ||
                string.IsNullOrEmpty(owner.ID) || owner.SpatialZone!=zone || zone.GetEntityCell(owner)!=cell ||
                !FlatPixelFallbackCatalog.CurrentCell(zone,cell)) return false;
            var parts=owner.Parts;
            var water=(LiquidPoolPart)parts[4];
            var thermal=(ThermalPart)parts[5];
            var body=(PhysicsPart)parts[1];
            return parts[0].ParentEntity==owner && body.ParentEntity==owner && body.InInventory==null &&
                body.Equipped==null && water.ParentEntity==owner && water.LiquidId=="bog-mire" && water.Volume>0 &&
                parts[7] is DestructiblePart { Gone:false, HP:>0 } && !thermal.IsAflame &&
                thermal.Temperature>thermal.FreezeTemperature;
        }

        // A plain wild pool is evaluated for its own body, for four
        // shoreline joins and every time the source renews. Read the exact
        // current parts once. Anything else (including an old save with a
        // different order, an extra handler or a duplicate) goes through
        // the full admission and competing-owner checks below.
        internal static bool PlainMire(Entity owner, ZoneTileState.TileState state,
            out RenderPart render, out int volume)
        {
            render=null;
            volume=-1;
            if (owner?.BlueprintName!="MirePool" || owner.Tags.Count!=4 || !owner.HasTag("Terrain") ||
                !owner.HasTag("Liquid") || !owner.HasTag("Water") || !owner.HasTag("Organic")) return false;
            var p=owner.Parts;
            if (p.Count!=9 || p[0] is not RenderPart r || p[1] is not PhysicsPart ph ||
                p[2] is not ExaminablePart || p[3] is not MaterialPart material ||
                p[4] is not LiquidPoolPart pool || p[5] is not ThermalPart thermal ||
                p[6] is not TileStateSourcePart source || p[7] is not DestructiblePart body ||
                p[8] is not BurnOffGasPart) return false;
            for (int i=0;i<p.Count;i++)
                if (p[i].ParentEntity!=owner) return false;
            // Only these concrete types have the known set of render handlers.
            if (r.GetType()!=typeof(RenderPart) || ph.GetType()!=typeof(PhysicsPart) ||
                p[2].GetType()!=typeof(ExaminablePart) || material.GetType()!=typeof(MaterialPart) ||
                pool.GetType()!=typeof(LiquidPoolPart) || thermal.GetType()!=typeof(ThermalPart) ||
                source.GetType()!=typeof(TileStateSourcePart) || body.GetType()!=typeof(DestructiblePart) ||
                p[8].GetType()!=typeof(BurnOffGasPart)) return false;
            if (!r.Visible || !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant)
                || ph.Takeable || ph.InInventory!=null || ph.Equipped!=null || source.CoatingTurns<=0 ||
                !MireBody(r,ph,material,body,thermal,pool,source) || !IsSoleLiveMire(state)) return false;
            render=r;
            volume=pool.Volume;
            return true;
        }

        static bool MireBody(RenderPart render,PhysicsPart physics,MaterialPart material,DestructiblePart body,
            ThermalPart thermal,LiquidPoolPart pool,TileStateSourcePart source)
            => EmptyVariants(render) && render.RenderString=="~" && !physics.Solid
                && material?.MaterialID=="Peat" && body is { Gone:false, HP:>0 } && Neutral(thermal)
                && pool is { LiquidId:"bog-mire", Volume:>=0 } && source?.EffectiveCoating=="bog-mire";

        internal static int ForegroundFrame(Entity owner, ZoneTileState.TileState state, int x, int y)
        {
            if (PlainMire(owner,state,out _,out int stock)) return MireFrameAt(x,y,stock==0);
            if (!PlainOwner(owner) || HasForeignMeaning(owner, owner.BlueprintName == "MirePool")) return -1;
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            switch (owner.BlueprintName)
            {
                case "Duckboard":
                    return EmptyVariants(render) && render.RenderString == "=" && owner.HasTag("Terrain")
                        && !owner.HasTag("Wall") && !owner.HasTag("Vegetation") && !owner.HasTag("Solid") && !physics.Solid
                        && Material(owner, "Wood") && Intact(owner) && NeutralThermal(owner) ? 0 : -1;
                case "MirePool":
                    var pool = Owned<LiquidPoolPart>(owner); var source = Owned<TileStateSourcePart>(owner);
                    return owner.HasTag("Terrain") && !owner.HasTag("Wall") && !owner.HasTag("Vegetation") && !owner.HasTag("Solid")
                        && MireBody(render,physics,Owned<MaterialPart>(owner),Owned<DestructiblePart>(owner),
                            Owned<ThermalPart>(owner),pool,source) && Owned<BurnOffGasPart>(owner)!=null
                        && (source.CoatingTurns>0 && IsSoleLiveMire(state) || source.CoatingTurns==0
                            && owner.HasPart<PeatShelfPart>() && PeatShelfPart.At(owner.SpatialZone,x,y)!=PeatShelfPart.Face.None)
                        ? MireFrameAt(x, y, pool.Volume == 0) : -1;
                case "PeatBank":
                    return EmptyVariants(render) && render.RenderString == "#" && owner.HasTag("Terrain")
                        && owner.HasTag("Wall") && owner.HasTag("Solid") && !owner.HasTag("Vegetation") && physics.Solid
                        && Material(owner, "Peat") && Intact(owner) && NeutralThermal(owner) ? 18 + ((x + y) & 1) : -1;
                case "DeadTree":
                    return EmptyVariants(render) && render.RenderString == "T" && owner.HasTag("Terrain")
                        && owner.HasTag("Vegetation") && owner.HasTag("Solid") && !owner.HasTag("Wall") && physics.Solid
                        && Material(owner, "Wood") && Intact(owner) && NeutralThermal(owner) ? 20 + ((x + y) & 1) : -1;
                case "Reeds":
                    return render.RenderString == "|" && render.GlyphVariants == "|!" && owner.HasTag("Terrain")
                        && owner.HasTag("Vegetation") && !owner.HasTag("Wall") && !owner.HasTag("Solid") && !physics.Solid
                        && !owner.HasPart<MaterialPart>() && !owner.HasPart<ThermalPart>() && !owner.HasPart<DestructiblePart>()
                        ? 3 + ((x + y) & 1) : -1;
                case "StoneWall":
                    return EmptyVariants(render) && render.RenderString == "#" && owner.HasTag("Wall")
                        && owner.HasTag("Solid") && !owner.HasTag("Vegetation") && physics.Solid
                        && Material(owner, "Stone") && Intact(owner) && NeutralThermal(owner) ? 8 : -1;
                default: return -1;
            }
        }
        // A bare fen floor also lies beneath most adjacent joins. Prove
        // all three standard parts in one read. Extra handlers and tags,
        // changed render properties and old layouts use the general rules.
        internal static bool PlainGrass(Entity grass)
        {
            if (grass?.BlueprintName != "Grass" || grass.Tags.Count != 3 ||
                !grass.HasTag("Terrain") || !grass.HasTag("Vegetation") || !grass.HasTag("Plantable"))
                return false;
            var p = grass.Parts;
            return p.Count == 3 && p[0] is RenderPart r && p[1] is PhysicsPart body &&
                r.GetType() == typeof(RenderPart) && body.GetType() == typeof(PhysicsPart) &&
                p[2].GetType() == typeof(ExaminablePart) &&
                r.ParentEntity == grass && body.ParentEntity == grass && p[2].ParentEntity == grass &&
                !body.Solid && !body.Takeable && body.InInventory == null && body.Equipped == null &&
                r.Visible && r.RenderString == "." && r.GlyphVariants == "...,.'`" &&
                string.IsNullOrEmpty(r.VisualID) && string.IsNullOrEmpty(r.VisualVariant);
        }

        internal static bool OrdinaryFloor(Entity owner, bool isGrass)
        {
            if (isGrass && PlainGrass(owner)) return true;
            if (!PlainOwner(owner) || HasForeignMeaning(owner, false) || !owner.HasTag("Terrain")
                || owner.HasTag("Barren") || owner.HasTag("Wall") || owner.HasTag("Solid") || Owned<PhysicsPart>(owner).Solid
                || owner.HasPart<MaterialPart>() || owner.HasPart<ThermalPart>() || owner.HasPart<DestructiblePart>()) return false;
            var render = Owned<RenderPart>(owner);
            return render.RenderString == "." && render.GlyphVariants == "...,.'`"
                && (isGrass ? owner.HasTag("Plantable") && owner.HasTag("Vegetation") : !owner.HasTag("Vegetation"));
        }
        static bool PlainOwner(Entity owner)
        {
            if (owner == null || owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")) return false;
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || physics == null || physics.Takeable
                || physics.InInventory != null || physics.Equipped != null
                || !string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant)) return false;
            if (owner.HasPart<StackerPart>())
            { var stack = Owned<StackerPart>(owner); if (stack == null || stack.StackCount <= 0) return false; }
            if (owner.HasPart<SpatialFootprintPart>())
            {
                var footprint = Owned<SpatialFootprintPart>(owner);
                if (footprint == null || footprint.Offsets.Length != 1 || footprint.Offsets[0] != Vector2Int.zero) return false;
            }
            // Native RGB is submitted white. Keep the existing event-driven tint
            // for any active effect that overrides its owner's color; no Render event here.
            if (owner.HasPart<StatusEffectsPart>())
            {
                var effects = Owned<StatusEffectsPart>(owner);
                if (effects == null || effects.GetRenderColorOverride() != null) return false;
            }
            return true;
        }
        static bool HasForeignMeaning(Entity owner, bool mire)
            => owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || (owner.HasPart<HarvestablePart>()
                    && (owner.BlueprintName != "DeadTree" || Owned<HarvestablePart>(owner)?.IsTimberChop != true))
                || owner.HasPart<RepairablePart>() || owner.HasPart<DoorPart>()
                || owner.HasPart<CampfirePart>() || owner.HasPart<TorchLightPart>() || owner.HasPart<AlchemyStillPart>()
                || owner.HasPart<SoddenPreparationPart>() || owner.HasPart<ContainerPart>()
                || owner.HasPart<TriggerOnStepPart>() || owner.HasPart<GasPoolPart>() || owner.HasPart<FiniteLiquidFilmPart>()
                || !mire && (owner.HasPart<LiquidPoolPart>() || owner.HasPart<TileStateSourcePart>() || owner.HasPart<BurnOffGasPart>())
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker");
        static bool EmptyVariants(RenderPart render) => string.IsNullOrEmpty(render.GlyphVariants);
        static bool Material(Entity owner, string id) => Owned<MaterialPart>(owner)?.MaterialID == id;
        static bool Intact(Entity owner)
        { var structure = Owned<DestructiblePart>(owner); return structure != null && !structure.Gone && structure.HP > 0; }
        static bool NeutralThermal(Entity owner) => Neutral(Owned<ThermalPart>(owner));
        static bool Neutral(ThermalPart thermal)
        {
            return thermal != null && float.IsFinite(thermal.Temperature) && float.IsFinite(thermal.FreezeTemperature)
                && float.IsFinite(thermal.FlameTemperature) && thermal.Temperature > thermal.FreezeTemperature
                && thermal.Temperature < thermal.FlameTemperature;
        }
        static bool Placed(Zone zone, Cell cell, Entity owner)
        {
            if (owner == null || owner.SpatialZone != zone) return false;
            var anchor = zone.GetEntityCell(owner);
            if (anchor == null || !anchor.Objects.Contains(owner)) return false;
            if (!owner.HasPart<SpatialFootprintPart>()) return anchor == cell;
            var footprint = Owned<SpatialFootprintPart>(owner);
            return footprint != null && zone.IsFootprintCurrent(owner)
                && SpatialQuery.DistanceToCell(zone, owner, cell.X, cell.Y) == 0;
        }
        static bool VisiblePhysicalOwner(Entity owner)
        {
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || physics == null || physics.InInventory != null || physics.Equipped != null) return false;
            if (!owner.HasPart<StackerPart>()) return true;
            var stack = Owned<StackerPart>(owner); return stack != null && stack.StackCount > 0;
        }
        static bool CompetingGround(Entity owner, ZoneTileState.TileState state, int x, int y)
            => Owned<CropPart>(owner) != null || Owned<FieldHarvestPart>(owner) != null || Owned<CultivatedSoilPart>(owner) != null
                || Owned<LiquidPoolPart>(owner) != null || Owned<TileStateSourcePart>(owner) != null
                || (Owned<GasPoolPart>(owner) != null && !BloomSporeArt.Animated(owner))
                || Owned<TriggerOnStepPart>(owner) != null
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker")
                || owner.HasTag("Terrain") && !owner.HasTag("Wall")
                    && owner.BlueprintName != "Grass" && owner.BlueprintName != "StoneFloor"
                    && !NeutralDryOverlay(owner, state, x, y) && !FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(owner);
        static bool NeutralDryOverlay(Entity owner, ZoneTileState.TileState state, int x, int y)
            => (owner.BlueprintName == "Reeds" || owner.BlueprintName == "DeadTree" || owner.BlueprintName == "Duckboard")
                && ForegroundFrame(owner, state, x, y) >= 0;
        // Exact sole-owned semantic parts reject both foreign parents and duplicate
        // parts; borrowing the first GetPart result alone would accept ambiguity.
        static T Owned<T>(Entity owner) where T : Part
        {
            T found = null;
            if (owner == null) return null;
            for (int i = 0; i < owner.Parts.Count; i++)
                if (owner.Parts[i] is T part)
                { if (found != null || part.ParentEntity != owner) return null; found = part; }
            return found;
        }
        static int MireFrameAt(int x, int y, bool depleted)
        {
            int variation = GroundVariantAt(x, y);
            return variation == 0 ? (depleted ? 17 : 16) : (depleted ? 24 : 21) + variation;
        }
        static int GroundVariantAt(int x, int y)
        {
            uint value = unchecked((uint)x * 0x9e3779b1u ^ (uint)y * 0x85ebca77u);
            value ^= value >> 16; value = unchecked(value * 0x7feb352du); value ^= value >> 15;
            return (value & 15u) < 12u ? 0 : 1 + (int)((value >> 4) % 3u);
        }
        static int FenGroundVariantAt(Zone zone, int x, int y)
        {
            // Shared edge colors keep the coarse density patches from becoming
            // checkerboard paving. Preserve the old per-cell stone variant hash.
            // Only special sites need to parse the address. Ordinary surface
            // coordinates were computed once when the catalog was loaded.
            if (!coordinates.TryGetValue(zone.ZoneID, out var point))
            {
                var (px, py, _) = WorldMap.FromZoneID(zone.ZoneID);
                point = new Vector2Int(px, py);
            }
            uint seed = unchecked((uint)WorldLocationContext.For(zone).WorldSeed);
            uint value = unchecked((uint)((point.x * Zone.Width + x) / 7) * 0x9e3779b1u
                ^ (uint)((point.y * Zone.Height + y) / 5) * 0x85ebca77u
                ^ seed);
            value ^= value >> 16; value = unchecked(value * 0x7feb352du); value ^= value >> 15;
            if ((value & 7u) < 4u) return 0;
            // Fine gaps and mixed detail shapes break stamp lattices inside
            // detailed patches. Quiet patches remain quiet; no runtime RNG.
            uint fine = unchecked((uint)(point.x * Zone.Width + x) * 0x85ebca6bu
                ^ (uint)(point.y * Zone.Height + y) * 0xc2b2ae35u ^ seed * 0x9e3779b9u);
            fine ^= fine >> 16; fine = unchecked(fine * 0x7feb352du); fine ^= fine >> 15;
            return fine % 3u == 0u ? 0 : 1 + (int)((fine >> 8) % 3u);
        }
        static Tile[] Frames(Texture2D texture, int count, string group)
        {
            if (texture == null || texture.width != count * Width || texture.height != Height) return null;
            var tiles = new Tile[count];
            for (int i = 0; i < count; i++)
            {
                var sprite = Sprite.Create(texture, new Rect(i * Width, 0, Width, Height),
                    new Vector2(.5f, .5f), Width, 0, SpriteMeshType.FullRect);
                sprite.name = "Live16x24 Sodden " + group + " " + i; sprite.hideFlags = HideFlags.HideAndDontSave;
                var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name;
                tile.hideFlags = HideFlags.HideAndDontSave; tile.sprite = sprite;
                tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None; tiles[i] = tile;
            }
            return tiles;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            DestroyFrames(travel); DestroyFrames(reeds); DestroyFrames(grass); DestroyFrames(stoneFloor); DestroyFrames(masonry);
            DestroyFrames(fenGround); DestroyFrames(brush);
            if (acid != null) { DestroyOwned(acid.sprite); DestroyOwned(acid); }
        }
        static void DestroyFrames(Tile[] tiles)
        {
            if (tiles == null) return;
            foreach (var tile in tiles)
            { if (tile == null) continue; DestroyOwned(tile.sprite); DestroyOwned(tile); }
        }
        static void DestroyOwned(Object value)
        { if (value == null) return; if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
    }
}
