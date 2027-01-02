using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private const float MinimumFlatPoseExposure = .06f;
        private const float FlatRecoveryDuration = .04f;
        private const float ReadoutBoundsEpsilon = .0001f;
        private bool _flatPixelMode;
        private FlatPixelActorMotionCatalog _flatMotionCatalog;
        private PeatWorksFigures _peatFigures;
        private OpenGarlandArt _garland;
        private readonly Dictionary<GroveVillage,FlatPixelGroveVillageCatalog.Bodies> villageBodies = new();
        private FlatPixelPatchbearerMotionCatalog _flatPatchbearerMotionCatalog;
        private Material _flatMaterial, _groveBodyMaterial;
        private bool _groveLit;
        private Material FlatBodyMaterial => _groveLit ? _groveBodyMaterial : _flatMaterial;

        // Only the body receives raking light. Keep contact shadows, lids,
        // tools and impact planes on their original unlit material.
        internal Material SetGroveBodyLight(bool active)
        {
            if (active && !_flatPixelMode) return null;
            if (active && !_groveBodyMaterial)
            {
                var shader = Resources.Load<Shader>("GroveBody");
                if (!shader) return null;
                _groveBodyMaterial = new Material(shader)
                    { name = "Grove actor light", hideFlags = HideFlags.HideAndDontSave };
            }
            if (_groveLit != active)
            {
                _groveLit = active;
                foreach (var view in _views.Values)
                    if (view.Flat) view.Body.sharedMaterial = FlatBodyMaterial;
            }
            return active ? _groveBodyMaterial : null;
        }

        private readonly HashSet<int> _flatRepaintCells = new HashSet<int>();
        private readonly List<Entity> _flatResumeOwners = new List<Entity>();

        // Borrow the displayed pose, including attack/hurt offsets. Never
        // construct a view or restart its animation for an interaction cue.
        internal SpriteRenderer NearbyBody(Zone zone,Entity owner)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled || _zone!=zone
                || !_views.TryGetValue(owner,out var view) || !view.Flat || view.Dying
                || !view.Body || !view.Body.enabled || !view.Body.gameObject.activeInHierarchy
                || view.Body.color.a<=0) return null;
            return view.Body;
        }

        // A stationary resident needs only its cell. While walking, a cue
        // must travel with the drawn body rather than jump to its destination.
        internal bool TryGetWalkingAnchor(Zone zone, Entity owner, out Vector3 feet)
        {
            feet=default;
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled
                || zone!=_zone || !_views.TryGetValue(owner,out var view)
                || !view.Flat || !view.IsMoving || !ValidFlatView(view)
                || !view.Body || !view.Body.enabled || !view.Body.gameObject.activeInHierarchy)
                return false;
            feet=view.RootTransform.position;
            return true;
        }

        // A front stair can lift the traveler almost two rows on the
        // first step. Keep the numbers above the visible hood during it.
        internal int StairReadoutOffset(Zone zone, Entity owner)
        {
            if (!TryGetWalkingAnchor(zone, owner, out var feet)) return 0;
            var view = _views[owner];
            return view.FaceStairs ? Mathf.RoundToInt(16 * (feet.y - view.MoveEnd.y)) : 0;
        }

        /// <summary>Read-only supplement to logical readout occupancy. An exact
        /// current native walking body can still cover a departed cell. Check
        /// actual visible bounds, including partial overlap, without admitting
        /// hidden actors, discovering new views, or changing their ownership.
        /// Edge contact alone does not occupy another cell.</summary>
        public bool HasDisclosedMovingBodyAt(Zone zone, int x, int y, Entity except)
        {
            if (this == null || !_initialized || !_flatPixelMode || !_presentationVisible || !enabled
                || !ReferenceEquals(zone, _zone) || _worldTilemap == null
                || !FlatPixelFallbackCatalog.IsCurrentGraph(_zone)) return false;
            var cell = _zone.GetCell(x, y);
            if (cell == null || cell.ParentZone != _zone || !cell.Explored || !cell.IsVisible) return false;

            int tileY = Zone.Height - 1 - y;
            Vector3 lower = _worldTilemap.CellToWorld(new Vector3Int(x, tileY, 0));
            Vector3 upper = _worldTilemap.CellToWorld(new Vector3Int(x + 1, tileY + 1, 0));
            float minX = Mathf.Min(lower.x, upper.x), maxX = Mathf.Max(lower.x, upper.x);
            float minY = Mathf.Min(lower.y, upper.y), maxY = Mathf.Max(lower.y, upper.y);
            foreach (var pair in _views)
            {
                var view = pair.Value;
                if (!view.Flat || !view.IsMoving || ReferenceEquals(view.Entity, except)
                    || !ValidFlatView(view) || view.Body == null || !view.Body.enabled
                    || !view.Body.gameObject.activeInHierarchy || view.Body.sprite == null
                    || !(view.Body.color.a > 0f)) continue;
                Bounds body = view.Body.bounds;
                if (body.max.x > minX + ReadoutBoundsEpsilon && body.min.x < maxX - ReadoutBoundsEpsilon
                    && body.max.y > minY + ReadoutBoundsEpsilon && body.min.y < maxY - ReadoutBoundsEpsilon) return true;
            }
            return false;
        }

        public void SetFlatPixelMode(bool active)
        {
            if (_flatPixelMode == active) return;
            _packWork = default;
            ClearViews();
            _flatResumeOwners.Clear();
            _flatPixelMode = active;
            _groveLit = false;
            if (active && _flatMotionCatalog == null)
                _flatMotionCatalog = new FlatPixelActorMotionCatalog();
            if (active && _flatPatchbearerMotionCatalog == null)
                _flatPatchbearerMotionCatalog = new FlatPixelPatchbearerMotionCatalog();
            if (active && _flatMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader != null) _flatMaterial = new Material(shader)
                { name = "Flat opening actors (Runtime)", hideFlags = HideFlags.DontSave };
            }
        }

        /// <summary>Admission during the existing cell pass. Returning true is the
        /// commitment to draw this exact owner, so its static body may be suppressed.</summary>
        public bool ObserveFlatCell(Zone zone, Entity owner, int x, int y)
        {
            if (!_initialized || !_flatPixelMode || !_presentationVisible || !enabled
                || !ReferenceEquals(zone, _zone) || !TryFlatOwnerAt(owner, x, y, false, out var asset)) return false;
            if (_views.TryGetValue(owner, out var view) && !RefreshFlatAsset(view, asset))
            {
                ReleaseView(owner);
                view = null;
            }
            if (view == null)
            {
                var render = owner.GetPart<RenderPart>();
                view = AcquireView(owner, asset, x, y, render.VisualFacing);
                _views.Add(owner, view);
            }
            else
            {
                view.CellX = x; view.CellY = y;
                view.Facing = owner.GetPart<RenderPart>().VisualFacing;
                if (!view.IsMoving)
                {
                    var anchor = CellAnchor(x, y, owner);
                    if (!view.RootTransform.position.Equals(anchor)) view.RootTransform.position = anchor;
                }
                SetFlatFacing(view);
                UpdateSortingDepth(view);
                SetViewVisible(view, true);
            }
            return true;
        }

        private bool TryFlatOwnerAt(Entity owner, int x, int y, bool allowDead, out EntityVisualAsset asset)
        {
            asset = null;
            if (owner == null || !FlatPixelFallbackCatalog.IsCurrentGraph(_zone)) return false;
            var cell = _zone.GetEntityCell(owner);
            return cell != null && cell.X == x && cell.Y == y && TryFlatOwner(owner, cell, allowDead, out asset);
        }

        // Callers supply a live cell lookup on the current graph. The catalog
        // may change with stock or identity even between calls in one frame.
        private bool TryFlatOwner(Entity owner, Cell cell, bool allowDead, out EntityVisualAsset asset)
        {
            asset = null;
            if (cell == null || owner.SpatialZone != _zone || cell.ParentZone != _zone
                || !ReferenceEquals(_zone.GetCell(cell.X, cell.Y, cell.Level), cell)
                || !cell.IsVisible || !cell.Explored
                || !ReferenceEquals(cell.GetTopVisibleObject(), owner) || !cell.Objects.Contains(owner)) return false;
            var physical = owner.GetPart<PhysicsPart>();
            if (physical == null || physical.ParentEntity != owner
                || physical.InInventory != null || physical.Equipped != null) return false;
            if (!allowDead && (CombatSystem.IsDeathHandled(owner) || owner.GetStat("Hitpoints")?.Value <= 0)) return false;
            return TryGetFlatAsset(owner, out asset);
        }

        private bool FlatViewsCurrent => _presentationVisible && enabled && _flatPixelMode
            && FlatPixelFallbackCatalog.IsCurrentGraph(_zone);

        private bool ValidFlatView(EntityView view) => FlatViewsCurrent && ValidateFlatView(view, out _);

        private bool ValidateFlatView(EntityView view, out Cell current)
        {
            current = null;
            if (!view.Dying)
            {
                current = _zone.GetEntityCell(view.Entity);
                return TryFlatOwner(view.Entity, current, false, out var asset) && RefreshFlatAsset(view, asset);
            }
            var cell = _zone.GetCell(view.CellX, view.CellY);
            if (cell == null || !cell.IsVisible || !cell.Explored) return false;
            var replacement = cell.GetTopVisibleObject();
            return replacement == null || replacement == view.Entity
                || ((!replacement.HasTag("Creature") && !replacement.HasTag("Player"))
                    || CombatSystem.IsDeathHandled(replacement)
                    || (replacement.GetStat("Hitpoints") != null && replacement.GetStatValue("Hitpoints") <= 0));
        }

        /// <summary>Checks tracked views only, including quiet frames. A lost
        /// owner schedules bounded cells for the ordinary static pass to restore.</summary>
        public void ReconcileFlatViews() => ReconcileFlatViews(true);

        private void ReconcileFlatViews(bool flushRepaints)
        {
            if (!_flatPixelMode) return;
            _releaseScratch.Clear();
            // No callbacks or releases until the scan finishes. Check the
            // graph once here and check it again on every subsequent scan.
            bool current = _views.Count != 0 && FlatViewsCurrent;
            foreach (var pair in _views)
            {
                if (!current || !ValidateFlatView(pair.Value, out var cell)) _releaseScratch.Add(pair.Key);
                else
                {
                    UpdateFlatContactShadow(pair.Value, cell);
                    // A fresh paint may have replaced the tile after this frame's stride.
                    if (!flushRepaints) AlignWalkingFooting(pair.Value);
                }
            }
            for (int i = 0; i < _releaseScratch.Count; i++) ReleaseView(_releaseScratch[i]);
            if (flushRepaints) FlushFlatRepaints();
        }

        /// <summary>Post-pass validation does not mutate the dirty collection that
        /// the caller is about to clear. Any rare loss is flushed next frame.</summary>
        public void CompleteFlatCellPass()
        {
            ReconcileFlatViews(false);
            RefreshRemains();
            if (_packWork.Actor != null) ResumePackWork();
        }

        private void AlignWalkingFooting(EntityView view)
        {
            if (view.IsMoving && view.Stride.Active && view.Entity.HasTag("Player") && WorkTerrain)
                WorkTerrain.MoveWalkingFooting(view.CellX, view.CellY, view.RootTransform.position - view.MoveEnd);
        }

        private void ReleaseWalkingFooting(EntityView view)
        {
            if (view.Flat && view.IsMoving && view.Entity.HasTag("Player") && WorkTerrain)
                WorkTerrain.ReleaseWalkingFooting();
        }

        private void QueueFlatRepaint(EntityView view)
        {
            if (!view.Flat) return;
            QueueFlatRepaint(view.CellX, view.CellY);
            var current = _zone?.GetEntityCell(view.Entity);
            if (current != null) QueueFlatRepaint(current.X, current.Y);
        }
        private void QueueFlatRepaint(int x, int y)
        {
            if (x >= 0 && x < Zone.Width && y >= 0 && y < Zone.Height)
                _flatRepaintCells.Add(y * Zone.Width + x);
        }
        private void FlushFlatRepaints()
        {
            foreach (int cell in _flatRepaintCells)
                ZoneRenderHooks.MarkCellDirty(cell % Zone.Width, cell / Zone.Width, "flat actor ownership");
            _flatRepaintCells.Clear();
        }

        private bool TryFlatEventView(Entity entity, Zone zone, bool allowDead, out EntityView view)
        {
            view = null;
            if (!_presentationVisible || !enabled || !ReferenceEquals(zone, _zone)
                || entity == null || !_views.TryGetValue(entity, out view) || view.Dying) return false;
            var cell = zone.GetEntityCell(entity);
            if (FlatPixelFallbackCatalog.IsCurrentGraph(zone)
                && TryFlatOwner(entity, cell, allowDead, out var asset) && RefreshFlatAsset(view, asset))
            {
                return true;
            }
            ReleaseView(entity); view = null; return false;
        }

        private bool TryGetFlatAsset(Entity owner, out EntityVisualAsset asset)
        {
            asset = null;
            if (_flatMotionCatalog != null && _flatMotionCatalog.TryGetAsset(owner, out asset))
            {
                if (owner.HasTag("Player") && (PeatWorksRelief.Supports(_zone) || BeatingRelief.Supports(_zone) || SandstoneRelief.BedFor(_zone)!=SandstoneRelief.Sheet.None))
                {
                    _peatFigures ??= new PeatWorksFigures();
                    asset = _peatFigures.Traveler;
                }
                return true;
            }
            if (GroveVillage.Home(owner) is { } home && GroveVillage.Current(_zone) == home)
            {
                if (!villageBodies.TryGetValue(home,out var bodies))
                    villageBodies.Add(home,bodies = new FlatPixelGroveVillageCatalog.Bodies(home));
                asset = bodies.For(owner);
                return asset != null;
            }
            if (OpenGarlandArt.Member(owner))
            {
                _garland ??= new OpenGarlandArt();
                asset = _garland.Body(owner.BlueprintName);
                return asset != null;
            }
            int body=PeatWorksFigures.LocalBody(_zone,owner);
            if (body!=0 && (PeatWorksRelief.Supports(_zone) || BeatingRelief.HasShelters(_zone)))
            {
                _peatFigures ??= new PeatWorksFigures();
                asset=_peatFigures.LocalAsset(body);
                return true;
            }
            if (PeatWorksFigures.IsOilStrainer(owner) || PeatWorksFigures.IsMarketWorker(owner))
            {
                _peatFigures ??= new PeatWorksFigures();
                asset = _peatFigures.LocalAsset(owner.HasTag("MeatCurer") ? PeatWorksFigures.Shop
                    : owner.HasTag("SaltPanWorker") ? PeatWorksFigures.Dig : PeatWorksFigures.Dress);
                return true;
            }
            return _flatPatchbearerMotionCatalog != null && _flatPatchbearerMotionCatalog.TryGetAsset(_zone, owner, out asset);
        }

        /// <summary>Stock changes replace only the pose source. Preserve the
        /// current view, elapsed reaction, pending reaction and interpolated movement.</summary>
        private bool RefreshFlatAsset(EntityView view, EntityVisualAsset asset)
        {
            if (ReferenceEquals(view.Asset, asset)) return true;
            // Only this catalog's finite-supply pair may change in place.
            // Other identity changes retain their existing retire/reacquire policy.
            if (_flatPatchbearerMotionCatalog == null
                || !_flatPatchbearerMotionCatalog.CanRefresh(view.Asset, asset)) return false;
            view.Asset = asset;
            var state = view.State;
            int frame = 0;
            if (state == EntityVisualState.Walk)
            {
                if (view.ForcedIdle) state = EntityVisualState.Idle;
                else frame = view.Stride.Active ? view.Stride.Pose :
                    Mathf.Min(1, Mathf.FloorToInt(Mathf.Clamp01(view.StateTime / Mathf.Max(.000001f, view.StateDuration)) * 2));
            }
            else if (state == EntityVisualState.Attack || state == EntityVisualState.Hurt)
                frame = view.StateTime < view.StateDuration - FlatRecoveryDuration ? 0 : 1;
            else state = EntityVisualState.Idle;
            if (view.Lids) view.Lids.enabled=false;
            view.Body.sprite = asset.GetFrame(state, view.Facing, frame);
            return true;
        }

        private void OnSlip(Entity actor, SlipTrail path)
        {
            var cell = path.End;
            if (!_flatPixelMode || !_presentationVisible || !enabled || cell.ParentZone != _zone
                || _zone.GetEntityCell(actor) != cell || actor.HasPart<SpatialFootprintPart>()
                || actor.HasTag("Corpse") || CombatSystem.IsDeathHandled(actor) || PushFor(actor) != null
                || cell.GetTopVisibleObject() != actor) return;
            for (int i = 0; i <= path.Steps; i++)
                if (!path.Cells[i].IsVisible || !path.Cells[i].Explored) return;

            if (!TryFlatEventView(actor, _zone, false, out var view))
            {
                if (WorkTerrain) WorkTerrain.StartTileSlip(actor, path);
                return;
            }
            if (view.State == EntityVisualState.Hurt) return;
            view.CellX = cell.X;
            view.CellY = cell.Y;
            view.MoveStart = view.RootTransform.position;
            view.MoveEnd = CellAnchor(cell.X, cell.Y, actor);
            var pitch = CellAnchor(1, 0) - CellAnchor(0, 1);
            view.Stride.StartSlip(path, CellStride.IsSmall(actor), pitch, view.MoveStart - view.MoveEnd);
            BeginState(view, EntityVisualState.Walk, view.Stride.Duration);
            ApplyStride(view);
            UpdateSortingDepth(view);
        }

        private void MoveFlatView(EntityView view, int oldX, int oldY, int newX, int newY, bool forced)
        {
            var plan = forced ? null : _zone.UpperLayout;
            bool from = plan != null && plan.TryStair(oldX, oldY, out _);
            bool to = plan != null && plan.TryStair(newX, newY, out _);
            // A held direction can commit the next step before this one has
            // landed. Carry only the remaining map displacement into it.
            Vector3? pan = null;
            if (!forced && view.Entity.HasTag("Player") && (from || to || view.StairPan.HasValue))
            {
                var remainder = WalkCameraOffset(view);
                if (from || to || remainder != Vector3.zero)
                {
                    var delta = CellAnchor(oldX, oldY) - CellAnchor(newX, newY) + remainder;
                    pan = new Vector3(delta.x, delta.y);
                }
            }
            view.CellX = newX; view.CellY = newY;
            view.Facing = view.Entity.GetPart<RenderPart>().VisualFacing;
            view.MoveStart = view.RootTransform.position;
            view.MoveEnd = CellAnchor(newX,newY,view.Entity);
            view.HasPendingReaction = false;
            if (Mathf.Abs(newX-oldX) > 1 || Mathf.Abs(newY-oldY) > 1)
            {
                view.RootTransform.position = view.MoveEnd;
                BeginState(view, EntityVisualState.Idle, 0f);
            }
            else
            {
                bool flight=from && plan.TryStair(oldX,oldY,out var end) && end==(newX,newY);
                bool side=oldY==newY;
                bool approach=!flight && (from || to) && _zone.LevelOf(view.Entity)==WalkLevel.Ground;
                if (!forced && !from && !to)
                    StartStride(view, CellAnchor(oldX, oldY, view.Entity));
                else
                {
                    view.Stride = default;
                    BeginState(view,EntityVisualState.Walk,forced ? .08f : flight ? .24f : approach ? .17f : .1f);
                }
                view.StairPan=pan;
                view.OnFlight=flight;
                view.SideFlight=flight && side;
                view.ApproachSide=approach && side &&
                    plan.TryStair(from ? oldX : newX,oldY,out var landing) && landing.y==oldY;
                view.FaceStairs=(from || to) && oldX==newX && !side && _peatFigures?.Traveler==view.Asset;
                view.ForcedIdle = forced;
                view.Body.sprite = view.FaceStairs ? _peatFigures.StairPose(newY<oldY,true)
                    : view.Asset.GetFrame(forced ? EntityVisualState.Idle : EntityVisualState.Walk, view.Facing, view.Stride.Pose);
            }
            SetFlatFacing(view); UpdateSortingDepth(view);
            UpdateFlatContactShadow(view);
        }

        // Ongoing poison can tick in the very frame that starts a step.
        // Show the flinch immediately, but keep the feet on the existing
        // stride or stair curve. Only an unfinished pose survives landing.
        private static void HurtDuringStep(EntityView view)
        {
            if (view.WalkingHurtUntil > view.StateTime) return;
            view.WalkingHurtUntil = view.StateTime + view.Asset.Definition.GetDuration(EntityVisualState.Hurt);
            view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Hurt, view.Facing, 0);
        }

        private void RequestFlatReaction(EntityView view, EntityVisualState state)
        {
            if (view.State == state) return;
            if ((view.State == EntityVisualState.Attack || view.State == EntityVisualState.Hurt)
                && view.StateTime < MinimumFlatPoseExposure)
            {
                view.PendingReaction = state;
                view.HasPendingReaction = true;
                return;
            }
            var cell = _zone.GetEntityCell(view.Entity);
            view.CellX = cell.X; view.CellY = cell.Y;
            view.RootTransform.position = CellAnchor(cell.X,cell.Y,view.Entity);
            view.HasPendingReaction = false;
            BeginState(view, state, view.Asset.Definition.GetDuration(state));
        }

        private void TickFlatView(EntityView view, float deltaTime)
        {
            // Let the original hands and feet reach guard before changing
            // to the pending reaction. Other reactions keep their own clock.
            float exposure = _replyAfterContact && view==_meleeActor && _impactPose.Active
                ? _meleeVisual.Duration*_impactPose.Guard
                : MinimumFlatPoseExposure;
            if (view.HasPendingReaction && view.StateTime + deltaTime >= exposure)
            {
                float remaining = Mathf.Max(0f, deltaTime - Mathf.Max(0f, exposure - view.StateTime));
                var next = view.PendingReaction; view.HasPendingReaction = false;
                BeginState(view, next, view.Asset.Definition.GetDuration(next));
                deltaTime = remaining;
            }
            view.StateTime += deltaTime;
            if (!view.BodyTransform.localPosition.Equals(Vector3.zero)) view.BodyTransform.localPosition = Vector3.zero;
            if (view.Dying)
            {
                if (view.Shadow.enabled) view.Shadow.enabled = false;
                view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Hurt, view.Facing, 0);
                view.Body.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(view.StateTime / DeathDuration));
                return;
            }
            if (!view.Body.color.Equals(Color.white)) view.Body.color = Color.white;
            if (view.State == EntityVisualState.Walk)
            {
                float t = view.StateTime + .000001f >= view.StateDuration
                    ? 1f : Mathf.Clamp01(view.StateTime / view.StateDuration);
                float travel=t*t*(3f-2f*t);
                var feet=Vector3.LerpUnclamped(view.MoveStart,view.MoveEnd,travel);
                int stride=Mathf.Min(1,Mathf.FloorToInt(t*2));
                if(view.OnFlight || view.ApproachSide)
                {
                    // Work from low to high in both directions. This keeps
                    // descents on exactly the same treads, even when mirrored.
                    bool rising=view.MoveEnd.y>view.MoveStart.y;
                    var low=rising ? view.MoveStart : view.MoveEnd;
                    var high=rising ? view.MoveEnd : view.MoveStart;
                    float u=rising ? t : 1-t;
                    bool across=view.SideFlight || view.ApproachSide;
                    int count=across ? 3 : 4;
                    float step=u*count;
                    int index=Mathf.Min(count-1,(int)step);
                    float phase=step-index;
                    stride=index&1;
                    float roll=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.90f,phase));
                    if(across)
                    {
                        // The outer half of a side stair rises over the last
                        // half tile. The rest is the level approach or deck.
                        float mid=view.ApproachSide ? .5f : .25f;
                        float dx=index==0 ? mid*roll : index==1 ? mid+.25f*roll : Mathf.Lerp(mid+.25f,1,roll);
                        float dy=view.ApproachSide ? (index==0 ? .18f*roll : .18f+.41f*(index-1+roll)) :
                            Mathf.Min(1,(index+roll)*.5f);
                        feet.x=Mathf.Lerp(low.x,high.x,dx);
                        feet.y=Mathf.Lerp(low.y,high.y,dy);
                    }
                    else
                    {
                        // The last rise clears the lip and steps into the
                        // landing. Scale to the actual remaining distance
                        // when the next command interrupts an earlier step.
                        const float pitch=6;
                        float run=pitch*(count-1);
                        float height=(high.y-low.y)*PixelsPerWorldUnit;
                        float scale=Mathf.Min(1,height/(run+1));
                        float h=index==count-1 ? Mathf.Lerp(run*scale,height,roll) : (index+roll)*pitch*scale;
                        feet.y=low.y+h/PixelsPerWorldUnit;
                    }
                    view.BodyTransform.localPosition=Vector3.up*(phase>.23f && phase<.73f ? 1f/16f : 0f);
                }
                if (view.Stride.Active)
                {
                    ApplyStride(view);
                    AlignWalkingFooting(view);
                    if (!view.Stride.Active) t = 1;
                    stride = view.Stride.Pose;
                }
                else view.RootTransform.position=PixelSnap(feet);
                float hurtLeft = view.WalkingHurtUntil - view.StateTime;
                if (hurtLeft > 0f)
                    view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Hurt, view.Facing,
                        hurtLeft > FlatRecoveryDuration ? 0 : 1);
                else if(view.FaceStairs)
                {
                    view.Body.flipX=stride==1;
                    view.Body.sprite=_peatFigures.StairPose(view.Facing==EntityVisualFacing.North,true);
                }
                else view.Body.sprite=view.Asset.GetFrame(view.ForcedIdle ? EntityVisualState.Idle : EntityVisualState.Walk,
                    view.Facing,view.ForcedIdle ? 0 : stride);
                if (t >= 1f && hurtLeft > 0f)
                {
                    float duration = view.Asset.Definition.GetDuration(EntityVisualState.Hurt);
                    BeginState(view, EntityVisualState.Hurt, duration);
                    view.StateTime = duration - hurtLeft;
                    if (hurtLeft <= FlatRecoveryDuration)
                        view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Hurt, view.Facing, 1);
                }
                else if(t>=1f)
                {
                    BeginState(view,EntityVisualState.Idle,0f);
                    FaceLanding(view);
                }
            }
            else if (view.State == EntityVisualState.Attack || view.State == EntityVisualState.Hurt)
            {
                view.Body.sprite = view.Asset.GetFrame(view.State, view.Facing,
                    view.StateTime < view.StateDuration - FlatRecoveryDuration ? 0 : 1);
                if (view.StateTime >= view.StateDuration) BeginState(view, EntityVisualState.Idle, 0f);
            }
            else
            {
                if(!FaceLanding(view)) TickIdle(view);
                if (_garland != null && OpenGarlandArt.Member(view.Entity)) SetFlatFacing(view);
                BlinkAtRest(view,deltaTime);
            }
            UpdateFlatContactShadow(view);
        }

        // The rim shader samples one pixel either side. Treat a shared
        // drawing as one atlas rectangle so a held object has no inner rim.
        internal Rect InteractionBounds(Sprite sprite)
            => _garland?.Outline(sprite) ?? sprite.rect;

        // Draw only after both normal views have advanced. Never start or
        // sustain half a duet when one participant loses disclosure or acts.
        private void DrawGarlands()
        {
            foreach (var first in _views.Values)
            {
                if (first.Asset != _garland.Body(OpenGarlandArt.Poppy) || !AtRest(first)) continue;
                var cell = _zone.GetEntityCell(first.Entity);
                var other = _zone.GetCell(cell.X + 1, cell.Y, cell.Level)?.GetTopVisibleObject();
                if (other == null || !_views.TryGetValue(other, out var second) ||
                    second.Asset != _garland.Body(OpenGarlandArt.Husk) || !AtRest(second) ||
                    first.RootTransform.position.y != second.RootTransform.position.y) continue;

                float elapsed = Mathf.Min(first.StateTime, second.StateTime);
                int frame = OpenGarlandArt.At(elapsed, first.Entity.GetIntProperty("GarlandRite"));
                first.Body.sprite = _garland.Half(frame, false);
                second.Body.sprite = _garland.Half(frame, true);
                first.Body.flipX = second.Body.flipX = false;
                first.Shadow.enabled = second.Shadow.enabled = false;
            }

            bool AtRest(EntityView view)
            {
                if (view.Dying || view.HasPendingReaction || view.State != EntityVisualState.Idle ||
                    view.Entity == _meleeTarget || view == _worker || view == _meleeActor ||
                    !view.Body.enabled || !ValidFlatView(view) ||
                    view.Body.sprite != view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0)) return false;
                var e = view.Entity;
                return e.GetPart<BrainPart>() is { Target: null, InConversation: false } && !e.HasEffect<FrozenEffect>() &&
                    !e.HasEffect<ParalyzedEffect>() && AfflictionPose.ForLivingActor(e) == BodyAffliction.None &&
                    LimbSilhouette.Missing(e) == 0;
            }
        }

        private bool FaceLanding(EntityView view)
        {
            if(_zone?.UpperLayout==null || _peatFigures?.Traveler!=view.Asset ||
               view.Facing!=EntityVisualFacing.North && view.Facing!=EntityVisualFacing.South ||
               !_zone.UpperLayout.TryStair(view.CellX,view.CellY,out var other) || other.x!=view.CellX) return false;
            view.Body.flipX=false;
            var pose=_peatFigures.StairPose(view.Facing==EntityVisualFacing.North,false);
            if(view.Body.sprite!=pose) view.Body.sprite=pose;
            return true;
        }

        private FlatBlinkAtlas _walkingBlink;

        // Idle time belongs to the visible view. Walking, striking, reacting
        // and dying keep their authored poses. No combat or world RNG here.
        private void BlinkAtRest(EntityView view,float deltaTime)
        {
            view.BlinkTime-=deltaTime;
            if (view.BlinkTime>0f) return;
            float elapsed=-view.BlinkTime*FlatBlinkAtlas.BlinkRate;
            if (elapsed>=.19f)
            {
                if (view.Lids) view.Lids.enabled=false;
                view.BlinkTime=3.1f+view.IdlePhase*2.7f;
                return;
            }
            _walkingBlink??=new FlatBlinkAtlas(true);
            int index=_walkingBlink.Identify(view.Body.sprite);
            if (index<0 || !view.Body.enabled)
            {
                if (view.Lids) view.Lids.enabled=false;
                return;
            }
            if (!view.Lids)
            {
                var lids=new GameObject("Eyelids");
                lids.layer=view.Body.gameObject.layer;
                lids.transform.SetParent(view.BodyTransform,false);
                view.Lids=lids.AddComponent<SpriteRenderer>();
                view.Lids.sharedMaterial=_flatMaterial;
                view.Lids.sortingOrder=view.Body.sortingOrder+1;
            }
            var pose=_walkingBlink.Pose(index,elapsed>=.04f && elapsed<.15f);
            if (view.Lids.sprite!=pose) view.Lids.sprite=pose;
            if (view.Lids.flipX!=view.Body.flipX) view.Lids.flipX=view.Body.flipX;
            if (!view.Lids.enabled) view.Lids.enabled=true;
        }

        private static void SetFlatFacing(EntityView view)
        {
            if (!view.Flat) return;
            // Hands, tools and the seated patron face their own stations.
            if (GroveVillage.Home(view.Entity) != null)
            {
                if (view.Body.flipX) view.Body.flipX = false;
                return;
            }
            // All four authored canonical poses face East. North/south retain
            // their last horizontal orientation, without invented direction rows.
            if (view.Facing == EntityVisualFacing.West && !view.Body.flipX) view.Body.flipX = true;
            else if (view.Facing == EntityVisualFacing.East && view.Body.flipX) view.Body.flipX = false;
        }
    }
}
