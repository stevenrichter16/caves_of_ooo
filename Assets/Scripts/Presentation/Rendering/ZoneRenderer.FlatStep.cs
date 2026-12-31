using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class ZoneRenderer
    {
        // Compare against the last canvas, not against the simulation's pre-step
        // visibility. Other systems can refresh visibility before LateUpdate.
        private Cell _walkOrigin;
        private UpperLevelLayout _walkLayout;
        private int _paintedDoorVersion;
        private bool _minedSalt;
        private readonly System.Collections.Generic.HashSet<int> _tintOnly = new System.Collections.Generic.HashSet<int>();

        private bool TrackedDoorChange(string source) =>
            (source == "Door.State" || source == "Door.LockState") &&
            _walkOrigin != null && _walkOrigin.ParentZone == CurrentZone;
        private WalkPaint[] _walkPaint;

        private readonly struct WalkPaint
        {
            private readonly bool visible, explored, dynamicTint;
            private readonly float brightness, groundWeight;
            private readonly Color tint;
            private readonly Entity owner;

            internal WalkPaint(Cell cell, LightMap light, bool flats=false)
            {
                int x = cell.X, y = cell.Y;
                visible = cell.IsVisible;
                explored = cell.Explored;
                var plain = flats && visible && explored ? FlatPixelBeatingMaterialsCatalog.LoneFloor(cell) : null;
                owner = plain ?? (visible && explored ? FlatPixelGreyboxCatalog.VisibleOwner(cell.ParentZone, cell) : null);
                dynamicTint = plain==null && NeedsRender(owner);
                brightness = light.GetBrightness(x, y);
                tint = light.GetTint(x, y);
                groundWeight = light.AuthoredGroundLightWeight(cell.ParentZone, x, y);
            }

            internal bool LightsNeighbors => dynamicTint && owner.HasPart<LightSourcePart>();

            internal bool UnlitBed(in WalkPaint previous, EnvironmentSpriteRenderer environment, Cell cell, int key) =>
                visible && explored && owner != null && !dynamicTint && !previous.dynamicTint &&
                groundWeight == 0 && previous.groundWeight == 0 && environment.RetainsBed(cell, owner, key);

            internal bool SameSurface(in WalkPaint other) =>
                visible == other.visible && explored == other.explored && owner == other.owner;

            // Repaint once after a flash expires, including when the handler
            // consumed the last frame as it submitted the previous tint.
            internal bool SameTint(in WalkPaint other) =>
                !dynamicTint && !other.dynamicTint && brightness == other.brightness &&
                tint.Equals(other.tint) && groundWeight == other.groundWeight;
        }

        // Only ordinary surface travel uses this path. Upper decks share the
        // ground visibility mask and use the existing column-based dirty pass.
        // Scene changes, layout edits and all other full requests still rebuild.
        private bool CanTrackFlatSteps() =>
            PlayerEntity != null && FlatPixelModeActive && _flatGraphCurrent && !Paused &&
            !HasVisibleAuthoredScene &&
            (OpenDesertStep() ||
             ((FlatPixelSoddenTravelCatalog.IsSupportedZone(CurrentZone) ||
               (FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(CurrentZone) &&
                !FlatPixelGrovelandsMaterialsCatalog.IsBelowSurface(CurrentZone))) &&
              PeatWorksRelief.Supports(CurrentZone)));

        private bool OpenDesertStep() =>
            BeatingCompositionPlan.IsWildernessZone(CurrentZone?.ZoneID) &&
            FlatPixelBeatingMaterialsCatalog.IsSupportedZone(CurrentZone);

        // HarvestablePart marks the original column after commit, including
        // any overflow there. The ordinary vein occupies one cell, casts no
        // light and neither blocks sight nor supports the working surface.
        // Keep the full pass for altered deposits, other biomes and old layouts.
        internal bool TracksSaltRemoval(Entity vein)
        {
            if (vein?.BlueprintName != "PaleSaltVein" || CurrentZone == null ||
                vein.SpatialZone != CurrentZone || !OpenDesertStep() ||
                CurrentZone.GetEntityCell(vein) is not { IsVisible: true, Explored: true } cell ||
                !cell.Objects.Contains(vein) || cell.BlocksSight() ||
                cell.Level == WalkLevel.Upper && !CurrentZone.WasSaltDeposit(cell.X, cell.Y) ||
                FlatPixelBeatingMaterialsCatalog.ForegroundFrame(vein, null, cell.X, cell.Y) < 0)
                return false;
            if (vein.Parts.Count != 4) return false;
            foreach (var part in vein.Parts)
            {
                var type = part.GetType();
                if (part.ParentEntity != vein || type != typeof(HarvestablePart) && type != typeof(RenderPart)
                    && type != typeof(PhysicsPart) && type != typeof(ExaminablePart)) return false;
            }
            return true;
        }

        private bool TryPrepareFlatStep()
        {
            if (_walkOrigin == null || _nativeGeometryFullDirty || _groundResetRequired ||
                _walkOrigin.ParentZone != CurrentZone || _walkLayout != CurrentZone.UpperLayout || !CanTrackFlatSteps()) return false;
            var next = CurrentZone.GetEntityCell(PlayerEntity);
            bool flats=OpenDesertStep();
            if (next == null || (!flats && next.Level != _walkOrigin.Level)) return false;
            bool doorsChanged = CurrentZone.DoorOcclusionVersion != _paintedDoorVersion;
            int lightStep = flats ? PeatWorksRelief.LightStep(WorldClock.CurrentTick) : 0;
            bool sky = flats && _envSpriteRenderer.DesertLightChanged(CurrentZone,lightStep);
            if (next == _walkOrigin)
            {
                // A paid harvest advances every lamp and render effect in
                // the scene even when the player stays on the same square.
                if (!doorsChanged && !sky && !(flats && _minedSalt)) return false;
            }
            else if (!_dirtyCells.Contains(EncodeCellKey(_walkOrigin.X, _walkOrigin.Y)) ||
                     !_dirtyCells.Contains(EncodeCellKey(next.X, next.Y))) return false;

            // The visible door can change glyph without changing owner, light
            // or sight at its own square. Several may turn in one NPC phase.
            if (doorsChanged)
            {
                var doors = CurrentZone.GetReadOnlyEntitiesWithPart<DoorPart>();
                if (doors.Count == 0) return false;
                for (int i = 0; i < doors.Count; i++)
                    foreach (var cell in CurrentZone.GetOccupiedCells(doors[i]))
                        _dirtyCells.Add(EncodeCellKey(cell.X, cell.Y));
            }

            _tintOnly.Clear();
            RefreshSightAndLight();
            if (sky) _envSpriteRenderer.SetDesertLight(lightStep);
            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
            {
                int key = EncodeCellKey(x, y);
                var cell = CurrentZone.GetCell(x, y);
                var current = new WalkPaint(cell, _lightMap, flats);
                ref readonly var prior = ref _walkPaint[key];
                if (!prior.SameSurface(current)) _dirtyCells.Add(key);
                else if ((!prior.SameTint(current) || sky && cell.IsVisible && cell.Explored) &&
                         !_dirtyCells.Contains(key))
                {
                    // An unchanged, untinted bed has no light-dependent pixels.
                    // Keep independently dirtied cells and shared deck columns.
                    if ((_walkLayout == null || CurrentZone.GetCell(x, y, WalkLevel.Upper) == null)
                        && current.UnlitBed(prior, _envSpriteRenderer, cell, key)
                        && (!sky || _envSpriteRenderer.RelightDesertBed(cell,key)))
                    {
                        _walkPaint[key] = current;
                        continue;
                    }
                    _dirtyCells.Add(key);
                    // A flickering lamp paints a 3x3 spill. Let the decoration
                    // pass update the outer slices along with the center.
                    if (!current.LightsNeighbors && !prior.LightsNeighbors) _tintOnly.Add(key);
                }
            }
            if (_walkLayout != null)
                foreach (var deck in CurrentZone.UpperCells)
                    if (deck.IsVisible && deck.Explored && NeedsRender(FlatPixelGreyboxCatalog.VisibleOwner(CurrentZone, deck)))
                        _dirtyCells.Add(EncodeCellKey(deck.X, deck.Y));
            // InvalidateFieldOpportunityPaint already tests each
            // disclosed print, rain shoot, scoured camp and brine rim.
            _walkOrigin = next;
            _paintedDoorVersion = CurrentZone.DoorOcclusionVersion;
            return true;
        }

        // These handlers can change the submitted color or advance a flash
        // despite unchanged geometry, ownership and light. Check only the
        // disclosed owner, without creating nine part indexes in every zone.
        private static bool NeedsRender(Entity owner)
        {
            if (owner == null) return false;
            foreach (var part in owner.Parts)
                if (part is DamageFlashPart { HasRenderFlash: true } or StatusEffectsPart { EffectCount: > 0 } or LightSourceFlickerPart or CampfirePart
                    or PlaceSiteObjectPart or OvenSitePart or LanternSitePart or WellSitePart
                    or CavesOfOoo.Storylets.QuestBeaconPart) return true;
            return false;
        }
    }
}
