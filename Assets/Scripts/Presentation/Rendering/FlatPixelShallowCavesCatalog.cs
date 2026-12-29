using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>Six current ordinary shallow-cave owners. Borrows immutable
    /// textures and the selector; owns only cached sprite/tile views.</summary>
    public sealed class FlatPixelShallowCavesCatalog : IDisposable
    {
        Func<Zone, bool> admits = IsSupportedZone;
        bool allowCoveredFloorReader;
        bool floorOnly;
        bool structuralOnly;
        bool sandstoneOnly;
        bool allowStoneFloor;
        bool rockBackdropOnly;
        string inhabitedHearthZone;
        bool inhabitedSundewBacking;
        bool foundingPlumeBacking;
        /// <summary>Olderdeep's real floors/walls, including stone beneath disclosed founding plumes.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingOlderdeepDescent()
        { admits = FlatPixelSiteAdmission.IsOlderdeepDescent; allowCoveredFloorReader = allowStoneFloor = structuralOnly = sandstoneOnly = foundingPlumeBacking = true; return this; }
        /// <summary>Cathedral sandstone only; no rock, stair or ambient borrowing.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingCathedralDescent()
        { admits = FlatPixelSiteAdmission.IsCathedralDescent; allowCoveredFloorReader = true; structuralOnly = sandstoneOnly = true; return this; }
        /// <summary>Root chamber sandstone and canonical rocks; no empty-cell or ending backing.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingRootChamber()
        { admits = FlatPixelSiteAdmission.IsRootChamber; allowCoveredFloorReader = true; structuralOnly = rockBackdropOnly = true; return this; }
        /// <summary>Lampwell sandstone/rocks, plus disclosed hearth/sundew backing in the inhabited second chamber.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingLampwellStone()
        { admits = FlatPixelSiteAdmission.IsLampwellStone; allowCoveredFloorReader = true; structuralOnly = rockBackdropOnly = true; inhabitedHearthZone = "Overworld.12.3.2"; inhabitedSundewBacking = true; return this; }
        /// <summary>Spivenor sandstone/rocks, plus disclosed hearth/sundew backing in the inhabited second chamber.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingSpivenorStone()
        { admits = FlatPixelSiteAdmission.IsSpivenorStone; allowCoveredFloorReader = true; structuralOnly = rockBackdropOnly = true; inhabitedHearthZone = "Overworld.16.4.2"; inhabitedSundewBacking = true; return this; }
        /// <summary>Real sandstone and low rockfall owners only; no ambient or stair borrowing.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingGinmereDescent()
        { admits = FlatPixelSiteAdmission.IsGinmereDescent; allowCoveredFloorReader = true; structuralOnly = true; return this; }
        /// <summary>Surface sandstone only; never lends cave bodies or ambient backing.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingGroveSinkholeFloors()
        { admits = FlatPixelSiteAdmission.IsGroveSinkholeFloor; allowCoveredFloorReader = allowStoneFloor = true; floorOnly = true; return this; }
        /// <summary>Separate instance for the bounded authored Stillleaf descent,
        /// retaining the ordinary owners, resource and disclosure contracts.</summary>
        internal FlatPixelShallowCavesCatalog AdmittingStillleafDescent()
        { admits = FlatPixelSiteAdmission.IsStillleafDescent; allowCoveredFloorReader = true; return this; }
        public const string ResourcePath = "Sprites/Live16x24/shallow-caves";
        public const int FrameCount = 2;
        const int Width = 16, Height = 24;
        readonly FlatPixelFallbackCatalog selector;
        readonly Tile[] walls, floors, stoneFloors, rubble, stalagmite, down, up;
        bool disposed;
        struct Address
        {
            public int X, Y;
            public string SurfaceID;
            public Address(int x, int y, string surface) { X = x; Y = y; SurfaceID = surface; }
        }
        static readonly Dictionary<string, Address> addresses = BuildAddresses();

        // Canonical strings and immutable coordinate facts are prepared once.
        // Mutable map, saved-column and current-graph authority are never cached.
        static Dictionary<string, Address> BuildAddresses()
        {
            var result = new Dictionary<string, Address>(StringComparer.Ordinal);
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    if (SinkholeSites.IsMouth(x, y) || x == RootSiteBuilder.WorldX && y == RootSiteBuilder.WorldY
                        || x == MultiCellPilotRuntime.WorldX && y == MultiCellPilotRuntime.WorldY) continue;
                    string surface = WorldMap.ToZoneID(x, y);
                    bool reserved = false;
                    foreach (var id in OverworldZoneManager.AuthoredWildernessZoneIDs)
                        if (id == surface) { reserved = true; break; }
                    if (reserved) continue;
                    var address = new Address(x, y, surface);
                    result.Add(WorldMap.ToZoneID(x, y, 1), address);
                    result.Add(WorldMap.ToZoneID(x, y, 2), address);
                }
            return result;
        }
        public FlatPixelShallowCavesCatalog(FlatPixelFallbackCatalog borrowedSelector)
            : this(Resources.Load<Texture2D>(ResourcePath),
                Resources.Load<Texture2D>(FlatPixelBeatingMaterialsCatalog.ResourcePath),
                Resources.Load<Texture2D>("Sprites/Environment/rubble"),
                Resources.Load<Texture2D>("Sprites/Environment/stalagmite"),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.AnchorsResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.CellarResourcePath), borrowedSelector) { }

        /// <summary>Each optional group fails independently. Explicit null input
        /// never reloads a resource. Square sources remain centered 16 PPU.</summary>
        public FlatPixelShallowCavesCatalog(Texture2D wall2, Texture2D beating34,
            Texture2D rubble16, Texture2D stalagmite16, Texture2D anchors12,
            Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector)
            : this(wall2, beating34, rubble16, stalagmite16, anchors12, cellar9, borrowedSelector, null) { }

        public FlatPixelShallowCavesCatalog(Texture2D wall2, Texture2D beating34,
            Texture2D rubble16, Texture2D stalagmite16, Texture2D anchors12,
            Texture2D cellar9, FlatPixelFallbackCatalog borrowedSelector, Texture2D optionalStone9)
        {
            selector = borrowedSelector;
            if (selector == null) return;
            walls = Frames(wall2, FrameCount, Height, 0, 2, "wall");
            floors = Frames(beating34, 34, Height, 12, 4, "floor");
            stoneFloors = Frames(optionalStone9, 9, Height, 4, 4, "stone floor");
            rubble = Frames(rubble16, 1, Width, 0, 1, "rubble");
            stalagmite = Frames(stalagmite16, 1, Width, 0, 1, "stalagmite");
            down = Frames(anchors12, 12, Height, 4, 1, "down");
            up = Frames(cellar9, 9, Height, 0, 1, "up");
        }
        public static bool IsSupportedZone(Zone zone)
        {
            if (zone?.ZoneID == null || !addresses.TryGetValue(zone.ZoneID, out var address)) return false;
            var manager = WorldLocationContext.For(zone);
            if (manager?.CachedZones == null || !manager.CachedZones.TryGetValue(zone.ZoneID, out var current)
                || !ReferenceEquals(current, zone)) return false;
            var map = manager.WorldMap;
            if (map?.Tiles == null || map.POIs == null
                || map.Tiles.GetLength(0) != WorldMap.Width || map.Tiles.GetLength(1) != WorldMap.Height
                || map.POIs.GetLength(0) != WorldMap.Width || map.POIs.GetLength(1) != WorldMap.Height) return false;
            // Derived current-column eligibility, not a claim about an arbitrary
            // edited/restored graph's original (unsaved) generation provenance.
            return map.GetPOI(address.X, address.Y) == null
                && !LairStacks.HasSavedColumn(manager, address.SurfaceID);
        }
        // Keep this admission separate from the surface map's fog and clock.
        internal static bool UnderSodden(Zone zone)
            => IsSupportedZone(zone) && addresses.TryGetValue(zone.ZoneID, out var address)
                && WorldLocationContext.For(zone).WorldMap.GetBiome(address.X, address.Y) == BiomeType.Sodden;

        // A worked stone wall is distinct from the softer native rock. It can
        // stand on rubble and need not have an Examine paragraph of its own.
        internal static bool Masonry(Entity owner)
            => owner?.BlueprintName == "Wall" && owner.HasTag("Wall") && !ForeignMeaning(owner)
                && Owned<PhysicsPart>(owner) is { Solid:true, Takeable:false, InInventory:null, Equipped:null }
                && Owned<RenderPart>(owner) is { Visible:true, RenderString:"#", RenderLayer:0 } render
                && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant)
                && string.IsNullOrEmpty(render.GlyphVariants) && !owner.HasTag("Player") && !owner.HasPart<BrainPart>()
                && Stone(owner) && Owned<DestructiblePart>(owner) is { Gone:false, Indestructible:false, HP:>0 } wall
                && wall.HP<=wall.MaxHP;

        internal static bool DisclosedRock(Entity owner)
            => owner?.BlueprintName == "SandstoneWall" && OrdinaryForeground(owner);

        internal static bool Quartz(Entity owner)
            => owner?.BlueprintName == "GlowQuartzVein" && PlainOwner(owner) && owner.HasTag("MineralVein")
                && Owned<RenderPart>(owner) is { RenderString:"*" }
                && Owned<HarvestablePart>(owner) is { Harvested:false, YieldBlueprint:"GlowQuartz" };

        public bool TryResolveGround(Zone zone, int x, int y, out Tile tile, out Entity floor)
        {
            tile = null; floor = null;
            if ((floors == null && (!allowStoneFloor || stoneFloors == null)) || !ReadyCell(zone, x, y, out var cell)) return false;
            var state = zone.TileState.Get(x, y);
            bool frostFloor = FlatPixelFrostVentCatalog.HasFloor(zone, x, y);
            if (state != null && !state.IsEmpty && !frostFloor) return false;
            Entity actual = null;
            int hearths = 0, thresholds = 0, plumes = 0;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (owner.BlueprintName == "SandstoneFloor")
                { if (actual != null || floors == null || !OrdinaryFloor(owner)) return false; actual = owner; }
                else if (allowStoneFloor && (!floorOnly || zone.ZoneID=="Overworld.4.6.0") && owner.BlueprintName == "StoneFloor")
                { if (actual != null || stoneFloors == null || !OrdinaryStoneFloor(owner)) return false; actual = owner; }
                else if (zone.ZoneID == inhabitedHearthZone && owner.BlueprintName == "HearthPatch")
                { if (!OrdinaryInhabitedHearth(owner) || ++hearths > 1 || thresholds != 0) return false; }
                else if (inhabitedSundewBacking && zone.ZoneID == inhabitedHearthZone && owner.BlueprintName == "PebbleSundewThreshold")
                { if (!OrdinaryInhabitedThreshold(owner) || ++thresholds > 1 || hearths != 0) return false; }
                else if (foundingPlumeBacking && zone.ZoneID == "Overworld.4.6.2" && owner.BlueprintName == "FoundingPlume")
                { if (!OrdinaryFoundingPlume(owner) || ++plumes > 1) return false; }
                // Felt and drifting vapor lie over the rock. Neither owns the
                // floor. Keep blocking other competing terrain as before.
                else if (owner.GetPart<PhysicsPart>() is { Solid:false }
                    && (owner.BlueprintName=="HushStripLaid" && owner.HasPart<HushStripPart>() && owner.HasPart<LaidDevicePart>()
                        || owner.BlueprintName=="SpringTrapLaid" && owner.HasPart<SpringTrapPart>())
                    || FlatPixelFallbackCatalog.LooseCloud(owner)) continue;
                else if (!(frostFloor && FlatPixelFrostVentCatalog.Eligible(owner)) && CompetingGround(owner)) return false;
            }
            if (actual == null || plumes != 0 && actual.BlueprintName != "StoneFloor") return false;
            floor = actual; tile = (actual.BlueprintName == "StoneFloor" ? stoneFloors : floors)[VariantAt(x, y)]; return true;
        }
        public bool TryResolveForeground(Zone zone, int x, int y, Entity owner, out Tile tile)
        {
            tile = null;
            if (floorOnly || sandstoneOnly && owner?.BlueprintName != "SandstoneWall" || structuralOnly && owner?.BlueprintName != "SandstoneWall" && owner?.BlueprintName != "Stalagmite" && owner?.BlueprintName != "Rubble"
                || !ReadyCell(zone, x, y, out var cell) || !Selected(zone, x, y, owner)
                || !Placed(zone, cell, owner) || !OrdinaryForeground(owner)) return false;
            Tile[] group;
            switch (owner.BlueprintName)
            {
                case "SandstoneWall": group = walls; break;
                case "Rubble": group = rubble; break;
                case "Stalagmite": group = stalagmite; break;
                case "StairsDown": group = down; break;
                case "StairsUp": group = up; break;
                default: return false;
            }
            if (group == null) return false;
            tile = group[owner.BlueprintName == "SandstoneWall" && VariantAt(x, y) != 0 ? 1 : 0];
            return true;
        }
        /// <summary>Only the authored Stillleaf descent casts this bounded shade.
        /// A real disclosed native wall needs exactly one empty native sandstone
        /// receiver. Ledges and ambient canvas never receive a wall shadow.</summary>
        internal bool CanReceiveStillleafWallShadow(Zone zone, int x, int y, Entity source)
        {
            if (source?.BlueprintName != "SandstoneWall" || !FlatPixelSiteAdmission.IsStillleafDescent(zone)
                || !TryResolveForeground(zone, x, y - 1, source, out _)
                || !TryResolveGround(zone, x, y, out _, out var floor)) return false;
            var sourceState = zone.TileState.Get(x, y - 1);
            var receiverState = zone.TileState.Get(x, y);
            if (sourceState != null && !sourceState.IsEmpty || receiverState != null && !receiverState.IsEmpty) return false;
            var cell = zone.GetCell(x, y);
            foreach (var owner in cell.Occupants)
                if (Placed(zone, cell, owner) && VisiblePhysicalOwner(owner) && !ReferenceEquals(owner, floor)) return false;
            return true;
        }
        /// <summary>Quiet visible-cell canvas, not a terrain owner or material.
        /// It cannot replace real ground, authored backgrounds or live hazards.
        /// Hidden/custodied occupants never alter this presentation decision.</summary>
        public bool TryResolveCellBackdrop(Zone zone, int x, int y, out Tile tile, out Color color)
        {
            tile = null; color = default;
            if (floorOnly || structuralOnly && !rockBackdropOnly || !ReadyCell(zone, x, y, out var cell) || selector.BackgroundTile == null) return false;
            var state = zone.TileState.Get(x, y);
            if (state != null && !state.IsEmpty) return false;
            int rocks = 0, hearths = 0, thresholds = 0;
            bool stalagmitePresent = false;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (zone.ZoneID == inhabitedHearthZone && owner.BlueprintName == "HearthPatch")
                {
                    if (!OrdinaryInhabitedHearth(owner) || ++hearths > 1 || thresholds != 0) return false;
                    continue;
                }
                if (inhabitedSundewBacking && zone.ZoneID == inhabitedHearthZone && owner.BlueprintName == "PebbleSundewThreshold")
                {
                    if (!OrdinaryInhabitedThreshold(owner) || ++thresholds > 1 || hearths != 0) return false;
                    continue;
                }
                if (rockBackdropOnly && (owner.BlueprintName == "Rubble" || owner.BlueprintName == "Stalagmite"))
                {
                    if (!OrdinaryForeground(owner) || (owner.BlueprintName == "Rubble" ? rubble : stalagmite) == null
                        || ++rocks > 1) return false;
                    stalagmitePresent = owner.BlueprintName == "Stalagmite";
                }
                // A missing/rejected floor resource is not permission to
                // conceal that owner's fallback with an ambient substitute.
                if (owner.BlueprintName == "SandstoneFloor" || CompetingGround(owner)
                    || !string.IsNullOrEmpty(Owned<RenderPart>(owner).BackgroundColor)
                    || owner.BlueprintName == "Rubble" && !OrdinaryForeground(owner)) return false;
            }
            if (hearths + thresholds == 1 ? stalagmitePresent : rockBackdropOnly && rocks != 1) return false;
            tile = selector.BackgroundTile;
            color = new Color32(128, 106, 76, 255); // Unmarked base of the borrowed sandstone floor.
            return true;
        }
        public bool TryGetSubjectSprite(Zone zone, Entity owner, int x, int y, out Sprite sprite)
        {
            sprite = null;
            if (!ReadyCell(zone, x, y, out var cell) || (!allowCoveredFloorReader && !Selected(zone, x, y, owner))) return false;
            if (TryResolveForeground(zone, x, y, owner, out var foreground))
            { sprite = foreground.sprite; return sprite != null; }
            // Passable Ginmere rubble retains its subject identity under an actor.
            // This does not change world selection or disclose another cell.
            if (structuralOnly && !sandstoneOnly && owner?.BlueprintName == "Rubble" && rubble != null
                && Placed(zone, cell, owner) && OrdinaryForeground(owner))
            { sprite = rubble[0].sprite; return sprite != null; }
            if (TryResolveGround(zone, x, y, out var ground, out var floor) && ReferenceEquals(floor, owner))
            { sprite = ground.sprite; return sprite != null; }
            return false;
        }
        bool ReadyCell(Zone zone, int x, int y, out Cell cell)
        {
            cell = null;
            if (disposed || selector == null || !admits(zone)) return false;
            cell = zone.GetCell(x, y);
            return cell != null && cell.ParentZone == zone && cell.X == x && cell.Y == y && cell.Explored && cell.IsVisible;
        }
        bool Selected(Zone zone, int x, int y, Entity owner)
            => owner != null && selector.TryResolve(zone, x, y, out var picked)
                && !picked.Remembered && ReferenceEquals(picked.Owner, owner);
        internal static bool OrdinaryFloor(Entity owner)
        {
            if (!PlainOwner(owner) || ForeignMeaning(owner) || !Terrain(owner) || !NoMaterialState(owner)) return false;
            var render = Owned<RenderPart>(owner);
            return Render(render, ".", "&W", 0) && render.GlyphVariants == "...,.'`"
                && string.IsNullOrEmpty(render.BackgroundColor);
        }
        static bool OrdinaryStoneFloor(Entity owner)
        {
            if (!PlainOwner(owner) || ForeignMeaning(owner) || !Terrain(owner) || !NoMaterialState(owner)) return false;
            var render = Owned<RenderPart>(owner);
            return Render(render, ".", "&y", 0) && render.GlyphVariants == "...,.'`"
                && string.IsNullOrEmpty(render.BackgroundColor);
        }
        // This is only a backing exception. The original fungus glyph, light,
        // collision, description and political damage handler remain its own.
        // A local finite part set keeps shared ending/ground vetoes unchanged.
        static bool OrdinaryInhabitedHearth(Entity owner)
        {
            if (owner?.BlueprintName != "HearthPatch" || !PlainOwner(owner)
                || !owner.HasTag("Terrain") || !owner.HasTag("Vegetation") || !owner.HasTag("Solid")
                || !Owned<PhysicsPart>(owner).Solid || owner.HasTag("Wall") || owner.HasTag("UnderfootInteractable")
                || owner.HasTag("StairsUp") || owner.HasTag("StairsDown") || owner.HasTag("Restable")
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker")) return false;
            foreach (var part in owner.Parts)
            {
                var type = part.GetType();
                if (type != typeof(RenderPart) && type != typeof(PhysicsPart) && type != typeof(ExaminablePart)
                    && type != typeof(MaterialPart) && type != typeof(ThermalPart) && type != typeof(DestructiblePart)
                    && type != typeof(HearthPatchPart) && type != typeof(LightSourcePart)
                    && type != typeof(StackerPart) && type != typeof(SpatialFootprintPart) && type != typeof(StatusEffectsPart)) return false;
            }
            var render = Owned<RenderPart>(owner); var material = Owned<MaterialPart>(owner);
            var hp = Owned<DestructiblePart>(owner); var hearth = Owned<HearthPatchPart>(owner); var light = Owned<LightSourcePart>(owner);
            return Render(render, "*", "&G", 2) && string.IsNullOrEmpty(render.GlyphVariants)
                && string.IsNullOrEmpty(render.BackgroundColor) && string.IsNullOrEmpty(render.Tile)
                && string.IsNullOrEmpty(render.TileColor) && string.IsNullOrEmpty(render.DetailColor)
                && material != null && material.MaterialID == "Plant" && material.Combustibility == .1f
                && material.HasMaterialTag("Plant") && material.HasMaterialTag("Organic") && NeutralThermal(owner)
                && hp != null && !hp.Gone && !hp.Indestructible && hp.HP > 0 && hp.HP <= 40 && hp.MaxHP == 40
                && hp.Hardness == 0 && string.IsNullOrEmpty(hp.WreckageBlueprint)
                && hearth != null && hearth.WarRep == PlayerReputation.HATED_THRESHOLD
                && light != null && light.Radius == 4 && light.LightColor == "&G" && light.Intensity == .8f;
        }
        // Only an admitted inhabited chamber's disclosed greeting mat borrows its substrate.
        // The trigger remains a glyph; generic trigger and hazard vetoes stay intact.
        static bool OrdinaryInhabitedThreshold(Entity owner)
        {
            if (owner?.BlueprintName != "PebbleSundewThreshold") return false;
            foreach (var part in owner.Parts)
            {
                if (part == null) return false;
                var type = part.GetType();
                if (type != typeof(RenderPart) && type != typeof(PhysicsPart) && type != typeof(ExaminablePart)
                    && type != typeof(PebbleSundewThresholdPart) && type != typeof(StackerPart)
                    && type != typeof(SpatialFootprintPart) && type != typeof(StatusEffectsPart)) return false;
            }
            if (!PlainOwner(owner) || !owner.HasTag("Terrain") || !owner.HasTag("Vegetation") || owner.HasTag("Solid")
                || Owned<PhysicsPart>(owner).Solid || owner.HasTag("Wall") || owner.HasTag("UnderfootInteractable")
                || owner.HasTag("StairsUp") || owner.HasTag("StairsDown") || owner.HasTag("Restable")
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker")) return false;
            var render = Owned<RenderPart>(owner); var threshold = Owned<PebbleSundewThresholdPart>(owner);
            return Render(render, ":", "&g", 2) && string.IsNullOrEmpty(render.GlyphVariants)
                && string.IsNullOrEmpty(render.BackgroundColor) && string.IsNullOrEmpty(render.Tile)
                && string.IsNullOrEmpty(render.TileColor) && string.IsNullOrEmpty(render.DetailColor)
                && threshold != null && threshold.TriggerFaction == "CatacombFolk" && !threshold.ConsumeOnTrigger;
        }
        // The founding bed keeps its own glyph, light and rest action. Only its
        // real stone substrate is admitted; bare plumes never gain a canvas.
        static bool OrdinaryFoundingPlume(Entity owner)
        {
            if (owner?.BlueprintName != "FoundingPlume") return false;
            foreach (var part in owner.Parts)
            {
                if (part == null) return false;
                var type = part.GetType();
                if (type != typeof(RenderPart) && type != typeof(PhysicsPart) && type != typeof(ExaminablePart)
                    && type != typeof(MaterialPart) && type != typeof(ThermalPart) && type != typeof(DestructiblePart)
                    && type != typeof(HearthPatchPart) && type != typeof(LightSourcePart) && type != typeof(FoundingPlumePart)
                    && type != typeof(StackerPart) && type != typeof(SpatialFootprintPart) && type != typeof(StatusEffectsPart)) return false;
            }
            if (!PlainOwner(owner) || Owned<PhysicsPart>(owner).Solid || owner.Tags.Count != 5
                || !owner.HasTag("Terrain") || !owner.HasTag("Vegetation") || !owner.HasTag("UnderfootInteractable")
                || !owner.HasTag("Plant") || !owner.HasTag("Organic") || Owned<FoundingPlumePart>(owner) == null) return false;
            var render = Owned<RenderPart>(owner); var material = Owned<MaterialPart>(owner); var thermal = Owned<ThermalPart>(owner);
            var hp = Owned<DestructiblePart>(owner); var hearth = Owned<HearthPatchPart>(owner); var light = Owned<LightSourcePart>(owner);
            return Render(render, "*", "&W", 2) && render.VisualFacing == (EntityVisualFacing)0
                && string.IsNullOrEmpty(render.GlyphVariants) && string.IsNullOrEmpty(render.BackgroundColor)
                && string.IsNullOrEmpty(render.Tile) && string.IsNullOrEmpty(render.TileColor) && string.IsNullOrEmpty(render.DetailColor)
                && material != null && material.MaterialID == "Plant" && material.Combustibility == .1f
                && material.HasMaterialTag("Plant") && material.HasMaterialTag("Organic") && NeutralThermal(owner)
                && thermal.FreezeTemperature == 0 && thermal.FlameTemperature == 420
                && hp != null && !hp.Gone && !hp.Indestructible && hp.HP > 0 && hp.HP <= 40 && hp.MaxHP == 40
                && hp.Hardness == 0 && string.IsNullOrEmpty(hp.WreckageBlueprint)
                && hearth != null && hearth.WarRep == PlayerReputation.HATED_THRESHOLD
                && light != null && light.Enabled && light.Radius == 5 && light.LightColor == "&G" && light.Intensity == .8f;
        }
        static bool OrdinaryForeground(Entity owner)
        {
            if (!PlainOwner(owner) || ForeignMeaning(owner)) return false;
            var render = Owned<RenderPart>(owner);
            if (!string.IsNullOrEmpty(render.GlyphVariants)) return false;
            switch (owner.BlueprintName)
            {
                case "SandstoneWall":
                    return Render(render, "#", "&W", 0) && render.BackgroundColor == "^w"
                        && SolidObject(owner) && owner.HasTag("Wall") && Stone(owner)
                        && SurvivingWall(owner) && NeutralThermal(owner);
                case "Rubble":
                    return Render(render, ",", "&y", 0) && string.IsNullOrEmpty(render.BackgroundColor)
                        && Terrain(owner) && NoMaterialState(owner);
                case "Stalagmite":
                    return Render(render, "^", "&y", 1) && string.IsNullOrEmpty(render.BackgroundColor)
                        && SolidObject(owner) && !owner.HasTag("Wall") && NoMaterialState(owner);
                case "StairsDown":
                    return Render(render, ">", "&W", 0) && string.IsNullOrEmpty(render.BackgroundColor)
                        && Terrain(owner) && NoMaterialState(owner) && owner.HasTag("StairsDown")
                        && !owner.HasTag("StairsUp") && Owned<StairsDownPart>(owner) != null;
                case "StairsUp":
                    return Render(render, "<", "&W", 0) && string.IsNullOrEmpty(render.BackgroundColor)
                        && Terrain(owner) && NoMaterialState(owner) && owner.HasTag("StairsUp")
                        && !owner.HasTag("StairsDown") && Owned<StairsUpPart>(owner) != null;
                default: return false;
            }
        }
        static bool Render(RenderPart render, string glyph, string color, int layer)
            => render.RenderString == glyph && render.ColorString == color && render.RenderLayer == layer;
        static bool Terrain(Entity owner)
            => owner.HasTag("Terrain") && !owner.HasTag("Wall") && !owner.HasTag("Vegetation")
                && !owner.HasTag("Solid") && !Owned<PhysicsPart>(owner).Solid;
        static bool SolidObject(Entity owner)
            => !owner.HasTag("Terrain") && !owner.HasTag("Vegetation") && owner.HasTag("Solid") && Owned<PhysicsPart>(owner).Solid;
        static bool PlainOwner(Entity owner)
        {
            if (owner == null || owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")
                || owner.HasTag("Plantable") || owner.HasTag("Barren") || owner.HasPart<BrainPart>() || owner.HasPart("Body")
                || owner.GetStat("Hitpoints") != null || Owned<ExaminablePart>(owner) == null) return false;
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
            if (owner.HasPart<StatusEffectsPart>())
            { var effects = Owned<StatusEffectsPart>(owner); if (effects == null || effects.GetRenderColorOverride() != null) return false; }
            return true;
        }
        static bool ForeignMeaning(Entity owner)
            => owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || owner.HasPart<HarvestablePart>() || owner.HasPart<LiquidPoolPart>() || owner.HasPart<WellPart>()
                || owner.HasPart<RepairablePart>() || owner.HasPart<DoorPart>() || owner.HasPart<ContainerPart>()
                || owner.HasPart<ConversationPart>() || owner.HasPart<TraderPart>()
                || owner.HasPart<RootFacePart>() || owner.HasPart<SeventhPositionPart>()
                || owner.HasPart<HearthPatchPart>() || owner.HasPart<FoundingPlumePart>()
                || owner.HasPart("Restable") || owner.HasTag("Restable") || owner.HasPart<RegionalSignpostPart>()
                || owner.HasPart<CampfirePart>() || owner.HasPart<TorchLightPart>() || owner.HasPart<LightSourcePart>()
                || owner.HasPart<AlchemyStillPart>() || owner.HasPart<SoddenPreparationPart>() || owner.HasPart<TriggerOnStepPart>()
                || owner.BlueprintName != "StairsDown" && (owner.HasPart<StairsDownPart>() || owner.HasTag("StairsDown"))
                || owner.BlueprintName != "StairsUp" && (owner.HasPart<StairsUpPart>() || owner.HasTag("StairsUp"))
                || owner.HasPart<TileStateSourcePart>() || owner.HasPart<GasPoolPart>()
                || owner.HasPart<FiniteLiquidFilmPart>() || owner.HasPart<BurnOffGasPart>()
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker");
        static bool NoMaterialState(Entity owner)
            => !owner.HasPart<MaterialPart>() && !owner.HasPart<ThermalPart>() && !owner.HasPart<DestructiblePart>();
        static bool Stone(Entity owner)
        {
            var part = Owned<MaterialPart>(owner);
            return part != null && part.MaterialID == "Stone" && float.IsFinite(part.Combustibility) && part.Combustibility == 0f
                && part.HasMaterialTag("Stone") && part.HasMaterialTag("Mineral") && owner.HasTag("Stone") && owner.HasTag("Mineral");
        }
        static bool SurvivingWall(Entity owner)
        {
            var part = Owned<DestructiblePart>(owner);
            return part != null && !part.Gone && !part.Indestructible && part.HP > 0 && part.HP <= part.MaxHP
                && part.MaxHP == 30 && part.Hardness == 2 && part.WreckageBlueprint == "Rubble";
        }
        static bool NeutralThermal(Entity owner)
        {
            var part = Owned<ThermalPart>(owner);
            return part != null && float.IsFinite(part.Temperature) && float.IsFinite(part.FreezeTemperature)
                && float.IsFinite(part.FlameTemperature) && part.Temperature > part.FreezeTemperature && part.Temperature < part.FlameTemperature;
        }
        static bool CompetingGround(Entity owner)
            => owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || owner.HasPart<LiquidPoolPart>() || BloomSporeArt.BlocksGround(owner) || owner.HasPart<TileStateSourcePart>()
                || owner.HasPart<TriggerOnStepPart>() || owner.HasPart<FiniteLiquidFilmPart>()
                || owner.HasPart<RootFacePart>() || owner.HasPart<SeventhPositionPart>()
                || owner.HasPart<HearthPatchPart>() || owner.HasPart<FoundingPlumePart>()
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker")
                || owner.HasTag("Terrain") && !OrdinaryForeground(owner)
                    && !FlatPixelSharedStonePropsCatalog.IsNeutralFloorOverlay(owner);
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
        static T Owned<T>(Entity owner) where T : Part
        {
            T found = null;
            if (owner == null) return null;
            for (int i = 0; i < owner.Parts.Count; i++)
                if (owner.Parts[i] is T part)
                { if (found != null || part.ParentEntity != owner) return null; found = part; }
            return found;
        }
        static int VariantAt(int x, int y)
        {
            uint value = unchecked((uint)x * 0x9e3779b1u ^ (uint)y * 0x85ebca77u);
            value ^= value >> 16; value = unchecked(value * 0x7feb352du); value ^= value >> 15;
            return (value & 15u) < 12u ? 0 : 1 + (int)((value >> 4) % 3u);
        }
        static Tile[] Frames(Texture2D texture, int atlasCount, int height, int first, int count, string group)
        {
            if (texture == null || texture.width != atlasCount * Width || texture.height != height) return null;
            var tiles = new Tile[count];
            for (int i = 0; i < count; i++)
            {
                var sprite = Sprite.Create(texture, new Rect((first + i) * Width, 0, Width, height),
                    new Vector2(.5f, .5f), Width, 0, SpriteMeshType.FullRect);
                sprite.name = "Live16x24 Shallow Cave " + group + " " + i; sprite.hideFlags = HideFlags.HideAndDontSave;
                var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name;
                tile.hideFlags = HideFlags.HideAndDontSave; tile.sprite = sprite;
                tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None; tiles[i] = tile;
            }
            return tiles;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            DestroyFrames(walls); DestroyFrames(floors); DestroyFrames(stoneFloors); DestroyFrames(rubble);
            DestroyFrames(stalagmite); DestroyFrames(down); DestroyFrames(up);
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
