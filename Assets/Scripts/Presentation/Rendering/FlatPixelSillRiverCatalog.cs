using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>Visible ordinary Sill river substrate. Borrows the unchanged
    /// opening-ground atlas and selector; owns cached water views and a small seasonal shoreline sheet.
    /// No remembered pool reads, simulation events or material mutations.</summary>
    public sealed partial class FlatPixelSillRiverCatalog : IDisposable
    {
        public const string ResourcePath = FlatPixelOpeningGroundCatalog.ResourcePath;
        readonly FlatPixelFallbackCatalog selector;
        readonly Tile[] water;
        readonly Func<Zone, bool> admits;
        readonly Func<Entity, bool> substrate;
        bool disposed;

        public FlatPixelSillRiverCatalog(FlatPixelFallbackCatalog borrowedSelector)
            : this(Resources.Load<Texture2D>(ResourcePath), borrowedSelector) { }

        /// <summary>Full approved 336x24 atlas; only frames0–15 are borrowed.
        /// Null/malformed input stays unavailable without a resource reload.
        /// Texture and selector remain caller-owned.</summary>
        public FlatPixelSillRiverCatalog(Texture2D openingGround21, FlatPixelFallbackCatalog borrowedSelector)
            : this(openingGround21, borrowedSelector, IsSupportedZone, OrdinaryGrass) { }

        /// <summary>The same water views and pool rules for another admitted area (ordinary
        /// settlements). <paramref name="plainSubstrate"/> names the dry ground a pool may lie on;
        /// any other terrain beneath it still refuses.</summary>
        internal FlatPixelSillRiverCatalog(Texture2D openingGround21, FlatPixelFallbackCatalog borrowedSelector,
            Func<Zone, bool> admission, Func<Entity, bool> plainSubstrate)
        {
            selector = borrowedSelector; admits = admission; substrate = plainSubstrate;
            if (admits == null || substrate == null) return;
            if (selector == null || openingGround21 == null || openingGround21.width != 336 || openingGround21.height != 24) return;
            water = new Tile[16];
            for (int i = 0; i < water.Length; i++)
            {
                var sprite = Sprite.Create(openingGround21, new Rect(i * 16, 0, 16, 24),
                    new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
                sprite.name = "Live16x24 Sill river " + i; sprite.hideFlags = HideFlags.HideAndDontSave;
                var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name;
                tile.hideFlags = HideFlags.HideAndDontSave; tile.sprite = sprite;
                tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None; water[i] = tile;
            }
        }

        public static bool IsSupportedZone(Zone zone) => FlatPixelSillEnvelopeCatalog.IsSupportedZone(zone);

        /// <summary>Returns the unique real positive-volume water source beneath
        /// a selected actor/item or ordinary grass. Only its selected glyph and
        /// sole water mark may be suppressed; independent hazards remain visible.</summary>
        public bool TryResolveWaterGround(Zone zone, int x, int y, out Tile tile, out Entity source)
        {
            tile = null; source = null;
            if (water == null || !ReadyCell(zone, x, y, out var cell)) return false;
            var coating=zone.TileState.Get(x,y);
            bool frozen=SoleRiverIce(coating,cell);
            if (!frozen && !PermanentWater(coating)) return false;
            Entity actual = null;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (owner.BlueprintName == "WaterPuddle")
                { if (actual != null || !OrdinaryPool(owner)) return false; actual = owner; }
                else if (substrate(owner)) { }
                else if (CompetingGround(owner) && !SunkenMarker(zone,owner)) return false;
            }
            if (actual == null) return false;
            if (frozen)
            {
                if (banks==null) DrawBanks();
                source=actual;
                int turns=coating.Coatings[0].Turns;
                tile=banks[turns>=3 ? 24 : turns==2 ? 25 : 26];
                return true;
            }
            // The original atlas encodes exposed DRY banks, not water connections.
            // Unknown/remembered neighbors contribute no bank and expose no state.
            int mask = 0;
            if (DisclosedDry(zone, x, y - 1)) mask |= 1;
            if (DisclosedDry(zone, x + 1, y)) mask |= 2;
            if (DisclosedDry(zone, x, y + 1)) mask |= 4;
            if (DisclosedDry(zone, x - 1, y)) mask |= 8;
            source = actual;
            tile = mask == 1 ? RiverShelfTile(zone,x,y) ?? water[mask] : water[mask];
            return true;
        }

        public bool TryGetSubjectSprite(Zone zone, Entity owner, int x, int y, out Sprite sprite)
        {
            sprite = null;
            if (owner == null || !ReadyCell(zone, x, y, out _)
                || !selector.TryResolve(zone, x, y, out var picked) || picked.Remembered || !ReferenceEquals(picked.Owner, owner)) return false;
            if (!TryResolveWaterGround(zone, x, y, out var tile, out var source) || !ReferenceEquals(source, owner)) return false;
            sprite = tile.sprite; return sprite != null;
        }

        bool ReadyCell(Zone zone, int x, int y, out Cell cell)
        {
            cell = null;
            if (disposed || selector == null || admits == null || !admits(zone)) return false;
            cell = zone.GetCell(x, y);
            return cell != null && cell.ParentZone == zone && cell.X == x && cell.Y == y && cell.Explored && cell.IsVisible
                && selector.TryResolve(zone, x, y, out var selected) && !selected.Remembered;
        }
        bool DisclosedDry(Zone zone, int x, int y)
        {
            // The center proved current Sill authority; visibility precedes live state.
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.ParentZone != zone || cell.X != x || cell.Y != y || !cell.Explored || !cell.IsVisible
                || !selector.TryResolve(zone, x, y, out var picked) || picked.Remembered) return false;
            var coatings = zone.TileState.Get(x, y)?.Coatings;
            return coatings == null || coatings.Count == 0;
        }
        internal static bool SoleRiverIce(ZoneTileState.TileState state,Cell cell)
        {
            if (state?.Coatings==null || state.Coatings.Count!=1
                || state.Coatings[0] is not { Id:"ice", Turns:>0 } ice || !string.IsNullOrEmpty(ice.ProjectionOwnerId)
                || cell is not { Explored:true, IsVisible:true })return false;
            foreach(var owner in cell.Objects)
                if(owner.GetPart<RiverIcePart>()?.At(cell.ParentZone,cell)==true)return true;
            return false;
        }

        // The authored river can reach laid stone at Sill. Village fire
        // scatter can also land at the water's edge. Exempt only these
        // actual beds and marks, never a second source or active terrain.
        private static bool SunkenMarker(Zone zone,Entity entity)
        {
            if(zone.ZoneID is not (WorldMap.StartingZoneID or "Overworld.5.9.0" or DrownedLedgerCompositionPlan.ZoneID) ||
                entity.HasPart<LiquidPoolPart>() || entity.HasPart<CultivatedSoilPart>() ||
                entity.HasPart<TileStateSourcePart>()) return false;
            if(entity.HasPart<TriggerOnStepPart>())
                return PeatWorksRelief.RiverStump(zone,entity) && PeatWorksRelief.TownAt(zone)==TownStyle.Sill;
            bool ash=FlatPixelSettlementGroundCatalog.OrdinaryScorch(entity) ||
                FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(entity);
            if(zone.ZoneID==WorldMap.StartingZoneID)
                return (ash || entity.BlueprintName=="StoneFloor" && FlatPixelSettlementGroundCatalog.OrdinaryGround(entity) ||
                    entity.BlueprintName is "OvenGroundMarker" or "LanternGroundMarker" &&
                    entity.HasTag(entity.BlueprintName) && entity.GetPart<RenderPart>() is {RenderLayer:0}) &&
                    PeatWorksRelief.TownAt(zone)==TownStyle.Sill;
            if(!ash)return false;
            if(zone.ZoneID=="Overworld.5.9.0")return PeatWorksRelief.TownAt(zone)==TownStyle.Posy;
            var ctx=WorldLocationContext.For(zone);
            return PeatWorksRelief.Supports(zone) && ctx.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                !LairStacks.HasSavedColumn(ctx,zone.ZoneID);
        }

        internal static bool VisibleRiver(Zone zone,int x,int y)
        {
            var c=zone.GetCell(x,y);
            if(c is not {IsVisible:true,Explored:true} || c.ParentZone!=zone ||
                !PermanentWater(zone.TileState.Get(x,y))) return false;
            bool pool=false;
            foreach (var owner in c.Occupants)
            {
                if (!Placed(zone,c,owner) || !VisiblePhysicalOwner(owner)) continue;
                if (owner.BlueprintName=="WaterPuddle")
                {
                    if(pool || !OrdinaryPool(owner))return false;
                    pool=true;
                }
                else if(!OrdinaryGrass(owner) && CompetingGround(owner) && !SunkenMarker(zone,owner)) return false;
            }
            return pool;
        }

        internal static bool PermanentWater(ZoneTileState.TileState state)
        {
            if (state?.Coatings == null || state.Coatings.Count != 1) return false;
            var coating = state.Coatings[0];
            return coating != null && coating.Id == "water" && coating.Turns == ZoneTileState.Permanent
                && string.IsNullOrEmpty(coating.ProjectionOwnerId);
        }
        // A visible water glyph on the Salt-Vault river can also carry
        // a fresh oil coating. Do not grant it the clean river receipt.
        internal static bool ExposedOilyWater(Zone zone,int x,int y,Entity owner)
        {
            var coatings=zone.TileState.Get(x,y)?.Coatings;
            if(coatings==null || coatings.Count!=2 || !OrdinaryPool(owner))return false;
            bool water=false,oil=false;
            foreach(var c in coatings)
            {
                if(c==null || !string.IsNullOrEmpty(c.ProjectionOwnerId))return false;
                if(c.Id=="water" && c.Turns==ZoneTileState.Permanent)water=true;
                if(c.Id=="oil" && c.Turns>0)oil=true;
            }
            if(!water || !oil)return false;
            var cell=zone.GetCell(x,y);
            if(!cell.IsVisible || !cell.Explored || !Placed(zone,cell,owner))return false;
            foreach(var other in cell.Occupants)
                if(other!=owner && Placed(zone,cell,other) && VisiblePhysicalOwner(other)
                    && CompetingGround(other) && !FlatPixelSettlementGroundCatalog.OrdinaryGround(other))return false;
            return true;
        }
        internal static bool OrdinaryPool(Entity owner,bool allowSpent=false)
        {
            if (!PlainTerrain(owner) || ForeignMeaning(owner) || owner.HasTag("Vegetation") || owner.HasTag("Plantable")
                || owner.HasPart<DestructiblePart>()) return false;
            var render = Owned<RenderPart>(owner); var material = Owned<MaterialPart>(owner);
            var thermal = Owned<ThermalPart>(owner); var pool = Owned<LiquidPoolPart>(owner);
            // WaterPuddle's blueprint is blue; LiquidPool.Initialize applies
            // the registered water definition's cyan during ordinary bootstrap/load.
            return render.RenderString == "~" && (render.ColorString == "&B" || render.ColorString == "&c") && render.RenderLayer == 1
                && string.IsNullOrEmpty(render.BackgroundColor) && string.IsNullOrEmpty(render.GlyphVariants)
                && material != null && material.MaterialID == "Water" && material.Combustibility == 0f
                && material.HasMaterialTag("Liquid") && material.HasMaterialTag("Water") && owner.HasTag("Liquid") && owner.HasTag("Water")
                && pool != null && pool.LiquidId == "water" && (pool.Volume > 0 || allowSpent && pool.Volume==0)
                && thermal != null && float.IsFinite(thermal.Temperature) && float.IsFinite(thermal.FreezeTemperature)
                && float.IsFinite(thermal.FlameTemperature) && float.IsFinite(thermal.VaporTemperature)
                && thermal.Temperature > thermal.FreezeTemperature && thermal.Temperature < thermal.VaporTemperature
                && thermal.Temperature < thermal.FlameTemperature;
        }
        internal static bool OrdinaryGrass(Entity owner)
        {
            if (!PlainTerrain(owner) || ForeignMeaning(owner) || !owner.HasTag("Vegetation") || !owner.HasTag("Plantable")
                || owner.HasPart<MaterialPart>() || owner.HasPart<ThermalPart>() || owner.HasPart<DestructiblePart>()) return false;
            // LiveReach still requires disclosed, permanent, unmixed water.
            if (owner.HasPart<LiquidPoolPart>())
                return owner.SpatialZone?.IsSpillReceiver(owner) == true;
            var render = Owned<RenderPart>(owner);
            return render.RenderString == "." && render.ColorString == "&g" && render.BackgroundColor == "^g"
                && render.RenderLayer == 0 && render.GlyphVariants == "...,.'`";
        }
        static bool PlainTerrain(Entity owner)
        {
            if (owner == null || !owner.HasTag("Terrain") || owner.HasTag("Creature") || owner.HasTag("Player")
                || owner.HasTag("Item") || owner.HasTag("Solid") || owner.HasTag("Wall") || owner.HasTag("Barren")
                || owner.GetStat("Hitpoints") != null || Owned<ExaminablePart>(owner) == null) return false;
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || physics == null || physics.Solid || physics.Takeable
                || physics.InInventory != null || physics.Equipped != null
                || !string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant)) return false;
            if (owner.HasPart<StackerPart>())
            { var stack = Owned<StackerPart>(owner); if (stack == null || stack.StackCount <= 0) return false; }
            if (owner.HasPart<SpatialFootprintPart>())
            { var footprint = Owned<SpatialFootprintPart>(owner); if (footprint == null || footprint.Offsets.Length != 1 || footprint.Offsets[0] != Vector2Int.zero) return false; }
            if (owner.HasPart<StatusEffectsPart>())
            { var effects = Owned<StatusEffectsPart>(owner); if (effects == null || effects.GetRenderColorOverride() != null) return false; }
            return true;
        }
        static bool ForeignMeaning(Entity owner)
            => owner.HasPart<Body>() || owner.HasPart<BrainPart>() || owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>()
                || owner.HasPart<CultivatedSoilPart>() || owner.HasPart<WellPart>()
                || owner.GetPart<HarvestablePart>() is { } harvest && (harvest is not RiverClayShelfPart
                    || owner.BlueprintName != "WaterPuddle" || !owner.HasTag("FlowsEast"))
                || owner.HasPart<RepairablePart>() || owner.HasPart<DoorPart>() || owner.HasPart<ContainerPart>() || owner.HasPart<InventoryPart>()
                || owner.HasPart<ConversationPart>() || owner.HasPart<TraderPart>() || owner.HasPart<LockPart>()
                || owner.HasPart("Restable") || owner.HasTag("Restable") || owner.HasPart<RegionalSignpostPart>()
                || owner.HasPart<CampfirePart>() || owner.HasPart<TorchLightPart>() || owner.HasPart<LightSourcePart>()
                || owner.HasPart<AlchemyStillPart>() || owner.HasPart<SoddenPreparationPart>() || owner.HasPart<TriggerOnStepPart>()
                || owner.HasPart<StairsDownPart>() || owner.HasPart<StairsUpPart>() || owner.HasPart<TileStateSourcePart>()
                || owner.HasPart<GasPoolPart>() || owner.HasPart<FiniteLiquidFilmPart>() || owner.HasPart<BurnOffGasPart>()
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker");
        static bool CompetingGround(Entity owner)
            => owner.HasTag("Terrain") || owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || owner.HasPart<LiquidPoolPart>() || BloomSporeArt.BlocksGround(owner) || owner.HasPart<TileStateSourcePart>()
                || owner.HasPart<TriggerOnStepPart>() || owner.HasPart<FiniteLiquidFilmPart>() || owner.HasPart<WellPart>()
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker");
        static bool Placed(Zone zone, Cell cell, Entity owner)
        {
            if (owner == null || owner.SpatialZone != zone) return false;
            var anchor = zone.GetEntityCell(owner);
            if (anchor == null || !anchor.Objects.Contains(owner)) return false;
            if (!owner.HasPart<SpatialFootprintPart>()) return anchor == cell;
            var footprint = Owned<SpatialFootprintPart>(owner);
            return footprint != null && zone.IsFootprintCurrent(owner) && SpatialQuery.DistanceToCell(zone, owner, cell.X, cell.Y) == 0;
        }
        static bool VisiblePhysicalOwner(Entity owner)
        {
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || physics == null || physics.InInventory != null || physics.Equipped != null) return false;
            if (!owner.HasPart<StackerPart>()) return true;
            var stack = Owned<StackerPart>(owner); return stack != null && stack.StackCount > 0;
        }
        static T Owned<T>(Entity owner) where T : Part
        {
            T found = null;
            if (owner == null) return null;
            for (int i = 0; i < owner.Parts.Count; i++) if (owner.Parts[i] is T part)
            { if (found != null || part.ParentEntity != owner) return null; found = part; }
            return found;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            DisposeBanks();
            if (water == null) return;
            foreach (var tile in water) if (tile != null) { DestroyOwned(tile.sprite); DestroyOwned(tile); }
        }
        static void DestroyOwned(Object value)
        { if (value == null) return; if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
    }
}
