using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        private sealed class StaticAfflictionBody
        {
            public Cell Cell;
            public Entity Owner;
            public Tile Tile;
            public Matrix4x4 Base;
            public Matrix4x4 Last;
        }

        private readonly Dictionary<Vector3Int, StaticAfflictionBody> _staticAfflictionBodies = new();
        private sealed class TileWalk
        {
            public Cell Cell;
            public CellStride Stride;
            public float Started;
        }
        private readonly Dictionary<Entity, TileWalk> _tileWalks = new();
        private readonly List<Entity> _finishedWalks = new();
        private float _walkClock;

        // A number of residents and fauna have a single painted tile. Move the
        // existing tile and eyelids together without introducing a second body.
        internal void MoveTileActor(Entity owner, Zone zone, int x, int y, int toX, int toY, bool forced)
        {
            Vector3Int old = new(x, Zone.Height - 1 - y, 0);
            Cell cell = zone.GetEntityCell(owner);
            if (!RenderingEnabled || !FlatPixelGreyboxEnabled || forced || cell == null
                || Mathf.Abs(x - toX) > 1 || Mathf.Abs(y - toY) > 1
                || !_staticAfflictionBodies.TryGetValue(old, out var painted) || painted.Owner != owner
                || painted.Cell.ParentZone != zone || !painted.Cell.IsVisible || !painted.Cell.Explored
                || !cell.IsVisible || !cell.Explored || cell.Level != painted.Cell.Level
                || owner.HasTag("Corpse") || owner.HasTag("Item") || owner.HasPart<SpatialFootprintPart>())
            {
                _tileWalks.Remove(owner);
                return;
            }
            Vector3Int next = new(toX, Zone.Height - 1 - toY, 0);
            Vector3 step = _overlayTilemap.CellToLocal(next) - _overlayTilemap.CellToLocal(old);
            if (!_tileWalks.TryGetValue(owner, out var walk)) _tileWalks[owner] = walk = new TileWalk();
            float age = _walkClock - walk.Started;
            var offset = walk.Stride.Offset(age);
            walk.Stride.Start(CellStride.IsSmall(owner), step, offset - step, age);
            walk.Cell = cell;
            walk.Started = _walkClock;
        }
        private int _lastAfflictionStep = -1;
        private FlatBlinkAtlas stillBlink;
        private Tilemap lidLayer;
        private int lidHere;

        private void TrackStaticAfflictionBody(Cell cell, Entity owner, Vector3Int pos, Tile tile)
        {
            if (owner == null || (!owner.HasTag("Player") && !owner.HasTag("Creature")
                && owner.GetPart<BrainPart>() == null)) return;

            if (cell.IsVisible && cell.Explored && !owner.HasTag("Corpse") && !owner.HasTag("Item")
                && (owner.GetStat("Hitpoints")==null || owner.GetStatValue("Hitpoints")>0))
            {
                stillBlink??=new FlatBlinkAtlas(false);
                lidHere=stillBlink.Identify(tile.sprite);
            }
            // A reused surface tile may still have a previous walking offset.
            Matrix4x4 basis = tile.transform;
            int offset=ArchwayArt.FootHeight(cell);
            if(offset>0 && cell.Level==WalkLevel.Ground && !owner.HasTag("Corpse"))
            {
                // Derive from the authored matrix, never the previous paint.
                var planted=Matrix4x4.Translate(Vector3.up*(offset/16f))*tile.transform;
                if(basis!=planted)
                {
                    _overlayTilemap.SetTransformMatrix(pos,planted);
                    Perf.TilemapWrites++;
                }
                basis=planted;
            }
            var body = new StaticAfflictionBody
            {
                Cell = cell,
                Owner = owner,
                Tile = tile,
                Base = basis,
                Last = _overlayTilemap.GetTransformMatrix(pos),
            };
            _staticAfflictionBodies[pos] = body;
            // Full or incremental paint may replace a previously deformed tile.
            AdvanceStaticAfflictionBody(pos, body, AfflictionPose.ClockStep);
        }

        // Use one clock for the painted body and the interaction rim, independent
        // of the order in which the two LateUpdate methods run.
        private void Update() => _walkClock = _tileWalks.Count == 0 ? 0 : _walkClock + CellStride.FrameDelta;

        internal Vector3 TileActorOffset(Entity owner, Cell cell, out Quaternion rotation, out Vector3 scale)
        {
            rotation = Quaternion.identity;
            scale = Vector3.one;
            if (!_tileWalks.TryGetValue(owner, out var walk) || walk.Cell != cell) return Vector3.zero;
            Vector3 offset = walk.Stride.Offset(_walkClock - walk.Started);
            rotation = walk.Stride.Rotation;
            scale = walk.Stride.Scale;
            offset.y += walk.Stride.Lift / 16f;
            // Tiles are centred, so shift the pivot to the same foot line
            // used by actor sprites and keep their interaction rims aligned.
            Vector3 half = Vector3.up * .75f;
            return CellStride.Snap(offset) + rotation * (half * scale.y) - half;
        }

        private void LateUpdate()
        {
            int step = AfflictionPose.ClockStep;
            bool refreshAll = _lastAfflictionStep != step;
            AdvanceStaticAfflictions(step);
            if (_tileWalks.Count == 0) return;
            foreach (var pair in _tileWalks)
            {
                var cell = pair.Value.Cell;
                var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
                if (!RenderingEnabled || !FlatPixelGreyboxEnabled || !cell.IsVisible || !cell.Explored
                    || !_staticAfflictionBodies.TryGetValue(pos, out var body)
                    || body.Owner != pair.Key || body.Cell != cell)
                {
                    _finishedWalks.Add(pair.Key);
                    continue;
                }
                if (!refreshAll) AdvanceStaticAfflictionBody(pos, body, step);
                if (!pair.Value.Stride.Active || _walkClock - pair.Value.Started >= pair.Value.Stride.Duration)
                    _finishedWalks.Add(pair.Key);
            }
            foreach (var actor in _finishedWalks) _tileWalks.Remove(actor);
            _finishedWalks.Clear();
        }

        private void AdvanceStaticAfflictions(int step)
        {
            if (_lastAfflictionStep == step || !RenderingEnabled || !FlatPixelGreyboxEnabled) return;
            _lastAfflictionStep = step;
            foreach (var pair in _staticAfflictionBodies)
                AdvanceStaticAfflictionBody(pair.Key, pair.Value, step);
        }

        private void AdvanceStaticAfflictionBody(Vector3Int pos, StaticAfflictionBody body, int step)
        {
            BodyAffliction active = AfflictionPose.ForLivingActor(body.Owner);
            bool moving = _tileWalks.TryGetValue(body.Owner, out var walk) && walk.Cell == body.Cell;
            if (!moving && active == BodyAffliction.None && body.Last == body.Base) return;
            if (_overlayTilemap.GetTile(pos) != body.Tile) return;
            var zone = body.Cell.ParentZone;
            if (!body.Cell.IsVisible || !body.Cell.Explored || body.Owner.SpatialZone != zone
                || !ReferenceEquals(zone.GetEntityCell(body.Owner), body.Cell)
                || !ReferenceEquals(FlatPixelGreyboxCatalog.VisibleOwner(zone, body.Cell), body.Owner))
            {
                active = BodyAffliction.None;
                moving = false;
            }

            Matrix4x4 next = AfflictionPose.Sample(active, step).Matrix * body.Base;
            if (moving)
            {
                var posOffset = TileActorOffset(body.Owner, body.Cell, out var rotation, out var scale);
                next = Matrix4x4.TRS(posOffset, rotation, scale) * next;
            }
            if (next == body.Last) return;

            _overlayTilemap.SetTransformMatrix(pos, next);
            if (lidLayer && lidLayer.HasTile(pos))
            {
                lidLayer.SetTransformMatrix(pos,next);
                Perf.TilemapWrites++;
            }
            body.Last = next;
        }
    }
}
