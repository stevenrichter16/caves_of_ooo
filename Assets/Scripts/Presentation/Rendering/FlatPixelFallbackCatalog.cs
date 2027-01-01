using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    internal static class FieldOpportunityAppearance
    {
        internal static bool IsDormantNorthLichen(Zone zone, Entity owner)
            => owner?.BlueprintName == "FrostLichenPatch" && zone?.GetEntityCell(owner) is { Explored: true, IsVisible: true }
                && owner.GetPart<SeasonalHarvestPart>() is { } source && source.ParentEntity == owner
                && source.TryGetNorthLichenReadiness(zone, out bool ready) && !ready;

        internal static bool TryGet(Zone zone, Entity owner, out char glyph, out string color)
        {
            glyph = default;
            color = null;
            if (owner?.BlueprintName is not (RainClaySeamSite.Source or RainClaySeamSite.BarkSource or SeasonalSeedSite.Stand
                    or BiomeCropPlacement.EarlyPitchpod or SillSettlingPocket.Deposit or DryBranchSite.Blueprint
                    or "FrostLichenPatch" or "CampAwning" or "CampSettlingTray" or BrineRimStockPart.Ground or CartHarnessPart.Cart) || owner.SpatialZone != zone
                || zone?.GetEntityCell(owner) is not { Explored: true, IsVisible: true })
                return false;

            var source = owner.GetPart<HarvestablePart>();
            var collector = owner.GetPart<RainCollectorPart>();
            var (symbol, tint) = (source?.ParentEntity == owner ? source : null) switch
            {
                RainSeamHarvestPart seam => seam.Appearance(zone),
                DryBranchStockPart branch => branch.Appearance(zone),
                SillSettlingDepositPart deposit when owner.BlueprintName == SillSettlingPocket.Deposit => deposit.Appearance(zone),
                SeasonalHarvestPart stand when owner.BlueprintName == SeasonalSeedSite.Stand => stand.KnotflaxAppearance(zone),
                SeasonalHarvestPart stand when owner.BlueprintName == BiomeCropPlacement.EarlyPitchpod => stand.EarlyPitchpodAppearance(zone),
                SeasonalHarvestPart when IsDormantNorthLichen(zone, owner) => ("_", "&c"),
                _ when owner.BlueprintName == "CampAwning" && collector?.ParentEntity == owner => collector.PublicClothAppearance(zone),
                _ when owner.BlueprintName == "CampSettlingTray" && owner.GetPart<SettlingTrayPart>() is { } tray => tray.Appearance(zone),
                _ when owner.BlueprintName == BrineRimStockPart.Ground && owner.GetPart<BrineRimStockPart>() is { } rim => rim.Appearance(zone),
                _ when owner.BlueprintName == CartHarnessPart.Cart && owner.GetPart<CartHarnessPart>() is { } harness => harness.Appearance(zone),
                _ => default
            };
            if (symbol?.Length != 1 || !AsciiWorldRenderPolicy.IsPrintableGlyph(symbol[0])
                || !AsciiWorldRenderPolicy.IsValidColorString(tint)) return false;
            glyph = symbol[0];
            color = tint;
            return true;
        }
    }

    /// <summary>
    /// Identity-preserving world glyphs in native 16x24 cells. This catalog owns
    /// copies of the borrowed world bank, never changes native-art admission,
    /// and never dispatches Render events or authorizes an examine document.
    /// </summary>
    public sealed partial class FlatPixelFallbackCatalog : IDisposable
    {
        private const int Width = 16, Height = 24, GlyphHeight = 16, Padding = 4;
        private const int Columns = 16, GlyphCount = 256, BackgroundIndex = GlyphCount;
        private const int AtlasWidth = Columns * Width, AtlasHeight = (LastFixture / Columns + 1) * Height;
        private const float MemoryDim = .35f;
        private readonly Tile[] _tiles = new Tile[LastFixture + 1];
        private readonly Sprite[] _sprites = new Sprite[LastFixture + 1];
        private readonly bool[] _hasInk = new bool[GlyphCount];
        private Texture2D _atlas;
        private bool _disposed;
        internal Tile BackgroundTile => _disposed ? null : _tiles[BackgroundIndex];

        public FlatPixelFallbackCatalog() : this(CP437TilesetGenerator.GetAtlasTexture()) { }

        /// <summary>Copies a borrowed readable 256x256 world bank once. Invalid
        /// injection stays unavailable; it never substitutes a global resource.</summary>
        public FlatPixelFallbackCatalog(Texture2D sourceAtlas)
        {
            if (sourceAtlas == null || sourceAtlas.width != AtlasWidth
                || sourceAtlas.height != GlyphHeight * Columns || !sourceAtlas.isReadable) return;
            Color32[] source;
            try { source = sourceAtlas.GetPixels32(); }
            catch (UnityException) { return; }

            for (int glyph = 0; glyph < GlyphCount; glyph++)
            {
                int left = glyph % Columns * Width;
                int bottom = (Columns - 1 - glyph / Columns) * GlyphHeight;
                for (int y = 0; y < GlyphHeight && !_hasInk[glyph]; y++)
                    for (int x = 0; x < Width; x++)
                        if (source[(bottom + y) * AtlasWidth + left + x].a != 0)
                        { _hasInk[glyph] = true; break; }
            }
            if (!_hasInk[AsciiWorldRenderPolicy.FallbackGlyph]) return;
            BuildAtlas(source);
        }

        /// <summary>Resolves only the current explored cell and its legitimate
        /// occupants. Supports unskinned zones without admitting regional art.
        /// Colors are semantic base colors; the live renderer owns its one
        /// Render event and lighting pass.</summary>
        public bool TryResolve(Zone zone, int x, int y, out FlatPixelGreyboxCell result)
        {
            result = default;
            if (!Ready(zone)) return false;
            Cell cell = zone.GetCell(x, y);
            if (!CurrentCell(zone, cell) || cell.X != x || cell.Y != y || !cell.Explored) return false;

            bool remembered = !cell.IsVisible;
            Entity owner = null;
            RenderPart selectedRender = null;
            int topLayer = int.MinValue, backgroundLayer = int.MinValue;
            Color background = Color.black;
            foreach (Entity candidate in cell.Occupants)
            {
                if (!CurrentOwner(zone, cell, candidate, out RenderPart render)
                    || remembered && !CanRemember(candidate, render)) continue;
                // Once prepared, the original layer-two stalks are the bed.
                // Don't cover a new layer-one seed or change the saved render.
                int layer=render.RenderLayer;
                if (!remembered && layer==2 && FlatPixelSpreadEnvironmentCatalog.PreparedStubble(candidate)
                    && CultivatedSoilPart.ExactBed(zone,cell)?.ParentEntity==candidate)
                    layer=0;
                if (layer >= topLayer)
                {
                    owner = candidate;
                    selectedRender = render;
                    topLayer = layer;
                }
                // Bloom floats above the existing tile even when another
                // occupant wins the foreground. Keep the underlying color.
                if (render.RenderLayer < backgroundLayer || BloomSporeArt.Animated(candidate)) continue;
                Color authoredBackground = QudColorParser.ParseBackground(render.BackgroundColor);
                if (authoredBackground.a <= 0) continue;
                background = QudColorParser.DarkenForBackground(authoredBackground);
                backgroundLayer = render.RenderLayer;
            }

            char? opportunityGlyph = null;
            Color? opportunityColor = null;
            if (!remembered && FieldOpportunityAppearance.TryGet(zone, owner, out char glyph, out string color))
            {
                opportunityGlyph = glyph;
                opportunityColor = QudColorParser.Parse(color);
            }
            Tile foreground = selectedRender == null ? null : _tiles[Glyph(selectedRender, x, y, opportunityGlyph)];
            Color foregroundColor = opportunityColor ?? (selectedRender == null ? Color.white : ForegroundColor(selectedRender));
            var fixture = !remembered && selectedRender != null && owner != null ? WorkFixture(owner, opportunityGlyph) : null;
            if (fixture)
            {
                foreground = fixture;
                if (!owner.HasPart<GasPoolPart>()) foregroundColor = Color.white;
            }
            if (!remembered && owner?.BlueprintName is ("WovenFishTrap" or "CampFishTrap")
                && selectedRender?.RenderString == "u" && string.IsNullOrEmpty(selectedRender.VisualID)
                && string.IsNullOrEmpty(selectedRender.VisualVariant) && string.IsNullOrEmpty(selectedRender.GlyphVariants))
            {
                foreground = FishCreel(owner.BlueprintName == "CampFishTrap",
                    owner.GetPart<FishTrapPart>()?.ShowsCatch(zone,WorldClock.CurrentTick) == true);
                foregroundColor = Color.white;
            }
            if (opportunityGlyph is char stage && owner?.BlueprintName == SeasonalSeedSite.Stand
                && selectedRender?.RenderString == "#" && string.IsNullOrEmpty(selectedRender.VisualID)
                && string.IsNullOrEmpty(selectedRender.VisualVariant) && string.IsNullOrEmpty(selectedRender.GlyphVariants)
                && KnotflaxTile(stage) is Tile stand)
            {
                foreground = stand;
                foregroundColor = Color.white;
            }
            if (remembered)
            {
                background *= MemoryDim; background.a = 1;
                foregroundColor *= MemoryDim; foregroundColor.a = 1;
            }
            result = new FlatPixelGreyboxCell(_tiles[BackgroundIndex], foreground, background,
                foregroundColor, owner, owner == null ? FlatPixelGreyboxKind.Ground : FlatPixelGreyboxKind.Unknown,
                FlatPixelGreyboxGround.Ground, remembered, !remembered && cell.BlocksMovement(), nativeForeground: fixture != null);
            return true;
        }

        /// <summary>Semantic image only, including carried subjects. The caller
        /// must separately prove current document/custody/disclosure authority.</summary>
        public bool TryGetSubjectSprite(Entity subject, int x, int y, out Sprite sprite, out Color tint)
        {
            sprite = null; tint = Color.white;
            if (_disposed || _atlas == null) return false;
            RenderPart render = subject?.GetPart<RenderPart>();
            if (render == null || !ReferenceEquals(render.ParentEntity, subject) || !render.Visible) return false;
            sprite = _sprites[Glyph(render, x, y)];
            tint = ForegroundColor(render);
            return true;
        }

        internal static bool IsCurrentGraph(Zone zone)
        {
            if (zone == null) return false;
            var manager = WorldLocationContext.For(zone);
            return manager == null || zone.ZoneID != null
                && manager.CachedZones != null && manager.CachedZones.TryGetValue(zone.ZoneID, out Zone current) && ReferenceEquals(current, zone);
        }

        internal bool Ready(Zone zone) => !_disposed && _atlas != null && IsCurrentGraph(zone);

        internal static bool CurrentCell(Zone zone, Cell cell)
            => cell != null && ReferenceEquals(cell.ParentZone, zone)
                && ReferenceEquals(zone.GetCell(cell.X,cell.Y,cell.Level),cell);

        internal static bool CurrentOwner(Zone zone, Cell cell, Entity owner, out RenderPart render)
        {
            // The same visible grass and walls are checked by the floor,
            // shoreline and crown selectors. Read all four live authorities
            // in one pass, preserving GetPart's first-match rule.
            render = null;
            if (owner == null) return false;
            PhysicsPart physics = null;
            StackerPart stack = null;
            SpatialFootprintPart footprint = null;
            var parts = owner.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part is RenderPart ink) render ??= ink;
                else if (part is PhysicsPart body) physics ??= body;
                else if (part is StackerPart pile) stack ??= pile;
                else if (part is SpatialFootprintPart area) footprint ??= area;
            }
            if (render == null || !render.Visible || !ReferenceEquals(render.ParentEntity, owner)
                || !ReferenceEquals(owner.SpatialZone, zone)) return false;
            Cell anchor = zone.GetEntityCell(owner);
            if (!CurrentCell(zone, anchor) || !anchor.Objects.Contains(owner)) return false;
            if (physics != null && (!ReferenceEquals(physics.ParentEntity, owner)
                || physics.InInventory != null || physics.Equipped != null)) return false;
            if (stack != null && (!ReferenceEquals(stack.ParentEntity, owner) || stack.StackCount <= 0)) return false;
            return footprint == null ? ReferenceEquals(anchor, cell)
                : ReferenceEquals(footprint.ParentEntity, owner) && zone.IsFootprintCurrent(owner)
                    && SpatialQuery.DistanceToCell(zone, owner, cell.X, cell.Y) == 0;
        }

        // An opening in a hedge can change sight over a whole meadow. For
        // ordinary terrain, one scan proves the absence of every live-state
        // family below. A new part or subclass always takes the full path.
        // Inspect the current list on every call, including after a mutation.
        internal static bool BasicTerrainParts(Entity owner, bool allowTimber = false)
        {
            foreach (var part in owner.Parts)
            {
                var type = part?.GetType();
                if (allowTimber && owner.BlueprintName == "Tree" &&
                    part is HarvestablePart { IsTimberChop:true } timber && timber.ParentEntity == owner) continue;
                if (type != typeof(RenderPart) && type != typeof(PhysicsPart) && type != typeof(ExaminablePart)
                    && type != typeof(MaterialPart) && type != typeof(ThermalPart) && type != typeof(DestructiblePart))
                    return false;
            }
            return true;
        }

        private static bool CanRemember(Entity owner, RenderPart render)
        {
            if (render.RenderLayer > 1 || !(owner.HasTag("Terrain") || owner.HasTag("Wall"))
                || owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")
                || owner.GetPart<PhysicsPart>()?.Takeable == true) return false;
            if (BasicTerrainParts(owner)) return true;
            // Reject whole live-state families before examining their values.
            // This is conservative static terrain, not a historical snapshot.
            return !owner.HasPart<CropPart>() && !owner.HasPart<FieldHarvestPart>()
                && !owner.HasPart<HarvestablePart>() && !owner.HasPart<RepairablePart>()
                && !owner.HasPart<LiquidPoolPart>() && !owner.HasPart<CampfirePart>()
                && !owner.HasPart<TorchLightPart>() && !owner.HasPart<DoorPart>()
                && !owner.HasPart<SealedLibraryBarrierPart>();
        }

        private int Glyph(RenderPart render, int x, int y, char? appearance = null)
        {
            char glyph = AsciiWorldRenderPolicy.FallbackGlyph;
            if (appearance.HasValue) glyph = appearance.Value;
            else if (!string.IsNullOrEmpty(render.GlyphVariants)) glyph = render.ResolveGlyph(x, y);
            // Avoid the validator's allocated diagnostic strings on malformed
            // input while retaining its actual printable/single-glyph contract.
            else if (render.RenderString != null && render.RenderString.Length == 1
                && AsciiWorldRenderPolicy.IsPrintableGlyph(render.RenderString[0]))
                glyph = AsciiWorldRenderPolicy.GetGlyphOrFallback(render, out _);
            if (glyph >= GlyphCount || !AsciiWorldRenderPolicy.IsPrintableGlyph(glyph)
                || glyph != AsciiWorldRenderPolicy.EmptyGlyph && !_hasInk[glyph])
                return AsciiWorldRenderPolicy.FallbackGlyph;
            return glyph;
        }

        internal static Color ForegroundColor(RenderPart render)
            => QudColorParser.Parse(AsciiWorldRenderPolicy.GetColorOrFallback(render, out _));

        private void BuildAtlas(Color32[] source)
        {
            var pixels = new Color32[AtlasWidth * AtlasHeight];
            for (int glyph = 0; glyph < GlyphCount; glyph++)
            {
                int left = glyph % Columns * Width;
                int sourceBottom = (Columns - 1 - glyph / Columns) * GlyphHeight;
                int bottom = glyph / Columns * Height + Padding;
                for (int y = 0; y < GlyphHeight; y++)
                    Array.Copy(source, (sourceBottom + y) * AtlasWidth + left,
                        pixels, (bottom + y) * AtlasWidth + left, Width);
            }
            int backgroundBottom = BackgroundIndex / Columns * Height;
            for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++)
                pixels[(backgroundBottom + y) * AtlasWidth + x] = new Color32(255, 255, 255, 255);
            PaintFixtures(pixels);
            _atlas = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGBA32, false)
            {
                name = "Live16x24 World Glyph Fallback", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            _atlas.SetPixels32(pixels);
            _atlas.Apply(false, false);
            for (int i = 0; i < _tiles.Length; i++)
            {
                var rect = new Rect(i % Columns * Width, i / Columns * Height, Width, Height);
                Sprite sprite = Sprite.Create(_atlas, rect, new Vector2(.5f, .5f), Width, 0, SpriteMeshType.FullRect);
                sprite.name = i > BackgroundIndex ? "Work fixture " + i : "Flat world glyph " + i;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = sprite.name; tile.hideFlags = HideFlags.HideAndDontSave;
                tile.sprite = sprite; tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None;
                _sprites[i] = sprite; _tiles[i] = tile;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseKnotflax();
            ReleaseCreels();
            foreach (Tile tile in _tiles) DestroyOwned(tile);
            foreach (Sprite sprite in _sprites) DestroyOwned(sprite);
            DestroyOwned(_atlas); _atlas = null;
        }

        private static void DestroyOwned(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
