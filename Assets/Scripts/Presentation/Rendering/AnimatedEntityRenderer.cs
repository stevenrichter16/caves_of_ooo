using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Pooled SpriteRenderer layer for animated actors. Simulation positions remain
    /// discrete and authoritative; this component only interpolates their presentation.
    /// </summary>
    [ExecuteAlways]
    public sealed partial class AnimatedEntityRenderer : MonoBehaviour
    {
        internal const int LowBankOrder = 3;
        public const int ShadowSortingOrder = 5;
        public const int BodySortingOrder = 6;
        internal EntityMovedVisualHandler TileActorMoved;
        private SharedWoundArt _filaments;
        private SaintsLaceArt _lace;
        private MyceliumStrikeArt _mycelium;
        private CriticalStrikeArt _criticals;

        internal bool WaitingForVisibleContact(Entity target, Cell cell)
            => WaitingForMeleeContact(target,cell) || _filaments?.Pending(target,cell) == true
                || FallFor(target) is { BeforeSpellHit: true } f && f.Cell == cell
                || _lace?.HoldingBlock(target,cell) == true;

        // A complete block has no HP loss, so it never sets _meleeHit.
        internal bool BeforeWardContact(Entity source, Entity target, Cell cell)
            => _meleeSequence == null && _meleeActor != null && _meleeActor.Entity == source &&
                target == _meleeTarget && cell == _meleeTargetCell && BeforeMeleeContact;

        internal Vector3 CameraOffset(Zone zone, Entity player)
        {
            if (zone == _zone && _presentationVisible && isActiveAndEnabled && _meleeActor?.Entity == player &&
                _skillOffset != Vector3.zero) return _skillOffset;
            return zone == _zone && _presentationVisible && isActiveAndEnabled
                && _views.TryGetValue(player, out var view) ? WalkCameraOffset(view) : Vector3.zero;
        }

        private static Vector3 WalkCameraOffset(EntityView view)
        {
            if (!view.IsMoving) return Vector3.zero;
            // The map follows one committed cell. Leave the extra height of
            // each tread and the animation of the body to the traveler.
            if (view.StairPan is Vector3 start)
                return start * (view.Stride.Active ? view.Stride.Remaining
                    : Mathf.SmoothStep(1f, 0f, view.StateTime / view.StateDuration));
            return view.Stride.Active ? view.RootTransform.position - view.MoveEnd : Vector3.zero;
        }
        private const int MaxPooledViews = 96;
        private const float DeathDuration = 0.28f;
        private const float PixelsPerWorldUnit = 16f;

        private sealed class EntityView
        {
            public Entity Entity;
            public EntityVisualAsset Asset;
            public GameObject Root;
            public Transform RootTransform;
            public Transform BodyTransform;
            public SpriteRenderer Body;
            public SpriteRenderer Shadow;
            public bool ShadowStretched;
            public int CellX;
            public int CellY;
            public EntityVisualFacing Facing;
            public EntityVisualState State;
            public float StateTime;
            public float StateDuration;
            public float IdlePhase;
            public Vector3 MoveStart;
            public Vector3 MoveEnd;
            public Vector3? StairPan;
            public CellStride Stride;
            public bool CloseFootDropsTorso;
            public bool OnFlight;
            public bool SideFlight;
            public bool FaceStairs;
            public bool ApproachSide;
            public float WalkingHurtUntil;
            public Vector2 AttackDirection;
            public Color LightTint = Color.white;
            public SpriteRenderer Lids;
            public float BlinkTime;
            public bool Dying;
            public bool Flat;
            public bool ForcedIdle;
            public bool HasPendingReaction;
            public EntityVisualState PendingReaction;
            public AfflictionPose LastAffliction = AfflictionPose.Rest;

            public bool IsMoving => !Dying && State == EntityVisualState.Walk;
        }

        private readonly Dictionary<Entity, EntityView> _views
            = new Dictionary<Entity, EntityView>();
        private readonly HashSet<Entity> _seen = new HashSet<Entity>();
        private readonly List<Entity> _releaseScratch = new List<Entity>();
        private readonly Stack<EntityView> _pool = new Stack<EntityView>();

        private Zone _zone;
        private Sprite _shadowSprite;
        private Material _sharedMaterial;
        private Func<Entity, int, int, Color> _tintProvider;
        private Func<Entity, bool> _sourceEntityPredicate;
        private Tilemap _worldTilemap;
        private bool _initialized;
        private bool _presentationVisible = true;

        public int ActiveViewCount => _views.Count;
        public int PooledViewCount => _pool.Count;
        public Zone CurrentZone => _zone;

        /// <summary>
        /// Uses the supplied world tilemap for actor foot positions. Omitting it
        /// preserves the original unit-cell projection for standalone presenters.
        /// </summary>
        public void Init(Func<Entity, int, int, Color> tintProvider, Tilemap worldTilemap = null)
        {
            if (_initialized) return;
            _initialized = true;
            _tintProvider = tintProvider;
            _worldTilemap = worldTilemap;
            _filaments = new SharedWoundArt(transform,this);
            _lace = new SaintsLaceArt(transform,this);
            _shadowSprite = Resources.Load<Sprite>("Sprites/Actors/actor_shadow");

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _sharedMaterial = new Material(shader)
                {
                    name = "AnimatedEntityRenderer (Runtime)",
                    hideFlags = HideFlags.DontSave,
                };
            }

            EntityVisualHooks.ToolCallback += OnTool;
            EntityVisualHooks.PumpCallback += OnPump;
            EntityVisualHooks.MovedCallback += OnMoved;
            EntityVisualHooks.SlipCallback += OnSlip;
            EntityVisualHooks.AttackCallback += OnAttack;
            EntityVisualHooks.WeaponHitCallback += OnWeaponHit;
            EntityVisualHooks.MeleeSequenceCallback += OnMeleeSequence;
            EntityVisualHooks.CastCallback += OnCast;
            EntityVisualHooks.DamageCallback += OnDamage;
            EntityVisualHooks.DismemberCallback += OnDismember;
            EntityVisualHooks.FatalHitCallback += OnFatalHit;
            EntityVisualHooks.DeathCallback += OnDeath;
        }

        public bool CanRender(Entity entity)
        {
            return _initialized
                && _presentationVisible
                && (_flatPixelMode ? FlatPixelFallbackCatalog.IsCurrentGraph(_zone)
                    && TryGetFlatAsset(entity, out _)
                    : EntityVisualCatalog.TryGetAsset(entity, out _))
                && !IsOwnedBySource(entity);
        }

        /// <summary>Source component presenters own these bodies while their art is
        /// visible. Re-evaluated at sync so existing ordinary views also release.</summary>
        public void SetSourceEntityPredicate(Func<Entity, bool> predicate) => _sourceEntityPredicate = predicate;

        private bool IsOwnedBySource(Entity entity) => entity != null && _sourceEntityPredicate?.Invoke(entity) == true;

        public void SetZone(Zone zone)
        {
            if (ReferenceEquals(_zone, zone)) return;
            _packWork = default;
            ClearViews();
            _flatRepaintCells.Clear();
            _flatResumeOwners.Clear();
            _zone = zone;
            _groveLit = false;
        }

        public void SetPresentationVisible(bool visible)
        {
            if (_presentationVisible == visible) return;
            _presentationVisible = visible;
            if (_flatPixelMode && !visible) { _packWork = default; ClearViews(); return; }
            foreach (EntityView view in _views.Values)
                SetViewVisible(view, visible);
        }

        /// <summary>
        /// Reconciles runtime views with the active zone after its tile layers have
        /// rendered. Only the top visible object in a cell receives a view, matching
        /// the existing CP437/static-sprite contract exactly.
        /// </summary>
        public void SyncZone(Zone zone)
        {
            if (!_initialized) return;
            if (!ReferenceEquals(_zone, zone))
                SetZone(zone);
            if (_zone == null || !_presentationVisible)
                return;
            if (_flatPixelMode) { CompleteFlatCellPass(); return; }

            _seen.Clear();
            foreach (Entity entity in _zone.GetReadOnlyEntities())
            {
                // Most zone entities are terrain. Resolve catalog eligibility before
                // consulting detailed source views so terrain does not scan their layers.
                if (!EntityVisualCatalog.TryGetAsset(entity, out EntityVisualAsset asset) || IsOwnedBySource(entity))
                    continue;

                Cell cell = _zone.GetEntityCell(entity);
                RenderPart render = entity.GetPart<RenderPart>();
                if (cell == null || !cell.Explored || !cell.IsVisible
                    || render == null || !render.Visible
                    || !ReferenceEquals(cell.GetTopVisibleObject(), entity))
                    continue;

                _seen.Add(entity);
                if (!_views.TryGetValue(entity, out EntityView view))
                {
                    view = AcquireView(entity, asset, cell.X, cell.Y, render.VisualFacing);
                    _views.Add(entity, view);
                }
                else
                {
                    view.CellX = cell.X;
                    view.CellY = cell.Y;
                    view.Facing = render.VisualFacing;
                    if (!view.IsMoving && !view.Dying)
                        view.RootTransform.position = CellAnchor(cell.X, cell.Y);
                    UpdateSortingDepth(view);
                }

                view.LightTint = ResolveTint(entity, cell.X, cell.Y);
                ApplyBodyColor(view, false);
                SetViewVisible(view, true);
            }

            _releaseScratch.Clear();
            foreach (var pair in _views)
            {
                if (IsOwnedBySource(pair.Key) || (!_seen.Contains(pair.Key) && !pair.Value.Dying))
                    _releaseScratch.Add(pair.Key);
            }
            for (int i = 0; i < _releaseScratch.Count; i++)
                ReleaseView(_releaseScratch[i]);
        }

        public void ClearViews()
        {
            _filaments?.Clear();
            _lace?.Clear();
            _mycelium?.Clear();
            _criticals?.Clear();
            foreach (var f in _falls) ReleaseFall(f);
            foreach (var flight in _limbFlights) ReleaseLoss(flight);
            ClearRemains();
            _releaseScratch.Clear();
            foreach (Entity entity in _views.Keys)
                _releaseScratch.Add(entity);
            for (int i = 0; i < _releaseScratch.Count; i++)
                ReleaseView(_releaseScratch[i]);
        }

        private void Update() => AdvanceViews(Time.unscaledDeltaTime, AfflictionPose.ClockStep, CellStride.FrameDelta);

        /// <summary>Advances presentation only; gameplay remains turn-discrete.</summary>
        public void AdvancePresentation(float deltaTime)
            => AdvanceBodyPresentation(deltaTime, AfflictionPose.ClockStep);

        private void AdvanceBodyPresentation(float deltaTime, int afflictionStep)
            => AdvanceViews(deltaTime, afflictionStep, deltaTime);

        private void AdvanceViews(float deltaTime, int afflictionStep, float strideDelta)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            deltaTime = Mathf.Max(0f, deltaTime);
            ReconcileFlatViews();
            if (!_initialized || !_presentationVisible) return;

            // Resolve the contact time before either participant is sampled.
            float attackDelta = 0f;
            if (_meleeTarget != null)
            {
                attackDelta = _meleeSequence != null ? Mathf.Max(0, strideDelta)
                    : _meleeVisual.SwingDelta(_meleeTime, Mathf.Max(0, strideDelta));
                AdvanceMeleeContact(attackDelta);
            }
            if (_flatPixelMode)
            {
                if (WorkTerrain) WorkTerrain.Filaments = _filaments;
                _filaments?.Advance(_zone, Mathf.Max(0,strideDelta));
                _mycelium?.Advance(Mathf.Max(0,strideDelta));
                _criticals?.Advance(_zone, Mathf.Max(0, strideDelta));
            }
            AdvanceLosses(Mathf.Max(0, strideDelta));
            if (_flatPixelMode) AdvanceFalls(Mathf.Max(0, strideDelta));
            if (_flatPixelMode) RefreshRemains();
            if (_views.Count == 0)
            {
                if (_flatPixelMode) _lace?.Advance(_zone, Mathf.Max(0,strideDelta));
                return;
            }
            _releaseScratch.Clear();
            foreach (var pair in _views)
            {
                EntityView view = pair.Value;
                // Legacy idle and walk may hold their local position.
                // Remove the former offset before the next base pose.
                if (!view.Flat && view.LastAffliction.Offset != Vector3.zero)
                    view.BodyTransform.localPosition = Vector3.zero;
                // Keep the attack state and weapon on a single clock, including
                // frame captures where wall time differs from simulation time.
                if (_meleeSequence?.Pushes != null && DrawPushedActor(view)) continue;
                bool attacking = view == _meleeActor;
                bool receiver = _meleeHit && view.Entity == _meleeTarget &&
                    (view.Dying || (view.State == EntityVisualState.Hurt || view == _meleeReceiver &&
                    view.State == EntityVisualState.Idle) && _zone.GetEntityCell(view.Entity) == _meleeTargetCell);
                if (receiver && BeforeMeleeContact || WaitingForSweep(view.Entity, null) ||
                    WaitingForDesertContact(view) ||
                    view.Dying && FallFor(view.Entity)?.BeforeSpellHit == true ||
                    view.Flat && (view.State == EntityVisualState.Hurt || view.Dying) &&
                    _filaments?.Reacting == true && _filaments.Pending(view.Entity,
                        view.Dying ? FallFor(view.Entity)?.Cell : _zone.GetEntityCell(view.Entity)))
                {
                    view.Body.sprite = InjuredFrame(view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0),
                        receiver ? _priorLoss : LimbSilhouette.Missing(view.Entity));
                    view.Body.color = Color.white;
                    view.BodyTransform.localPosition = Vector3.zero;
                    continue;
                }
                bool falling = view.Dying && PushFor(view.Entity) != null;
                // A stair uses the same walking clock even though its foot
                // placement follows treads instead of a flat CellStride.
                bool walking = view.IsMoving && (view.Stride.Active || view.OnFlight ||
                    view.ApproachSide || view.StairPan.HasValue);
                float frameTime = attacking ? attackDelta : receiver || falling || walking
                    ? Mathf.Max(0, strideDelta) : deltaTime;
                if (receiver && view.Dying && _meleeSequence != null)
                    frameTime = !_meleeBeat.Last || _meleeBeat.Progress < _impactPose.Clear ? 0 :
                        frameTime * DeathDuration / ((_meleeBeat.End - _meleeBeat.Clear) * ToolFieldGuide.MeleePlaybackRate);
                // A lethal overhead blow holds the victim through the wrench.
                // Start the fall on release, keeping the boots planted until then.
                if (receiver && view.Dying && _impactPose.Overhead)
                    frameTime = _impactPose.Progress < _impactPose.Clear ? 0 : frameTime * DeathDuration /
                        ((1 - _impactPose.Clear) * _meleeVisual.Duration * ToolFieldGuide.MeleePlaybackRate);
                if (view.Dying && FallFor(view.Entity) != null) frameTime = 0;
                TickView(view, receiver ? frameTime * ToolFieldGuide.MeleePlaybackRate : frameTime);
                bool bent = receiver && BendMeleeReceiver(view);
                if (receiver && !bent)
                    view.BodyTransform.localPosition += (Vector3)_impactPose.Shift / PixelsPerWorldUnit;
                var active = view.Dying ? BodyAffliction.None : AfflictionPose.ForLivingActor(view.Entity);
                var pose = AfflictionPose.Sample(active, afflictionStep);
                if (pose.Offset != Vector3.zero) view.BodyTransform.localPosition += pose.Offset;
                var rotation = view.Stride.Active ? view.Stride.Rotation * pose.Rotation : pose.Rotation;
                var scale = view.Stride.Active ? Vector3.Scale(view.Stride.Scale, pose.Scale) : pose.Scale;
                if (view == _worker) AdvanceWork(Mathf.Max(0, strideDelta), ref scale, ref rotation);
                else if (view == _meleeActor) AdvanceMeleeSwing();
                if (view.Flat && !bent)
                {
                    var loss = LimbSilhouette.Missing(view.Entity);
                    if (loss != 0) view.Body.sprite = InjuredFrame(view.Body.sprite, loss);
                }
                if (view.Flat && !bent && !receiver && view != _worker && view != _meleeActor)
                    ApplyWoundedPose(view, afflictionStep);
                if (view.Flat && !view.Dying && !receiver && !view.IsMoving && _filaments?.Reacting == true &&
                    _filaments.Recoil(view.Entity,_zone.GetEntityCell(view.Entity),out var jolt))
                {
                    rotation = jolt.rotation * rotation;
                    scale = Vector3.Scale(scale,jolt.lossyScale);
                    view.BodyTransform.localPosition += (Vector3)jolt.GetColumn(3);
                }
                if (_worker == null && _meleeActor == null && view.Flat && view.Entity.HasTag("Player"))
                    CarryLight(view);
                if (!view.BodyTransform.localRotation.Equals(rotation)) view.BodyTransform.localRotation = rotation;
                // Vector3's approximate inequality can leave the last fraction of
                // a recovering crouch on the body after the tool has gone away.
                if (!view.BodyTransform.localScale.Equals(scale)) view.BodyTransform.localScale = scale;
                view.LastAffliction = pose;
                if (view.Dying && view.StateTime >= DeathDuration)
                    _releaseScratch.Add(pair.Key);
            }
            for (int i = 0; i < _releaseScratch.Count; i++)
                ReleaseView(_releaseScratch[i]);
            if (_flatPixelMode)
            {
                FlushFlatRepaints();
                if (_garland != null) DrawGarlands();
                _lace?.Advance(_zone, Mathf.Max(0,strideDelta));
            }
        }

        private void TickView(EntityView view, float deltaTime)
        {
            if (view.Flat) { TickFlatView(view, deltaTime); return; }
            view.StateTime += deltaTime;

            if (view.Dying)
            {
                float normalized = Mathf.Clamp01(view.StateTime / DeathDuration);
                int frame = FrameForNormalized(view, EntityVisualState.Hurt, normalized);
                view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Hurt, view.Facing, frame);
                view.BodyTransform.localPosition = new Vector3(0f, -PixelSnap(normalized * 0.125f), 0f);
                view.Body.enabled = normalized < 0.55f || ((int)(view.StateTime * 32f) & 1) == 0;
                view.Shadow.enabled = _presentationVisible && normalized < 0.8f;
                return;
            }

            switch (view.State)
            {
                case EntityVisualState.Walk:
                    TickMove(view);
                    break;
                case EntityVisualState.Attack:
                    TickAttack(view);
                    break;
                case EntityVisualState.Cast:
                    TickCast(view);
                    break;
                case EntityVisualState.Hurt:
                    TickHurt(view);
                    break;
                default:
                    TickIdle(view);
                    break;
            }
        }

        private void TickMove(EntityView view)
        {
            float normalized = Mathf.Clamp01(view.StateTime / view.StateDuration);
            float eased = normalized * normalized * (3f - 2f * normalized);
            if (view.Stride.Active)
            {
                ApplyStride(view);
                if (!view.Stride.Active) normalized = 1;
            }
            else view.RootTransform.position = PixelSnap(Vector3.LerpUnclamped(view.MoveStart, view.MoveEnd, eased));
            view.Body.sprite = view.Asset.GetFrame(
                EntityVisualState.Walk,
                view.Facing,
                FrameForNormalized(view, EntityVisualState.Walk, normalized));

            if (normalized >= 1f)
                BeginState(view, EntityVisualState.Idle, 0f);
        }

        private void StartStride(EntityView view, Vector3 from)
        {
            view.Stride.Start(CellStride.IsSmall(view.Entity), view.MoveEnd - from,
                view.RootTransform.position - view.MoveEnd, view.StateTime);
            BeginState(view, EntityVisualState.Walk, view.Stride.Duration);
            ApplyStride(view);
        }

        private static void ApplyStride(EntityView view)
        {
            var offset = view.Stride.Offset(view.StateTime, view.CloseFootDropsTorso);
            if (view.Stride.Active) view.StateDuration = view.Stride.Duration;
            view.RootTransform.position = CellStride.Snap(view.MoveEnd + offset);
            view.BodyTransform.localPosition = CellStride.Snap(Vector3.up * (view.Stride.Lift / PixelsPerWorldUnit));
        }

        private void TickAttack(EntityView view)
        {
            float normalized = Mathf.Clamp01(view.StateTime / view.StateDuration);
            view.Body.sprite = view.Asset.GetFrame(
                EntityVisualState.Attack,
                view.Facing,
                FrameForNormalized(view, EntityVisualState.Attack, normalized));
            float lunge = PixelSnap(Mathf.Sin(normalized * Mathf.PI) * 0.125f);
            view.BodyTransform.localPosition = new Vector3(
                PixelSnap(view.AttackDirection.x * lunge),
                PixelSnap(-view.AttackDirection.y * lunge),
                0f);

            if (normalized >= 1f)
                BeginState(view, EntityVisualState.Idle, 0f);
        }

        private void TickHurt(EntityView view)
        {
            float normalized = Mathf.Clamp01(view.StateTime / view.StateDuration);
            view.Body.sprite = view.Asset.GetFrame(
                EntityVisualState.Hurt,
                view.Facing,
                FrameForNormalized(view, EntityVisualState.Hurt, normalized));
            float shake = ((int)(view.StateTime * 40f) & 1) == 0 ? -1f / PixelsPerWorldUnit : 1f / PixelsPerWorldUnit;
            view.BodyTransform.localPosition = new Vector3(shake, 0f, 0f);
            ApplyBodyColor(view, normalized < 0.45f);

            if (normalized >= 1f)
                BeginState(view, EntityVisualState.Idle, 0f);
        }

        private void TickCast(EntityView view)
        {
            float normalized = Mathf.Clamp01(view.StateTime / view.StateDuration);
            view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Cast, view.Facing,
                FrameForNormalized(view, EntityVisualState.Cast, normalized));
            // One-pixel gathered gesture also reads on non-humanoid Attack fallback art.
            view.BodyTransform.localPosition = new Vector3(0f,
                normalized > 0.15f && normalized < 0.7f ? 1f / PixelsPerWorldUnit : 0f, 0f);
            if (normalized >= 1f)
                BeginState(view, EntityVisualState.Idle, 0f);
        }

        private void TickIdle(EntityView view)
        {
            int count = view.Asset.Definition.GetFrameCount(EntityVisualState.Idle);
            int frame = count == 1 ? 0 : Mathf.FloorToInt((view.StateTime + view.IdlePhase)
                * view.Asset.Definition.IdleFPS) % count;
            var sprite = view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, frame);
            if (view.Body.sprite != sprite) view.Body.sprite = sprite;
        }

        private EntityView AcquireView(
            Entity entity,
            EntityVisualAsset asset,
            int x,
            int y,
            EntityVisualFacing facing)
        {
            EntityView view = _pool.Count > 0 ? _pool.Pop() : CreateView();
            view.Entity = entity;
            view.Asset = asset;
            view.Stride = default;
            view.StairPan = null;
            view.CloseFootDropsTorso = asset.Definition.ID?.StartsWith("peatworks.motion.", StringComparison.Ordinal) == true;
            view.CellX = x;
            view.CellY = y;
            view.Facing = facing;
            view.State = EntityVisualState.Idle;
            view.StateTime = 0f;
            view.StateDuration = 0f;
            view.IdlePhase = StablePhase(entity?.ID ?? entity?.BlueprintName);
            view.BlinkTime = .8f + 3.6f * view.IdlePhase;
            view.Dying = false;
            view.Flat = _flatPixelMode;
            view.ForcedIdle = false;
            view.HasPendingReaction = false;
            view.Body.flipX = false;
            view.Body.sharedMaterial = view.Flat ? FlatBodyMaterial : _sharedMaterial;
            ConfigureShadow(view);
            view.BodyTransform.localPosition = Vector3.zero;
            view.RootTransform.position = CellAnchor(x, y, entity);
            view.Root.name = "Visual_" + (entity?.BlueprintName ?? "Entity");
            view.LightTint = view.Flat ? Color.white : ResolveTint(entity, x, y);
            SetFlatFacing(view);
            view.Body.sprite = asset.GetFrame(EntityVisualState.Idle, facing, 0);
            ApplyBodyColor(view, false);
            UpdateSortingDepth(view);
            SetViewVisible(view, _presentationVisible);
            return view;
        }

        private EntityView CreateView()
        {
            var root = new GameObject("Visual_Pooled");
            root.transform.SetParent(transform, false);
            root.layer = gameObject.layer;

            var shadowObject = new GameObject("Shadow");
            shadowObject.transform.SetParent(root.transform, false);
            shadowObject.layer = gameObject.layer;
            shadowObject.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            var shadow = shadowObject.AddComponent<SpriteRenderer>();
            shadow.sprite = _shadowSprite;
            shadow.sortingOrder = ShadowSortingOrder;
            shadow.color = new Color(0.10f, 0.13f, 0.11f, 0.55f);
            if (_sharedMaterial != null) shadow.sharedMaterial = _sharedMaterial;

            var bodyObject = new GameObject("Body");
            bodyObject.transform.SetParent(root.transform, false);
            bodyObject.layer = gameObject.layer;
            var body = bodyObject.AddComponent<SpriteRenderer>();
            body.sortingOrder = BodySortingOrder;
            if (_sharedMaterial != null) body.sharedMaterial = _sharedMaterial;

            return new EntityView
            {
                Root = root,
                RootTransform = root.transform,
                BodyTransform = bodyObject.transform,
                Body = body,
                Shadow = shadow,
            };
        }

        private void ReleaseView(Entity entity)
        {
            if (entity == null || !_views.TryGetValue(entity, out EntityView view))
                return;

            if (view == _worker) EndWork();
            if (view == _meleeActor) EndMeleeSwing();
            ReleaseLight(view);
            ReleaseWalkingFooting(view);
            QueueFlatRepaint(view);
            _views.Remove(entity);
            view.HasPendingReaction = false;
            view.Stride = default;
            view.Entity = null;
            view.Asset = null;
            view.Dying = false;
            if (view.Lids) view.Lids.enabled=false;
            view.Body.sprite = null;
            view.Body.color = Color.white;
            view.BodyTransform.localPosition = Vector3.zero;
            view.BodyTransform.localRotation = Quaternion.identity;
            view.BodyTransform.localScale = Vector3.one;
            view.LastAffliction = AfflictionPose.Rest;
            SetViewVisible(view, false);

            if (_pool.Count < MaxPooledViews)
                _pool.Push(view);
            else
                DestroyOwned(view.Root);
        }

        internal bool BeforePlant(Entity actor, float leadSeconds) => _views.TryGetValue(actor, out var view)
            && view.IsMoving && view.Stride.BeforePlant(view.StateTime + leadSeconds);

        private void OnMoved(
            Entity entity,
            Zone zone,
            int oldX,
            int oldY,
            int newX,
            int newY,
            bool forced)
        {
            if (_flatPixelMode)
            {
                if (_packWork.Actor == entity) _packWork = default;
                if (TrackPush(entity, zone, oldX, oldY, newX, newY, forced)) return;
                if (!forced && FollowDefeatedTarget(entity, zone, newX, newY)) return;
                // Both sprite views and actors painted directly on a tile disturb the surface.
                if (!forced && zone == _zone && _presentationVisible && enabled && WorkTerrain)
                    WorkTerrain.TerrainStep(entity, zone, oldX, oldY, newX, newY, this);
                if (entity == _meleeTarget && zone == _zone && (MeleeHold > 0 || _meleeSequence != null) &&
                    (newX != _meleeTargetCell.X || newY != _meleeTargetCell.Y))
                    BeginState(_meleeActor, EntityVisualState.Idle, 0f);
                if (TryFlatEventView(entity, zone, false, out var flatView))
                    MoveFlatView(flatView, oldX, oldY, newX, newY, forced);
                else if (entity != null && _zone == zone && _presentationVisible && enabled)
                    TileActorMoved?.Invoke(entity, zone, oldX, oldY, newX, newY, forced);
                return;
            }
            if (!ReferenceEquals(zone, _zone) || entity == null) return;
            if (!_views.TryGetValue(entity, out EntityView view)) return;

            view.CellX = newX;
            view.CellY = newY;
            view.Facing = entity.GetPart<RenderPart>()?.VisualFacing ?? view.Facing;
            view.MoveStart = oldX >= 0 && oldY >= 0
                ? CellAnchor(oldX, oldY)
                : view.RootTransform.position;
            view.MoveEnd = CellAnchor(newX, newY);
            if (!forced && oldX >= 0 && oldY >= 0 && Mathf.Abs(oldX-newX) <= 1 && Mathf.Abs(oldY-newY) <= 1)
            {
                StartStride(view, view.MoveStart);
                UpdateSortingDepth(view);
                return;
            }
            view.Stride = default;
            view.StateDuration = view.Asset.Definition.GetDuration(EntityVisualState.Walk)
                * (forced ? 0.8f : 1f);
            BeginState(view, EntityVisualState.Walk, view.StateDuration);
            UpdateSortingDepth(view);
        }

        private void OnAttack(Entity attacker, Entity defender, Zone zone)
        {
            if (_flatPixelMode)
            {
                if (TryFlatEventView(attacker, zone, false, out var flatView))
                {
                    flatView.Facing = attacker.GetPart<RenderPart>().VisualFacing;
                    SetFlatFacing(flatView);
                    // Charging Strike still emits the ordinary attack event for other observers.
                    if (_meleeSequence?.Ability == MeleeAbility.ChargingStrike && _meleeTime == 0 &&
                        _meleeTarget == defender && _meleeActor == flatView) return;
                    if (!TryStartMeleeSwing(attacker, defender, zone, flatView))
                        RequestFlatReaction(flatView, EntityVisualState.Attack);
                }
                return;
            }
            if (!ReferenceEquals(zone, _zone) || attacker == null) return;
            if (!_views.TryGetValue(attacker, out EntityView view) || view.Dying) return;

            view.Facing = attacker.GetPart<RenderPart>()?.VisualFacing ?? view.Facing;
            Cell source = zone?.GetEntityCell(attacker);
            Cell target = zone?.GetEntityCell(defender);
            if (source != null && target != null)
            {
                Vector2 delta = new Vector2(target.X - source.X, target.Y - source.Y);
                view.AttackDirection = delta.sqrMagnitude > 0f ? delta.normalized : Vector2.zero;
            }
            else
            {
                view.AttackDirection = Vector2.zero;
            }
            BeginState(view, EntityVisualState.Attack,
                view.Asset.Definition.GetDuration(EntityVisualState.Attack));
        }

        private void OnDamage(Entity target, Entity source, Zone zone, int amount, bool lethal)
        {
            if (_flatPixelMode)
            {
                if (amount > 0 && _meleeTime == 0 && zone == _zone && PushFor(target) is { } push &&
                    source == _meleeSequence.Actor)
                {
                    CatchPushDamage(push, lethal);
                    return;
                }
                if (amount > 0 && _meleeSequence?.Sweep != null && source == _meleeSequence.Actor && zone == _zone)
                    CatchSweepHit(target, lethal);
                if (amount > 0 && _meleeTarget != null && _meleeTarget == target && _meleeActor.Entity == source && zone == _zone)
                {
                    // Backstab and Charging Strike resolve a bonus inside a child damage
                    // scope after the direct roll. Match only that committed loss.
                    if (_meleeSequence is { Ability: MeleeAbility.Backstab or MeleeAbility.ChargingStrike, Count: 1 } &&
                        MeleeStrikeScope.Current.Origin == MeleeStrikeOrigin.BonusDamage &&
                        MeleeStrikeScope.Current.ParentStrikeId == _meleeSequence[0].Provenance.StrikeId)
                        _meleeSequence.FlankStrikeId = MeleeStrikeScope.Current.StrikeId;
                    if (lethal && _meleeSequence?.Ability == MeleeAbility.FollowThrough)
                        RememberVictim(target, _meleeTargetCell, MeleeBeat.ImpactTime(MeleeAbility.FollowThrough, 0));
                    _meleeHit = true;
                    if (MeleeHold > 0) _meleeActor.StateDuration = _meleeVisual.Duration * (1 + MeleeHold);
                    if (WorkTerrain) WorkTerrain.HoldMeleeHit(target, _meleeTargetCell, lethal);
                    if (_meleeLoss == 0) LocateMeleeEntry();
                }
                if (amount > 0 && _packWork.Actor == target) _packWork = default;
                if (amount > 0 && _meleeActor != null && _meleeActor.Entity == target)
                {
                    // An already confirmed empty-hand blow needs its usual
                    // directional contact before the lizard's reply. Ending
                    // it here substitutes a sideways attack at the last facing.
                    if (!lethal && _meleeHit && _meleeTime==0 && _meleeSequence==null &&
                        _meleeVisual.Motion==ToolFieldGuide.MeleeMotion.UnarmedStrike &&
                        source==_meleeTarget && WorkTerrain && WorkTerrain.HoldSunReply(source,target,zone))
                    {
                        _meleeActor.PendingReaction=EntityVisualState.Hurt;
                        _meleeActor.HasPendingReaction=true;
                        _replyAfterContact=true;
                        return;
                    }
                    EndMeleeSwing();
                }
                if (amount > 0 && TryFlatEventView(target, zone, lethal, out var flatView))
                {
                    if (!lethal && EntityVisualHooks.PeriodicCause == "poison" &&
                        flatView.IsMoving && !flatView.ForcedIdle &&
                        BeatingCompositionPlan.IsWildernessZone(zone.ZoneID))
                        HurtDuringStep(flatView);
                    else
                        RequestFlatReaction(flatView, EntityVisualState.Hurt);
                }
                return;
            }
            if (!ReferenceEquals(zone, _zone) || target == null || amount <= 0) return;
            if (!_views.TryGetValue(target, out EntityView view) || view.Dying) return;
            BeginState(view, EntityVisualState.Hurt,
                view.Asset.Definition.GetDuration(EntityVisualState.Hurt));
        }

        private void OnCast(Entity caster, Zone zone, string spellID,
            int sourceX, int sourceY, int targetX, int targetY, float duration)
        {
            if (_flatPixelMode)
            {
                // No casting pose was authored; do not misrepresent it as melee.
                if (TryFlatEventView(caster, zone, false, out var flatView))
                {
                    var cell = zone.GetEntityCell(caster);
                    flatView.CellX = cell.X; flatView.CellY = cell.Y;
                    flatView.RootTransform.position = CellAnchor(cell.X, cell.Y,flatView.Entity);
                    flatView.Facing = caster.GetPart<RenderPart>().VisualFacing;
                    flatView.HasPendingReaction = false;
                    BeginState(flatView, EntityVisualState.Idle, 0f);
                    UpdateSortingDepth(flatView);
                }
                return;
            }
            if (!_presentationVisible || !ReferenceEquals(zone, _zone) || caster == null) return;
            if (!_views.TryGetValue(caster, out EntityView view) || view.Dying) return;
            Cell source = zone.GetCell(sourceX, sourceY);
            if (source == null || !source.IsVisible || !source.Explored) return;
            view.Facing = caster.GetPart<RenderPart>()?.VisualFacing ?? view.Facing;
            BeginState(view, EntityVisualState.Cast, Mathf.Clamp(duration, 0.01f, 2f));
            TickCast(view);
        }

        private void OnDeath(Entity target, Entity killer, Zone zone, int x, int y)
        {
            if (_flatPixelMode)
            {
                // Native death emits while the dead owner is still in its cell.
                var fall = zone == _zone ? FallFor(target) : null;
                if (fall != null) CommitFall(fall);
                if (zone == _zone && PushFor(target) is { Lethal: true } push) RecordPushDrops(push);
                if (_meleeHit && target == _meleeTarget && zone == _zone)
                    _meleeDeath = true;
                else if (target != null && zone != null && zone == _zone && _presentationVisible &&
                    (target.HasTag("Creature") || target.HasTag("Player")) &&
                    zone.GetEntityCell(target) is { Explored: true, IsVisible: true } deathCell &&
                    deathCell.GetTopVisibleObject() == target && MeleeImpact.Surface(target) == ThrustMaterial.Flesh)
                    Bloodstain.Add(deathCell, fall?.Art.Style switch
                    {
                        DeathStyle.Burn => 0x372222,
                        DeathStyle.Freeze => 0x416476,
                        DeathStyle.Dissolve => 0x59672a,
                        DeathStyle.Poison => 0x552036,
                        _ => MeleeImpact.Blood(target.GetTag("BloodColor", "&r"))
                    }, fall?.Art.Style == DeathStyle.Poison ? 2 : 5, 0);
                if (!TryFlatEventView(target, zone, true, out var flatView)
                    || !TryFlatOwnerAt(target, x, y, true, out _)) return;
                flatView.CellX = x; flatView.CellY = y;
                flatView.RootTransform.position = CellAnchor(x, y,flatView.Entity);
                flatView.HasPendingReaction = false;
                BeginState(flatView, fall?.Spell != null ? EntityVisualState.Idle : EntityVisualState.Hurt, DeathDuration);
                flatView.Dying = true;
                flatView.Shadow.enabled = false;
                // BeginState resets the local pose. Restore the launch cell
                // before the first render of a lethal throw.
                if (_meleeSequence?.Pushes != null) DrawPushedActor(flatView);
                UpdateSortingDepth(flatView);
                return;
            }
            if (!ReferenceEquals(zone, _zone) || target == null) return;
            if (!_views.TryGetValue(target, out EntityView view)) return;
            view.CellX = x;
            view.CellY = y;
            view.RootTransform.position = CellAnchor(x, y);
            view.State = EntityVisualState.Hurt;
            view.StateTime = 0f;
            view.StateDuration = DeathDuration;
            view.Dying = true;
            UpdateSortingDepth(view);
        }

        // A turn can resolve after Update. Match the initial sprite write
        // as well as later samples so Hurt cannot flash before a landing.
        private bool WaitingForDesertContact(EntityView view) =>
            view.State == EntityVisualState.Hurt && view.Flat && !view.Dying && WorkTerrain &&
            WorkTerrain.WaitingForDesertImpact(view.Entity, _zone.GetEntityCell(view.Entity));

        private void BeginState(EntityView view, EntityVisualState state, float duration)
        {
            ReleaseLight(view);
            if (view == _worker) EndWork();
            if (view == _meleeActor) EndMeleeSwing();
            ReleaseWalkingFooting(view);
            if (state != EntityVisualState.Walk) view.Stride = default;
            if (view.Lids && view.Lids.enabled)
            {
                view.Lids.enabled=false;
                view.BlinkTime=3.1f+view.IdlePhase*2.7f;
            }
            view.State = state;
            view.StateTime = 0f;
            view.StairPan = null;
            view.OnFlight = false;
            view.ApproachSide = false;
            view.SideFlight = false;
            view.FaceStairs = false;
            view.WalkingHurtUntil = 0f;
            view.StateDuration = duration;
            view.BodyTransform.localPosition = Vector3.zero;
            view.Body.enabled = true;
            if (view.Flat) UpdateFlatContactShadow(view);
            else view.Shadow.enabled = _shadowSprite != null;
            if (view.Flat)
            {
                view.ForcedIdle = false;
                view.Body.sprite = WaitingForDesertContact(view)
                    ? InjuredFrame(view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0), LimbSilhouette.Missing(view.Entity))
                    : view.Asset.GetFrame(state, view.Facing, 0);
                SetFlatFacing(view);
            }
            ApplyBodyColor(view, false);
        }

        private static int FrameForNormalized(
            EntityView view,
            EntityVisualState state,
            float normalized)
        {
            int count = view.Asset.GetFrameCount(state);
            return Mathf.Min(count - 1, Mathf.FloorToInt(Mathf.Clamp01(normalized) * count));
        }

        private Color ResolveTint(Entity entity, int x, int y)
        {
            return _tintProvider != null ? _tintProvider(entity, x, y) : Color.white;
        }

        private static void ApplyBodyColor(EntityView view, bool flash)
        {
            view.Body.color = view.Flat ? Color.white : flash
                ? Color.Lerp(view.LightTint, new Color(1f, 0.48f, 0.38f, 1f), 0.68f)
                : view.LightTint;
        }

        private void SetViewVisible(EntityView view, bool visible)
        {
            if (view.Root.activeSelf != visible) view.Root.SetActive(visible);
            if (!visible) return;
            if (!view.Body.enabled) view.Body.enabled = true;
            if (view.Flat) UpdateFlatContactShadow(view);
            else view.Shadow.enabled = _shadowSprite != null;
        }

        private Vector3 CellAnchor(int x, int zoneY, Entity owner=null)
        {
            int tileY = Zone.Height - 1 - zoneY;
            float lift=owner!=null && _zone?.UpperLayout!=null
                ? ArchwayArt.FootHeight(_zone.GetEntityCell(owner))/16f : 0;
            if (_worldTilemap == null)
                return new Vector3(x + 0.5f, tileY+lift, -zoneY * 0.001f);

            var cell = new Vector3Int(x, tileY, 0);
            Vector3 origin = _worldTilemap.CellToWorld(cell);
            // Actor pivots are bottom-center, unlike tile sprites' center anchors.
            Vector3 horizontalStep = _worldTilemap.CellToWorld(cell + Vector3Int.right) - origin;
            Vector3 anchor = origin + horizontalStep * 0.5f + Vector3.up*lift;
            anchor.z = -zoneY * 0.001f;
            return anchor;
        }

        private void UpdateSortingDepth(EntityView view)
        {
            int order=view.Flat && _zone?.UpperLayout!=null && ArchwayArt.BehindBank(_zone.GetEntityCell(view.Entity))
                ? LowBankOrder : BodySortingOrder;
            if(view.Body.sortingOrder!=order) view.Body.sortingOrder=order;
            if(view.Lids && view.Lids.sortingOrder!=order+1) view.Lids.sortingOrder=order+1;
            Vector3 position = view.RootTransform.position;
            float depth = -view.CellY * 0.001f;
            if (position.z == depth) return;
            position.z = depth;
            view.RootTransform.position = position;
        }

        private static float PixelSnap(float value)
        {
            return Mathf.Round(value * PixelsPerWorldUnit) / PixelsPerWorldUnit;
        }

        private static Vector3 PixelSnap(Vector3 value)
        {
            value.x = PixelSnap(value.x);
            value.y = PixelSnap(value.y);
            return value;
        }

        private static float StablePhase(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                if (value != null)
                {
                    for (int i = 0; i < value.Length; i++)
                        hash = (hash ^ value[i]) * 16777619;
                }
                return (hash & 1023) / 1024f;
            }
        }

        private void OnDisable()
        {
            _packWork = default;
            if (!_flatPixelMode) return;
            _flatResumeOwners.Clear();
            foreach (var view in _views.Values)
                if (!view.Dying) _flatResumeOwners.Add(view.Entity);
            ClearViews();
        }

        private void OnEnable()
        {
            if (!_initialized || !_flatPixelMode) return;
            if (!FlatPixelFallbackCatalog.IsCurrentGraph(_zone))
            {
                _flatResumeOwners.Clear();
                _flatRepaintCells.Clear();
                return;
            }
            // Rediscover only the current cells of previously tracked owners.
            // Component re-enable does not need a whole-zone scan or refresh.
            for (int i = 0; i < _flatResumeOwners.Count; i++)
            {
                var cell = _zone?.GetEntityCell(_flatResumeOwners[i]);
                if (cell != null) QueueFlatRepaint(cell.X, cell.Y);
            }
            _flatResumeOwners.Clear();
            FlushFlatRepaints();
        }

        private static void DestroyOwned(UnityEngine.Object owned)
        {
            if (owned == null) return;
            if (Application.isPlaying) Destroy(owned); else DestroyImmediate(owned);
        }

        private void OnDestroy()
        {
            EntityVisualHooks.ToolCallback -= OnTool;
            EntityVisualHooks.PumpCallback -= OnPump;
            DisposeWork();
            foreach (var held in _heldVictims) if (held.Plane) DestroyOwned(held.Plane.gameObject);
            _heldVictims.Clear();
            _landingSheet?.Dispose();
            if (_slamLanding) DestroyOwned(_slamLanding.gameObject);
            EntityVisualHooks.MovedCallback -= OnMoved;
            EntityVisualHooks.SlipCallback -= OnSlip;
            EntityVisualHooks.AttackCallback -= OnAttack;
            EntityVisualHooks.WeaponHitCallback -= OnWeaponHit;
            EntityVisualHooks.MeleeSequenceCallback -= OnMeleeSequence;
            EntityVisualHooks.CastCallback -= OnCast;
            EntityVisualHooks.DamageCallback -= OnDamage;
            EntityVisualHooks.DismemberCallback -= OnDismember;
            EntityVisualHooks.FatalHitCallback -= OnFatalHit;
            EntityVisualHooks.DeathCallback -= OnDeath;

            ClearViews();
            _filaments?.Dispose();
            _lace?.Dispose();
            _mycelium?.Dispose();
            _criticals?.Dispose();
            DisposeLosses();
            _woundArt?.Dispose();
            foreach (var f in _falls) { f.Art.Dispose(); DestroyOwned(f.Plane.gameObject); }
            _falls.Clear();
            while (_pool.Count > 0) DestroyOwned(_pool.Pop().Root);
            _meleeBody?.Dispose();
            _northPeat?.Dispose();
            _northOpening?.Dispose();
            _northPeatChop?.Dispose();
            _northOpeningChop?.Dispose();
            _peatCombat?.Dispose();
            _openingCombat?.Dispose();
            _peatChop?.Dispose();
            _openingChop?.Dispose();
            _peatFigures?.Dispose();
            _garland?.Dispose();
            foreach (var bodies in villageBodies.Values) bodies.Dispose();
            villageBodies.Clear();
            _peatFigures = null;
            _walkingBlink?.Dispose();
            _flatMotionCatalog?.Dispose();
            _flatMotionCatalog = null;
            _flatPatchbearerMotionCatalog?.Dispose();
            _flatPatchbearerMotionCatalog = null;
            DestroyOwned(_groveBodyMaterial);
            DestroyOwned(_flatMaterial);
            DestroyOwned(_sharedMaterial);
        }
    }
}
