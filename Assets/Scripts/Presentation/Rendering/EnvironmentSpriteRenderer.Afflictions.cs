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
            public string Sheet;
            public FieldBehaviorArt.Watch Watch;
            public int Lids;
            public Matrix4x4 Base;
            public Matrix4x4 Last;
        }

        private readonly Dictionary<Vector3Int, StaticAfflictionBody> _staticAfflictionBodies = new();
        private WoundedPose _woundArt;
        private sealed class TileWalk
        {
            public Cell Cell;
            public CellStride Stride;
            public Vector3 Trace;
            public float Started;

            // A fast animal can take two steps in a turn. Reach the actual
            // corner before the second stride, even along a one-cell ledge.
            public Cell Origin, Via;
            public Vector3 First;
            public float Lead => Via!=null ? .083f : 0;
            public float Duration => Lead+Stride.Duration;
            public Vector3 Position(ref CellStride stride,float age)
            {
                if(Origin!=null && (!Origin.IsVisible || !Origin.Explored) ||
                    Via!=null && (!Via.IsVisible || !Via.Explored))
                {
                    stride=default;
                    return Vector3.zero;
                }
                float t=age-Lead;
                var foot=stride.Offset(Mathf.Max(0,t));
                if(t<0 && Via!=null)foot+=First*(1-Mathf.SmoothStep(0,1,age/Lead));
                return foot;
            }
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
            Vector3Int old = new(x, Zone.Height - 1 - y, 0);
            Cell cell = zone.GetEntityCell(owner);
            bool onShelf=zone==upperZone && upperArt?.Desert==true;
            bool desert=onShelf || zone==foliageZone && DrawingOpenFlats;
            Cell previous=null;
            if(_staticAfflictionBodies.TryGetValue(old,out var painted) && painted.Owner==owner)
                previous=painted.Cell;
            else if(onShelf && deckWalkers!=null && deckWalkers.TryGetValue(old,out var seen) && seen.Owner==owner)
                previous=seen.Cell;
            else if(desert && _tileWalks.TryGetValue(owner,out var recent) && recent.Origin!=null && recent.Via==null &&
                recent.Started==_walkClock && recent.Cell is { } from && from.X==x && from.Y==y)
                // A second action can commit before the first gets painted.
                // Continue only the same verified, visible chain.
                previous=from;
            if (!RenderingEnabled || !FlatPixelGreyboxEnabled || forced || cell == null
                || Mathf.Abs(x - toX) > 1 || Mathf.Abs(y - toY) > 1
                || previous==null || previous.ParentZone!=zone || !previous.IsVisible || !previous.Explored
                || !cell.IsVisible || !cell.Explored
                || cell.Level!=previous.Level && !(onShelf && zone.UpperLayout.TryStair(x,y,out var end) && end==(cell.X,cell.Y))
                || owner.HasTag("Corpse") || owner.HasTag("Item") || owner.HasPart<SpatialFootprintPart>())
            {
                _tileWalks.Remove(owner);
                return;
            }
            Vector3Int next = new(toX, Zone.Height - 1 - toY, 0);
            Vector3 step = _overlayTilemap.CellToLocal(next) - _overlayTilemap.CellToLocal(old);
            if(onShelf) step.y+=(ArchwayArt.FootHeight(cell)-ArchwayArt.FootHeight(previous))/16f;
            if (!_tileWalks.TryGetValue(owner, out var walk)) _tileWalks[owner] = walk = new TileWalk();
            float age = _walkClock - walk.Started;
            var offset=walk.Position(ref walk.Stride,age);
            bool pair=desert && age==0 && walk.Cell==previous && walk.Origin!=null &&
                walk.Via==null && walk.Stride.Active;
            if(!pair)walk.Origin=desert?previous:null;
            walk.Via=pair?previous:null;
            walk.First=pair?offset:default;
            walk.Stride.Start(CellStride.IsSmall(owner),step,(pair?Vector3.zero:offset)-step,age);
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
            else if (walk.Cell == start) offset += walk.Position(ref walk.Stride,_walkClock-walk.Started);
            walk.Origin=walk.Via=null;
            walk.Stride.StartSlip(path, CellStride.IsSmall(owner), pitch, offset);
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
            if (body.Sheet != null)
            {
                body.Watch = (fieldArt ??= new FieldBehaviorArt()).Observe(owner);
                // Start lazily, even on the first paint to encounter wildlife.
                fieldArt.BeginStep();
            }
            // A real sip fits inside Watch's 12-step tolerance for repaints.
            // Do not resume the interrupted idle halfway through its action.
            else if (owner.BlueprintName == "GroveLanternMoth" && tile is SeasonalStandTile { once: true })
                fieldArt?.Observe(owner).Break();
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
            if (!desertReady && DrawingOpenFlats) PrepareDesertStrikes();
        }

        // The alert sits above the head. Read the same interpolated foot
        // position without advancing the stride or copying its tilt.
        internal Vector3 AlertStride(Entity owner, Cell cell)
        {
            if (!_tileWalks.TryGetValue(owner, out var walk) || walk.Cell != cell) return Vector3.zero;
            var stride = walk.Stride;
            return CellStride.Snap(walk.Position(ref stride, _walkClock - walk.Started));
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
            if (!_tileWalks.TryGetValue(owner, out var walk) || walk.Cell != cell) return Vector3.zero;
            Vector3 offset=walk.Position(ref walk.Stride,_walkClock-walk.Started);
            walk.Trace=offset;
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
            int step = AfflictionPose.ClockStep;
            if (_bodyFrame == frame)
            {
                // Rain may have got here before the interaction rim. If a
                // tile was invalidated or resubmitted at an earlier step,
                // catch up its pose without charging movement a second time.
                if (_lastAfflictionStep < step) AdvanceStaticAfflictions(step);
                return;
            }
            _bodyFrame = frame;
            if (AdvanceWildlife(CellStride.FrameDelta)) _lastAfflictionStep = -1;
            if (desertStrikes.Count != 0 && AdvanceDesertStrikes(CellStride.FrameDelta)) _lastAfflictionStep = -1;
            bool refreshAll = _lastAfflictionStep != step;
            AdvanceStaticAfflictions(step);
            if (_tileWalks.Count == 0) return;
            foreach (var pair in _tileWalks)
            {
                var cell = pair.Value.Cell;
                var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
                if(cell.Level==WalkLevel.Upper && upperArt?.Desert==true)
                {
                    if(!AdvanceDeckWalker(pos,pair.Key,pair.Value))_finishedWalks.Add(pair.Key);
                    continue;
                }
                if (!RenderingEnabled || !FlatPixelGreyboxEnabled || !cell.IsVisible || !cell.Explored
                    || !_staticAfflictionBodies.TryGetValue(pos, out var body)
                    || body.Owner != pair.Key || body.Cell != cell)
                {
                    _finishedWalks.Add(pair.Key);
                    continue;
                }
                if (!refreshAll) AdvanceStaticAfflictionBody(pos, body, step);
                if (!pair.Value.Stride.Active || _walkClock - pair.Value.Started >= pair.Value.Duration)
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

        private void AdvanceStaticAfflictionBody(Vector3Int pos, StaticAfflictionBody body, int step)
        {
            BodyAffliction active = AfflictionPose.ForLivingActor(body.Owner);
            bool pushed = _knockbacks.TryGetValue(body.Owner, out var push) && push.Cell == body.Cell;
            bool walking = _tileWalks.TryGetValue(body.Owner, out var walk) && walk.Cell == body.Cell;
            bool moving = walking || pushed;
            bool contact = _struck.Cell == body.Cell && _struck.Owner == body.Owner;
            float gait = walking && walk.Stride.Active ? (_walkClock - walk.Started) / walk.Duration : -1;
            bool west = body.Owner.GetPart<RenderPart>()?.VisualFacing == EntityVisualFacing.West;
            var wound = pushed || contact ? WoundedPose.Posture.None :
                WoundedPose.Select(body.Owner, step, gait, west);
            Matrix4x4 threat = Matrix4x4.identity;
            bool acting = !moving && !contact && FlatThreatCueLayer.HasPoses &&
                FlatThreatCueLayer.TryPose(body.Owner, body.Cell, out threat);
            if (!moving && !contact && Filaments?.Reacting == true &&
                Filaments.Recoil(body.Owner, body.Cell, out var jolt))
            {
                threat = jolt * threat;
                acting = true;
            }
            bool able = !pushed && !contact && !acting && active == BodyAffliction.None &&
                wound == WoundedPose.Posture.None;
            bool free = able && !walking;
            Tile gesture = free ? WildlifeFrame(body.Owner, body.Source.sprite) : null;
            if (desertStrikes.Count != 0 && !gesture) gesture = DesertStrikeFrame(body, able, west);
            if (body.Watch != null)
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
                    // A stationary eyelid must never float over a lowered head.
                    if (body.Lids >= 0 && (picture == body.Source || body.Tile == body.Source))
                        StationaryLids(pos, picture == body.Source ? body.Lids : -1);
                    // Wildlife drawings include padding for motion outside the cell.
                    // Only those gestures need the underlying silhouette at contact.
                    body.CombatSprite = gesture ? body.Source.sprite : picture.sprite;
                    body.Tile = picture;
                    body.Last = _overlayTilemap.GetTransformMatrix(pos);
                }
            }
            Matrix4x4 next = AfflictionPose.Sample(active, step).Matrix * body.Base;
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
