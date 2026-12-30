using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // The turn is already resolved. Keep only the pixels of this exact
        // disclosed tile until the strike catches up with the damage receipt.
        private struct StruckTile
        {
            public Entity Owner;
            public Cell Cell;
            public Tile Tile;
            public Sprite CombatSprite;
            public Color Before;
            public Matrix4x4 Basis;
            public Vector3Int Position;
            public Vector2 Kick;
            public bool Lethal, ContactPose, Mirrored;
            public float Flash, Fall;
        }

        private StruckTile _struck;
        private LimbSilhouette _injuredTiles;

        internal Sprite DisclosedBody(Entity owner, Cell cell, bool beforeInjury = false)
        {
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            return _staticAfflictionBodies.TryGetValue(pos, out var body) && body.Owner == owner &&
                body.Cell == cell && body.Tile ? (beforeInjury ? body.Uninjured : body.CombatSprite) : null;
        }

        // A rune can kill on entry, before the tilemap has painted the step.
        // Use only the same actor's disclosed sprite on the same floor.
        internal Sprite BodyBeforeStep(Entity owner, Cell cell)
        {
            if (!cell.IsVisible || !cell.Explored || cell.GetTopVisibleObject() != owner) return null;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var pos = new Vector3Int(cell.X + dx, Zone.Height - 1 - cell.Y + dy, 0);
                if (_staticAfflictionBodies.TryGetValue(pos, out var body) && body.Owner == owner &&
                    body.Cell.ParentZone == cell.ParentZone && body.Cell.Level == cell.Level &&
                    body.Cell.IsVisible && body.Cell.Explored && body.Tile) return body.Uninjured;
            }
            return null;
        }

        private Tile InjuredTile(Tile original, Entity owner, Cell cell)
        {
            // The hit pose must retain its intact source during windup.
            if (_struck.Cell == cell && _struck.Owner == owner) return _struck.Tile;
            var loss = LimbSilhouette.Missing(owner);
            if (loss == 0) return original;
            var cut = (_injuredTiles ??= new LimbSilhouette()).Cut(original.sprite, loss);
            if (!cut) return original;
            cut.transform = original.transform;
            cut.color = original.color;
            cut.flags = original.flags;
            return cut;
        }

        private MeleeTargetBody _meleeBody;
        internal MeleeTargetBody MeleeSurface => _struck.ContactPose ? _meleeBody : null;
        private TileBase _meleeShadow;
        private Vector3Int _meleeShadowCell;
        private Matrix4x4 _meleeShadowBase;

        // The courtyard bakes the actor's small shadow into a decoration
        // tile. It is separate from the sprite shadow used on ordinary ground.
        internal void MoveMeleeFooting(int x, int y, Vector3 offset)
        {
            var layer = _flatGroundDecorationTilemap;
            if (!layer || _peatWorks == null) return;
            var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
            var tile = layer.GetTile(pos);
            if (_meleeShadow && (tile != _meleeShadow || pos != _meleeShadowCell))
                ReleaseMeleeFooting();
            if (!_meleeShadow)
            {
                if (offset == Vector3.zero || !_peatWorks.IsActorFooting(tile)) return;
                _meleeShadow = tile;
                _meleeShadowCell = pos;
                _meleeShadowBase = layer.GetTransformMatrix(pos);
            }
            var shifted = Matrix4x4.Translate(offset) * _meleeShadowBase;
            if (layer.GetTransformMatrix(pos) != shifted) layer.SetTransformMatrix(pos, shifted);
        }

        internal void ReleaseMeleeFooting()
        {
            if (_meleeShadow && _flatGroundDecorationTilemap &&
                _flatGroundDecorationTilemap.GetTile(_meleeShadowCell) == _meleeShadow)
                _flatGroundDecorationTilemap.SetTransformMatrix(_meleeShadowCell, _meleeShadowBase);
            _meleeShadow = null;
        }

        // Called only after the real damage receipt has claimed a visible body.
        // Both blade burial and the struck body use this same pixel and cell origin.
        internal bool TryMeleeEntry(Entity target, Cell cell, Vector2 direction, bool overhead, out Vector2 entry)
        {
            entry = default;
            if (cell == null || cell != _struck.Cell || target != _struck.Owner ||
                !cell.IsVisible || !cell.Explored || !PrepareMeleeTargetBody(direction, overhead)) return false;
            entry = _meleeBody.Entry;
            return true;
        }

        private bool PrepareMeleeTargetBody(Vector2 direction, bool overhead)
        {
            _meleeBody ??= new MeleeTargetBody();
            return _meleeBody.Prepare(_struck.CombatSprite, direction, _struck.Mirrored, overhead);
        }

        internal void HoldMeleeHit(Entity target, Cell cell, bool lethal)
        {
            if (!_overlayTilemap || cell.Level == WalkLevel.Upper || !cell.IsVisible || !cell.Explored) return;
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            if (!_staticAfflictionBodies.TryGetValue(pos, out var body) || body.Cell != cell ||
                body.Owner != target || !body.Tile || _overlayTilemap.GetTile(pos) != body.Tile) return;
            // The held drawing can replace the tracked body before the next
            // idle sample. Keep its pixels but retire the interrupted gesture.
            body.Watch?.Break();
            CancelStrike(target);
            target.GetPart<DamageFlashPart>()?.ConsumeRenderFlash();
            if (_struck.Owner == target && _struck.Cell == cell)
            {
                _struck.Lethal |= lethal;
                return;
            }
            // Do not let a counterhit capture a transient, facing-specific
            // bite at the resting pivot. Return the source to the same cell
            // before recording the held pose for contact and release.
            if (body.StrikeRow >= WildlifeStrikeArt.Hound && strikeArt.IsContact(body.Tile))
            {
                PaintSurfaceLayer(_overlayTilemap, pos, body.Source, _overlayTilemap.GetColor(pos));
                _overlayTilemap.SetTransformMatrix(pos, body.Base);
                body.Tile = body.Source;
                body.Last = body.Base;
                body.StrikeOffset = Vector3.zero;
                body.StrikeMirror = false;
            }
            _struck = new StruckTile {
                Owner = target, Cell = cell, Position = pos, Tile = body.Tile, Lethal = lethal,
                CombatSprite = body.CombatSprite, Before = _overlayTilemap.GetColor(pos),
                Basis = body.Base, Mirrored = body.Mirrored
            };
        }

        private bool CanHoldMeleeTile(Entity visible)
        {
            var c = _struck.Cell;
            if (!_overlayTilemap || !_struck.Tile || c == null || !c.IsVisible || !c.Explored) return false;
            if (visible == _struck.Owner) return true;
            return _struck.Lethal && _struck.Owner.SpatialZone == null &&
                (visible == null || !visible.HasTag("Creature") && !visible.HasTag("Player"));
        }

        internal void AdvanceMeleeHit(Vector2 kick, float u, float contact, MeleeImpact impact = default, bool finalStroke = true)
        {
            if (_struck.Cell == null) return;
            float collapse = impact.Active ? impact.Clear + .08f : contact + .185f;
            var cell = _struck.Cell;
            if ((_struck.Lethal && finalStroke && u >= collapse) ||
                !CanHoldMeleeTile(FlatPixelGreyboxCatalog.VisibleOwner(cell.ParentZone, cell)))
            {
                ReleaseMeleeHit();
                return;
            }
            _struck.Kick = kick;
            _struck.Flash = impact.Active ? impact.Flash : u < contact ? 0 : Mathf.Clamp01(1 - (u - contact) * 5);
            _struck.Fall = _struck.Lethal && finalStroke ? Mathf.InverseLerp(impact.Active ? impact.Clear : contact, collapse, u) : 0;
            _struck.ContactPose = impact.Active && u >= contact && PrepareMeleeTargetBody(impact.Direction, impact.HeadStrike);
            if (_struck.ContactPose) _meleeBody.Bend(impact, _struck.Fall);
            ApplyMeleeTile();
        }

        private void ApplyMeleeTile()
        {
            var pos = _struck.Position;
            var submitted = _overlayTilemap.GetTile(pos);
            if (submitted != _struck.Tile && (_meleeBody == null || submitted != _meleeBody.Tile)) return;
            if (_struck.ContactPose)
            {
                var ink = Color.Lerp(_struck.Before, new Color(1f, .32f, .22f), _struck.Flash);
                if (submitted != _meleeBody.Tile)
                    PaintSurfaceLayer(_overlayTilemap, pos, _meleeBody.Tile, ink);
                else if (_overlayTilemap.GetColor(pos) != ink) _overlayTilemap.SetColor(pos, ink);
                if (_overlayTilemap.GetTransformMatrix(pos) != _struck.Basis)
                    _overlayTilemap.SetTransformMatrix(pos, _struck.Basis);
                return;
            }
            if (submitted != _struck.Tile)
                PaintSurfaceLayer(_overlayTilemap, pos, _struck.Tile, _struck.Before);
            // Displace only the actor. Its grounding ring and the tile under
            // its feet belong to separate layers.
            var shift = Matrix4x4.Translate((Vector3)_struck.Kick / 16f);
            // Give at the shoulders around a low pivot, then settle back on the feet.
            float give = Mathf.Abs(_struck.Kick.x) / 2f;
            shift.m01 = _struck.Kick.x * .056f;
            shift.m11 = 1f - give * .08f - _struck.Fall * .38f;
            shift.m13 -= _struck.Fall * .23f;
            var tint = Color.Lerp(_struck.Before, new Color(1,.27f,.15f), _struck.Flash);
            if (_overlayTilemap.GetColor(pos) != tint) _overlayTilemap.SetColor(pos,tint);
            if (_overlayTilemap.GetTransformMatrix(pos) != shift * _struck.Basis)
                _overlayTilemap.SetTransformMatrix(pos,shift * _struck.Basis);
        }

        internal void ReleaseMeleeHit()
        {
            var old = _struck;
            _struck = default;
            if (old.Cell == null) return;
            if (_overlayTilemap && _meleeBody != null && _overlayTilemap.GetTile(old.Position) == _meleeBody.Tile)
            {
                if (old.Tile && old.Cell.IsVisible && old.Cell.Explored &&
                    FlatPixelGreyboxCatalog.VisibleOwner(old.Cell.ParentZone, old.Cell) == old.Owner)
                    PaintSurfaceLayer(_overlayTilemap, old.Position, old.Tile, old.Before);
                else _overlayTilemap.SetTile(old.Position, null);
            }
            if (_overlayTilemap && old.Tile && _overlayTilemap.GetTile(old.Position) == old.Tile)
            {
                _overlayTilemap.SetTransformMatrix(old.Position,old.Basis);
                _overlayTilemap.SetColor(old.Position,old.Before);
            }
            ZoneRenderHooks.MarkCellDirty(old.Cell.X,old.Cell.Y,"melee recovery");
        }
    }
}
