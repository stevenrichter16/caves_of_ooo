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
        private WalkPaint[] _walkPaint;

        private readonly struct WalkPaint
        {
            private readonly bool visible, explored;
            private readonly float brightness, groundWeight;
            private readonly Color tint;
            private readonly Entity owner;

            internal WalkPaint(Cell cell, LightMap light)
            {
                int x = cell.X, y = cell.Y;
                visible = cell.IsVisible;
                explored = cell.Explored;
                owner = visible && explored ? FlatPixelGreyboxCatalog.VisibleOwner(cell.ParentZone, cell) : null;
                brightness = light.GetBrightness(x, y);
                tint = light.GetTint(x, y);
                groundWeight = light.AuthoredGroundLightWeight(cell.ParentZone, x, y);
            }

            internal bool Matches(in WalkPaint other) =>
                visible == other.visible && explored == other.explored && owner == other.owner && !NeedsRender(owner) &&
                brightness == other.brightness && tint.Equals(other.tint) && groundWeight == other.groundWeight;
        }

        // Only ordinary surface travel uses this path. Upper decks share the
        // ground visibility mask and use the existing column-based dirty pass.
        // Scene changes, layout edits and all other full requests still rebuild.
        private bool CanTrackFlatSteps() =>
            PlayerEntity != null && FlatPixelModeActive && _flatGraphCurrent && !Paused &&
            !HasVisibleAuthoredScene &&
            (FlatPixelSoddenTravelCatalog.IsSupportedZone(CurrentZone) ||
             (FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(CurrentZone) &&
              !FlatPixelGrovelandsMaterialsCatalog.IsBelowSurface(CurrentZone))) &&
            PeatWorksRelief.Supports(CurrentZone);

        private bool TryPrepareFlatStep()
        {
            if (_walkOrigin == null || _nativeGeometryFullDirty || _groundResetRequired ||
                _walkOrigin.ParentZone != CurrentZone || _walkLayout != CurrentZone.UpperLayout || !CanTrackFlatSteps()) return false;
            var next = CurrentZone.GetEntityCell(PlayerEntity);
            if (next == null || next == _walkOrigin || next.Level != _walkOrigin.Level ||
                !_dirtyCells.Contains(EncodeCellKey(_walkOrigin.X, _walkOrigin.Y)) ||
                !_dirtyCells.Contains(EncodeCellKey(next.X, next.Y))) return false;

            RefreshSightAndLight();
            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
            {
                int key = EncodeCellKey(x, y);
                var current = new WalkPaint(CurrentZone.GetCell(x, y), _lightMap);
                if (!_walkPaint[key].Matches(current)) _dirtyCells.Add(key);
            }
            if (_walkLayout != null)
                foreach (var deck in CurrentZone.UpperCells)
                    if (deck.IsVisible && deck.Explored && NeedsRender(FlatPixelGreyboxCatalog.VisibleOwner(CurrentZone, deck)))
                        _dirtyCells.Add(EncodeCellKey(deck.X, deck.Y));
            _walkOrigin = next;
            return true;
        }

        // These handlers can change the submitted color or advance a flash
        // despite unchanged geometry, ownership and light. Check only the
        // disclosed owner, without creating nine part indexes in every zone.
        private static bool NeedsRender(Entity owner)
        {
            if (owner == null) return false;
            foreach (var part in owner.Parts)
                if (part is DamageFlashPart or StatusEffectsPart or LightSourceFlickerPart or CampfirePart
                    or PlaceSiteObjectPart or OvenSitePart or LanternSitePart or WellSitePart
                    or CavesOfOoo.Storylets.QuestBeaconPart) return true;
            return false;
        }
    }
}
