using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class ZoneRenderer
    {
        internal bool DrawingFlats => FlatPixelModeActive && _envSpriteRenderer != null && _envSpriteRenderer.DrawingFlats;

        internal Color ApplyFlatLighting(Color color, int x, int y)
            => _lightMap == null ? color : _lightMap.ApplyToColor(color, x, y);

        internal Color ResolveFlatGroundColor(Color color, int x, int y, bool authoredGround, bool remembered)
        {
            if (QuillholdDeskLighting.IsWorkFloor(CurrentZone, x, y))
                return remembered ? color : ApplyFlatLighting(color, x, y);

            float weight = _lightMap?.AuthoredGroundLightWeight(CurrentZone, x, y) ?? 0;
            if (weight > 0 && authoredGround)
                return remembered ? color : Color.Lerp(color, ApplyFlatLighting(color, x, y), weight);
            return authoredGround ? color : ApplyFlatLighting(color, x, y);
        }

        internal static Color FixedLampTint(Zone zone, in FlatPixelGreyboxCell flat, Color color)
        {
            if (flat.NativeForeground && !flat.Remembered && flat.Owner?.GetPart<PlaceConditionLightPart>() is { } lamp
                && lamp.TryReadState(zone, out bool lit) && !lit)
                return new Color(color.r * .45f, color.g * .45f, color.b * .45f, color.a);
            return color;
        }

        // Runs before legacy CP437 lookup. The environment pass uses the same
        // validated owner and this exact Render-event result when claiming it.
        private void RenderFlatCellCore(int x, int y, Vector3Int position, Cell cell)
        {
            if (!_envSpriteRenderer.TryResolveFlatPresentation(this, CurrentZone, x, y, out var flat, out var pool))
            {
                _envSpriteRenderer.ClearFlatPaintReceipt(x, y);
                if (!_envSpriteRenderer.DefersMain(CurrentZone) &&
                    !_envSpriteRenderer.BlankOnWalk(CurrentZone,_tilemap,position)) _tilemap.SetTile(position, null);
                if (_tileStateTilemap && _tileStateTilemap.HasTile(position)) _tileStateTilemap.SetTile(position, null);
                if (_bgTilemap != null)
                {
                    bool unexplored = FlatPixelFallbackCatalog.IsCurrentGraph(CurrentZone)
                        && cell.ParentZone == CurrentZone && ReferenceEquals(CurrentZone.GetCell(x, y), cell) && !cell.Explored;
                    var backdrop = unexplored ? _envSpriteRenderer.FlatBackgroundTile : null;
                    _bgTilemap.SetTile(new TileChangeData(position, backdrop, UnexploredColor, Matrix4x4.identity), true);
                    _bgTilemap.SetTileFlags(position, TileFlags.None);
                }
                return;
            }

            // A visible basin represents only its own single layer. Other
            // coatings and charge still use the independent tile-state readout.
            bool bank = PeatWorksRelief.ShowsBankLiquid(CurrentZone, x, y, flat);
            PaintTileStateMarkWithAcid(x, y, position, cell,
                (flat.LocalGround && flat.GroundKind == FlatPixelGreyboxGround.Water) || (bank && flat.Owner.BlueprintName == "PeatBog"),
                flat.RepresentedBrine || (bank && flat.Owner.BlueprintName == "BrinePool"),
                flat.RepresentedMire, flat.RepresentedMucilage, flat.RepresentedAcid, pool);
            Color nativeColorCue = Color.white;
            var tint = !flat.Remembered && flat.Owner != null
                ? ResolveRenderColor(flat.Owner, flat.Owner.GetPart<RenderPart>(), x, y, out nativeColorCue, flat.PreserveAuthoredNativeColor,
                    flat.NativeForeground && flat.ForegroundTile is SeasonalStandTile)
                : ApplyFlatLighting(flat.ForegroundColor, x, y);
            var foreground = flat.NativeForeground ? (flat.PreserveRenderColorCue ? nativeColorCue : flat.ForegroundColor) : tint;
            var mainColor = FixedLampTint(CurrentZone, flat, foreground);
            _envSpriteRenderer.RecordFlatPaint(CurrentZone, x, y, flat, tint, nativeColorCue, mainColor, pool);
            if (!_envSpriteRenderer.DefersMain(CurrentZone) &&
                !_envSpriteRenderer.BlankOnWalk(CurrentZone,_tilemap,position))
            {
                _tilemap.SetTile(new TileChangeData(position, flat.ForegroundTile, mainColor, Matrix4x4.identity), true);
                _tilemap.SetTileFlags(position, TileFlags.None);
            }
            if (_bgTilemap != null)
            {
                var baseColor = ResolveFlatGroundColor(flat.GroundColor, x, y,
                    flat.LocalGround || flat.AmbientBackdrop, flat.Remembered);
                if (_envSpriteRenderer.RetainGround(CurrentZone,_bgTilemap,position,flat.GroundTile,baseColor))
                    return;
                _bgTilemap.SetTile(new TileChangeData(position, flat.GroundTile, baseColor, Matrix4x4.identity), true);
                _bgTilemap.SetTileFlags(position, TileFlags.None);
            }
        }

        // Both presentation modes dispatch one pooled event for the selected
        // visible owner. Catalogs, portraits and neighbor reclaims never do so.
        private Color ResolveRenderColor(Entity owner, RenderPart render, int x, int y)
            => ResolveRenderColor(owner, render, x, y, out _);

        private Color ResolveRenderColor(Entity owner, RenderPart render, int x, int y, out Color nativeColorCue,
            bool preserveAuthoredNativeColor = false, bool animatedBody = false)
        {
            if (!FieldOpportunityAppearance.TryGet(CurrentZone, owner, out _, out string colorString))
            {
                colorString = AsciiWorldRenderPolicy.GetColorOrFallback(render, out string issue);
                LogRenderIssueOnce(owner, issue);
            }
            Color authoredColor = QudColorParser.Parse(colorString);
            if (FlatPixelGrovelandsMaterialsCatalog.PlainGrassParts(owner) &&
                AsciiWorldRenderPolicy.IsValidColorString(colorString))
            {
                nativeColorCue = preserveAuthoredNativeColor ? authoredColor : Color.white;
                return ApplyFlatLighting(authoredColor, x, y);
            }
            bool explicitNativeCue = false;
            var renderEvent = GameEvent.New("Render");
            try
            {
                if (animatedBody) renderEvent.SetParameter("AnimatedBody", 1);
                renderEvent.SetParameter("Entity", (object)owner);
                renderEvent.SetParameter("RenderPart", (object)render);
                renderEvent.SetParameter("ColorString", colorString ?? "");
                renderEvent.SetParameter("DetailColor", render.DetailColor ?? "");
                owner.FireEvent(renderEvent);
                explicitNativeCue = renderEvent.GetIntParameter("NativeColorCue", 0) != 0;
                string eventColor = renderEvent.GetStringParameter("ColorString", colorString);
                colorString = AsciiWorldRenderPolicy.IsValidColorString(eventColor)
                    ? eventColor : AsciiWorldRenderPolicy.FallbackColorString;
            }
            finally { renderEvent.Release(); }
            Color eventColorValue = QudColorParser.Parse(colorString);
            // Native pixels already contain the species' palette. Only an
            // actual color change or explicit transient Render cue tints it.
            // A red species can flash red without changing its glyph color;
            // ordinary unmodified glyph colors must still leave pixels neutral.
            nativeColorCue = !preserveAuthoredNativeColor && !explicitNativeCue && eventColorValue == authoredColor ? Color.white : eventColorValue;
            return ApplyFlatLighting(eventColorValue, x, y);
        }
    }
}
