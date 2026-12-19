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
            Matrix4x4 basis = _overlayTilemap.GetTransformMatrix(pos);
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
                Last = basis,
            };
            _staticAfflictionBodies[pos] = body;
            // Full or incremental paint may replace a previously deformed tile.
            AdvanceStaticAfflictionBody(pos, body, AfflictionPose.ClockStep);
        }

        private void LateUpdate() => AdvanceStaticAfflictions(AfflictionPose.ClockStep);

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
            if (active == BodyAffliction.None && body.Last == body.Base) return;
            if (_overlayTilemap.GetTile(pos) != body.Tile) return;
            var zone = body.Cell.ParentZone;
            if (!body.Cell.IsVisible || !body.Cell.Explored || body.Owner.SpatialZone != zone
                || !ReferenceEquals(zone.GetEntityCell(body.Owner), body.Cell)
                || !ReferenceEquals(FlatPixelGreyboxCatalog.VisibleOwner(zone, body.Cell), body.Owner))
                active = BodyAffliction.None;

            Matrix4x4 next = AfflictionPose.Sample(active, step).Matrix * body.Base;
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
