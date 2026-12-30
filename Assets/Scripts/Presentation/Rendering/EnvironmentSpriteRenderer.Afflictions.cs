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
            public Tile Tile, Source;
            public Sprite Uninjured, CombatSprite;
            public string Sheet, Profile;
            public int StrikeRow;
            public Vector3 StrikeOffset;
            public FieldBehaviorArt.Watch Watch;
            public bool Mirrored, StrikeMirror, Dazed, WetWarden;
            public int Lids;
            public Matrix4x4 Base;
            public Matrix4x4 Last;
        }

        private readonly Dictionary<Vector3Int, StaticAfflictionBody> _staticAfflictionBodies = new();
        private WoundedPose _woundArt;
        private sealed class TileWalk
        {
            public Cell Cell;
            public StaticAfflictionBody Departure;
            public CellStride Stride;
            public float Started;
        }
        private readonly Dictionary<Entity, TileWalk> _tileWalks = new();
        private readonly List<Entity> _finishedWalks = new();
        private float _walkClock;
        private readonly Dictionary<Entity, KnockbackPose> _knockbacks = new();

        // Reuse the painted body and the interaction rim. A cell repaint
        // between frames must also sample the current flight, not the walk.
        internal void SetKnockback(Entity owner, KnockbackPose pose)
        {
            Cell cell = pose.Cell;
            if (cell != null) _knockbacks[owner] = pose;
            else
            {
                if (!_knockbacks.TryGetValue(owner, out var old)) return;
                cell = old.Cell;
                _knockbacks.Remove(owner);
            }
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            if (_flatGroundDecorationTilemap && _peatWorks != null &&
                _flatGroundDecorationTilemap.GetTile(pos) is Tile tile && _peatWorks.IsActorFooting(tile))
                ApplyFootingOffset(pos, tile, pose.Shadow);
            if (_overlayTilemap && _staticAfflictionBodies.TryGetValue(pos, out var body) &&
                body.Cell == cell && body.Owner == owner)
                AdvanceStaticAfflictionBody(pos, body, AfflictionPose.ClockStep);
        }

        private const int FootingCenter = 4;
        private readonly Tile[] _walkingFooting = new Tile[9];
        private Vector3Int _walkingFootingCell;

        // Match the 3x3 lamp artwork in PeatWorksRelief, with rows inverted
        // between the world and tilemap. A slice at a given neighbor uniquely
        // identifies the source cell, even when two pools overlap.
        private Vector3Int WalkingSliceCell(int slice) =>
            new(_walkingFootingCell.x + slice % 3 - 1, _walkingFootingCell.y + 1 - slice / 3, 0);

        internal void MoveWalkingFooting(int x, int y, Vector3 offset)
        {
            var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
            var layer = _flatGroundDecorationTilemap;
            var tile = layer ? layer.GetTile<Tile>(pos) : null;
            if (_walkingFooting[FootingCenter] &&
                (pos != _walkingFootingCell || tile != _walkingFooting[FootingCenter]))
                ReleaseWalkingFooting();
            if (!tile || _peatWorks == null) return;
            bool lit = _peatWorks.IsLitFooting(tile);
            if (!lit && !_peatWorks.IsActorFooting(tile)) return;
            _walkingFooting[FootingCenter] = tile;
            _walkingFootingCell = pos;
            offset.z = 0;
            ApplyFootingOffset(pos, tile, offset);
            if (!lit) return;

            // Translate only the currently painted spill. Never fill gaps
            // taken by a board, a reed, fog, or another lamp's nearer slice.
            for (int i = 0; i < _walkingFooting.Length; i++)
            {
                if (i == FootingCenter) continue;
                var cell = WalkingSliceCell(i);
                var spill = layer.GetTile<Tile>(cell);
                _walkingFooting[i] = _peatWorks.IsLampSlice(spill, i) ? spill : null;
                if (_walkingFooting[i]) ApplyFootingOffset(cell, spill, offset);
            }
        }

        internal void ReleaseWalkingFooting()
        {
            for (int i = 0; i < _walkingFooting.Length; i++)
            {
                var tile = _walkingFooting[i];
                _walkingFooting[i] = null;
                if (!tile || !_flatGroundDecorationTilemap) continue;
                var cell = WalkingSliceCell(i);
                if (_flatGroundDecorationTilemap.GetTile(cell) == tile)
                    ApplyFootingOffset(cell, tile, Vector3.zero);
            }
        }

        private void ApplyFootingOffset(Vector3Int pos, Tile tile, Vector3 offset)
        {
            var basis = Matrix4x4.Translate(offset) * tile.transform;
            if (_flatGroundDecorationTilemap.GetTransformMatrix(pos) != basis)
                _flatGroundDecorationTilemap.SetTransformMatrix(pos, basis);
        }

        // A number of residents and fauna have a single painted tile. Move the
        // existing tile and eyelids together without introducing a second body.
        internal void MoveTileActor(Entity owner, Zone zone, int x, int y, int toX, int toY, bool forced)
        {
            if (strikes.Count != 0) CancelStrike(owner);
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
            walk.Departure = painted.StrikeRow >= 0 ? painted : null;
            walk.Cell = cell;
            walk.Started = _walkClock;
        }
        internal void StartTileSlip(Entity owner, SlipTrail path)
        {
            if (!RenderingEnabled || !FlatPixelGreyboxEnabled || !_overlayTilemap
                || _knockbacks.ContainsKey(owner)) return;
            var start = path.Cells[0];
            var end = path.End;
            var pitch = _overlayTilemap.CellToLocal(new Vector3Int(1, 1, 0))
                - _overlayTilemap.CellToLocal(Vector3Int.zero);
            var offset = new Vector3((start.X-end.X)*pitch.x, (end.Y-start.Y)*pitch.y);
            if (!_tileWalks.TryGetValue(owner, out var walk)) _tileWalks[owner] = walk = new TileWalk();
            else if (walk.Cell == start) offset += walk.Stride.Offset(_walkClock - walk.Started);
            walk.Stride.StartSlip(path, CellStride.IsSmall(owner), pitch, offset);
            walk.Departure = null;
            walk.Cell = end;
            walk.Started = _walkClock;
        }

        private int _lastAfflictionStep = -1;
        private FlatBlinkAtlas stillBlink;
        private Tilemap lidLayer;
        private int lidHere;

        private void TrackStaticAfflictionBody(Cell cell, Entity owner, Vector3Int pos, Tile tile, Sprite uninjured)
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
                Source = tile,
                Uninjured = uninjured,
                CombatSprite = _struck.Owner == owner && _struck.Cell == cell ? _struck.CombatSprite : tile.sprite,
                Base = basis,
                Last = _overlayTilemap.GetTransformMatrix(pos),
            };
            body.Sheet = FieldBehaviorArt.Sheet(owner, tile.sprite);
            body.Profile = body.Sheet ?? WildlifeStrikeArt.Profile(owner, tile.sprite);
            body.StrikeRow = WildlifeStrikeArt.AttackRow(body.Profile, tile.sprite);
            body.Dazed = DazedAtRest(body);
            body.WetWarden = WetWardenAtRest(body);
            if (body.StrikeRow < 0 && strikes.Count != 0) CancelStrike(owner);
            if (body.StrikeRow >= 0)
                (strikeArt ??= new WildlifeStrikeArt()).Prepare(body.StrikeRow);
            if (body.Profile != null)
            {
                body.Watch = (fieldArt ??= new FieldBehaviorArt()).Observe(owner);
                // Start lazily, even on the first paint to encounter wildlife.
                fieldArt.BeginStep();
            }
            // The tucked wet wing or a real sip can leave and return within
            // Watch's repaint tolerance. Start the next idle from rest.
            else if (owner.BlueprintName == "Magpie" ||
                (owner.BlueprintName == "GroveLanternMoth" && tile is SeasonalStandTile { once: true }))
                fieldArt?.Interrupt(owner);
            body.Lids = lidHere;
            _staticAfflictionBodies[pos] = body;
            // Full or incremental paint may replace a previously deformed tile.
            AdvanceStaticAfflictionBody(pos, body, AfflictionPose.ClockStep);
            if (body.Tile != tile) lidHere = -1;
        }

        // Use one clock for the painted body and the interaction rim, independent
        // of the order in which the two LateUpdate methods run.
        private void Update()
        {
            float delta = CellStride.FrameDelta;
            _walkClock = _tileWalks.Count == 0 ? 0 : _walkClock + delta;
            if (_bloomZone != null) AdvanceBloomSpores(delta);
        }

        internal Vector3 TileActorOffset(Entity owner, Cell cell, out Quaternion rotation, out Vector3 scale)
        {
            rotation = Quaternion.identity;
            scale = Vector3.one;
            if (_knockbacks.TryGetValue(owner, out var push) && push.Cell == cell)
            {
                rotation = push.Rotation;
                scale = push.Scale;
                return push.Centre;
            }
            if (!_tileWalks.TryGetValue(owner, out var walk) || walk.Cell != cell)
            {
                // The interaction outline borrows the same posed sprite and offset.
                if (strikes.Count == 0 && !FlatThreatCueLayer.HasPoses || cell.Level != WalkLevel.Ground)
                    return Vector3.zero;
                var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
                return _staticAfflictionBodies.TryGetValue(pos, out var body) &&
                    body.Owner == owner && body.Cell == cell ? body.StrikeOffset : Vector3.zero;
            }
            Vector3 offset = walk.Stride.Offset(_walkClock - walk.Started);
            rotation = walk.Stride.Rotation;
            scale = walk.Stride.Scale;
            offset.y += walk.Stride.Lift / 16f;
            // Tiles are centred, so shift the pivot to the same foot line
            // used by actor sprites and keep their interaction rims aligned.
            Vector3 half = Vector3.up * .75f;
            return CellStride.Snap(offset) + rotation * (half * scale.y) - half;
        }

        // ZoneRenderer may refresh interaction rims before this LateUpdate.
        // Whichever runs first submits the same body pass. Charge reaction
        // time and finish strides only once per display frame.
        private int _bodyFrame = -1;
        private void LateUpdate() => SubmitBodyFrame();

        internal void PrepareNearbyBodies(Zone zone)
        {
            if (zone == foliageZone && enabled && RenderingEnabled && FlatPixelGreyboxEnabled)
                SubmitBodyFrame();
        }

        private void SubmitBodyFrame()
        {
            int frame = Time.frameCount;
            if (_bodyFrame == frame) return;
            _bodyFrame = frame;
            int step = AfflictionPose.ClockStep;
            if (AdvanceWildlife(CellStride.FrameDelta)) _lastAfflictionStep = -1;
            if (frame == FlatThreatCueLayer.FlightFrame) _lastAfflictionStep = -1;
            if (strikes.Count != 0 && AdvanceStrikes(Time.unscaledTimeAsDouble)) _lastAfflictionStep = -1;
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
            fieldArt?.BeginStep();
            try
            {
                foreach (var pair in _staticAfflictionBodies)
                    AdvanceStaticAfflictionBody(pair.Key, pair.Value, step);
            }
            finally { fieldArt?.FinishStep(); }
        }

        static bool DazedAtRest(StaticAfflictionBody body) =>
            body.StrikeRow is >= WildlifeStrikeArt.Magpie and <= WildlifeStrikeArt.Gecko &&
            body.Owner.HasEffect<StunnedEffect>();

        static bool WetWardenAtRest(StaticAfflictionBody body) =>
            body.StrikeRow == WildlifeStrikeArt.Warden && body.Owner.HasEffect<WetEffect>();

        private void AdvanceStaticAfflictionBody(Vector3Int pos, StaticAfflictionBody body, int step)
        {
            BodyAffliction active = AfflictionPose.ForLivingActor(body.Owner);
            bool pushed = _knockbacks.TryGetValue(body.Owner, out var push) && push.Cell == body.Cell;
            bool walking = _tileWalks.TryGetValue(body.Owner, out var walk) && walk.Cell == body.Cell;
            bool moving = walking || pushed;
            bool contact = _struck.Cell == body.Cell && _struck.Owner == body.Owner;
            float gait = walking && walk.Stride.Active ? (_walkClock - walk.Started) / walk.Stride.Duration : -1;
            var direction = body.Owner.GetPart<RenderPart>()?.VisualFacing ?? EntityVisualFacing.South;
            int airSide = 0;
            int wing = body.StrikeRow == 0 && !moving && !contact
                ? FlatThreatCueLayer.Wing(body.Owner, body.Cell, out airSide) : -1;
            if (wing >= 0 && airSide != 0)
                direction = airSide < 0 ? EntityVisualFacing.West : EntityVisualFacing.East;
            bool mirrored = contact ? _struck.Mirrored :
                body.Watch != null && body.Watch.Face(body.Profile, direction);
            if (mirrored != body.Mirrored)
            {
                // Mirror about the cell centre. Leave the authored pivot and
                // any archway height in place, then apply movement in world space.
                body.Mirrored = mirrored;
                body.Base.SetColumn(0, -body.Base.GetColumn(0));
            }
            bool west = body.Watch is { HasProfile: true } ? body.Watch.West : direction == EntityVisualFacing.West;
            var wound = pushed || contact ? WoundedPose.Posture.None :
                WoundedPose.Select(body.Owner, step, gait, west != mirrored);
            Matrix4x4 threat = Matrix4x4.identity;
            bool acting = !moving && !contact && FlatThreatCueLayer.HasPoses &&
                FlatThreatCueLayer.TryPose(body.Owner, body.Cell, out threat);
            if (!moving && !contact && Filaments?.Reacting == true &&
                Filaments.Recoil(body.Owner, body.Cell, out var jolt))
            {
                threat = jolt * threat;
                acting = true;
            }
            // Stun and wetness can expire without a move. Ask for the
            // regular Render cue once on change. Only stun blocks a strike.
            bool dazed = DazedAtRest(body);
            bool wetWarden = WetWardenAtRest(body);
            if ((body.Dazed != dazed || body.WetWarden != wetWarden) && PresentAt(body.Owner, body.Cell))
            {
                body.Dazed = dazed;
                body.WetWarden = wetWarden;
                ZoneRenderHooks.MarkCellDirty(body.Cell, "Wildlife status tint");
            }
            bool free = !moving && !contact && !acting && !body.Dazed && active == BodyAffliction.None &&
                wound == WoundedPose.Posture.None;
            body.StrikeOffset = Vector3.zero;
            body.StrikeMirror = false;
            Tile gesture = body.StrikeRow >= 0 && strikes.Count != 0 ?
                StrikeFrame(body, free, out body.StrikeOffset) : null;
            if (wing >= 0 && acting)
            {
                // The wing already contains the talons. Carry one translation
                // into both the tile and its rim, including a missed dive.
                body.StrikeOffset = threat.GetColumn(3);
                threat.m03 = threat.m13 = 0;
                if (active == BodyAffliction.None && wound == WoundedPose.Posture.None &&
                    LimbSilhouette.Missing(body.Owner) == 0)
                    gesture = strikeArt.Frame(WildlifeStrikeArt.Flight, wing);
            }
            if (!gesture && free) gesture = WildlifeFrame(body.Owner, body.Source.sprite, body.Mirrored);
            if (body.Sheet != null)
            {
                var idle = IdleBehavior(body, step, free && !gesture);
                if (idle) gesture = idle;
            }
            if (!moving && !acting && !gesture && active == BodyAffliction.None && body.Last == body.Base &&
                wound == WoundedPose.Posture.None && body.Tile == body.Source) return;
            if (_overlayTilemap.GetTile(pos) != body.Tile) return;
            var zone = body.Cell.ParentZone;
            if (!body.Cell.IsVisible || !body.Cell.Explored || body.Owner.SpatialZone != zone
                || !ReferenceEquals(zone.GetEntityCell(body.Owner), body.Cell)
                || !ReferenceEquals(FlatPixelGreyboxCatalog.VisibleOwner(zone, body.Cell), body.Owner))
            {
                active = BodyAffliction.None;
                moving = false;
                acting = false;
                body.StrikeOffset = Vector3.zero;
                body.StrikeMirror = false;
            }
            else if (!contact)
            {
                // The atlas frame stays immutable. A melee hit can borrow the
                // visible wounded frame, and healing restores the same tile.
                Tile picture = wound == WoundedPose.Posture.None ? gesture :
                    (_woundArt ??= new WoundedPose()).Frame(body.Source.sprite, wound);
                if (!picture) picture = body.Source;
                if (body.Tile != picture)
                {
                    PaintSurfaceLayer(_overlayTilemap, pos, picture, _overlayTilemap.GetColor(pos));
                    // A tile swap may restore the base matrix. A skipped
                    // recovery must not leave a lid at the attack offset.
                    body.Last = _overlayTilemap.GetTransformMatrix(pos);
                    // A stationary eyelid must never float over a lowered head.
                    if (body.Lids >= 0 && (picture == body.Source || body.Tile == body.Source))
                        StationaryLids(pos, picture == body.Source ? body.Lids : -1);
                    // Wildlife drawings include padding for motion outside the cell.
                    // Only those gestures need the underlying silhouette at contact.
                    body.CombatSprite = gesture ? body.Source.sprite : picture.sprite;
                    body.Tile = picture;
                }
            }
            Matrix4x4 next = AfflictionPose.Sample(active, step).Matrix * body.Base;
            // A bite can face the other way without turning an existing
            // standing pose, idle, or subsequent reaction to being hit.
            if (body.StrikeMirror) next.SetColumn(0, -next.GetColumn(0));
            if (body.StrikeOffset != Vector3.zero) next = Matrix4x4.Translate(body.StrikeOffset) * next;
            if (acting) next = threat * next;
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
