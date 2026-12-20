using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private EntityView _meleeActor;
        private Cell _meleeTargetCell;
        private ToolFieldGuide.MeleeWeaponVisual _meleeVisual;
        private float _meleeTime;
        private int _meleeX, _meleeY, _meleeFacing;
        private bool _meleePreviousFlip;
        private Entity _meleeTarget;
        private bool _meleeHit, _meleeMetal, _meleeNorth;
        private WorldAudioPlayer _meleeAudio;
        private WorldAudioCue? _swingCue, _impactCue;
        private WorldAudioLibrary.Entry _hatchetRelease;
        private float MeleeHold => _meleeHit ? MeleeImpact.HoldExtension(_meleeVisual, _impactMaterial) : 0;
        private float _meleePan;
        private ThrustMaterial _impactMaterial;
        private MeleeImpact _impactPose;
        private Vector2 _impactDirection;
        private Vector2Int _impactBase;
        private bool _thrustDraw;
        private int _impactBlood;
        private MeleeTargetBody _meleeBody;
        private EntityView _meleeReceiver;

        private void LocateMeleeEntry()
        {
            if (!_meleeVisual.HasContactPose) return;
            Vector2 entry;
            if (_views.TryGetValue(_meleeTarget, out var view) && view.Flat && view.Body.enabled)
            {
                var idle = view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0);
                _meleeBody ??= new MeleeTargetBody(tile: false);
                if (!_meleeBody.Prepare(idle, _impactDirection, view.Body.flipX, _meleeVisual.IsOverhead)) return;
                _meleeReceiver = view;
                entry = _meleeBody.Entry;
            }
            else if (!WorkTerrain || !WorkTerrain.TryMeleeEntry(_meleeTarget, _meleeTargetCell,
                    _impactDirection, _meleeVisual.IsOverhead, out entry)) return;
            _meleeX = _impactBase.x + Mathf.RoundToInt(entry.x * _meleeFacing);
            _meleeY = _impactBase.y + Mathf.RoundToInt(entry.y);
        }

        private bool BendMeleeReceiver(EntityView view)
        {
            if (view != _meleeReceiver || !_impactPose.Active || BeforeMeleeContact) return false;
            // The standard Hurt clock may already have ended during the pull.
            // Keep its idle pose braced until the point is clear, but never
            // replace another action or follow an actor into a different cell.
            if (!view.Dying && view.State != EntityVisualState.Idle && view.State != EntityVisualState.Hurt)
                return false;
            _meleeBody.Bend(_impactPose, view.Dying ? Mathf.InverseLerp(_impactPose.Clear, 1, _impactPose.Progress) : 0);
            view.Body.sprite = _meleeBody.Frame;
            if (view.Lids) view.Lids.enabled = false;
            var tint = Color.Lerp(Color.white, new Color(1, .32f, .22f), _impactPose.Flash);
            tint.a = view.Body.color.a;
            view.Body.color = tint;
            return true;
        }

        private bool BeforeMeleeContact => _meleeTarget != null &&
            _meleeTime < _meleeVisual.Duration * _meleeVisual.Contact;

        internal bool WaitingForMeleeContact(Entity target, Cell cell)
            => _meleeHit && target == _meleeTarget && cell == _meleeTargetCell && BeforeMeleeContact;

        internal bool WaitingForMeleeMiss(int x, int y)
            => !_meleeHit && BeforeMeleeContact && _meleeTargetCell.X == x && _meleeTargetCell.Y == y;

        internal bool QueueMeleeAudio(WorldAudioCombatReceipt receipt, WorldAudioPlayer player, float pan)
        {
            var attempt = receipt.Attempt;
            if (!BeforeMeleeContact || attempt.Attacker != _meleeActor.Entity || attempt.Defender != _meleeTarget
                || attempt.Zone != _zone || receipt.IsDefense) return false;
            // Secondary natural attacks may follow in the same turn. Keep
            // the overhead weapon's audio if its cue is already queued.
            if (_meleeVisual.IsOverhead && attempt.Family == WorldAudioCombatFamily.Natural &&
                (receipt.IsImpact ? _impactCue.HasValue : _swingCue.HasValue)) return true;
            _meleeAudio = player;
            _meleePan = pan;
            if (receipt.IsImpact) _impactCue = receipt.Cue;
            else _swingCue = receipt.Cue;
            return true;
        }

        private Vector2 MeleeRecoil(float u)
        {
            if (_impactPose.Active) return _impactPose.Shift;
            var kick = ToolFieldGuide.WorkArt.MeleeKick(new Vector2(_meleeX, _meleeY), _meleeVisual, u);
            kick.x *= _meleeFacing;
            return kick;
        }

        private void AdvanceMeleeContact(float delta)
        {
            _meleeTime += delta;
            if (!_meleeTargetCell.IsVisible || !_meleeTargetCell.Explored) return;
            float elapsed = _meleeTime / _meleeVisual.Duration;
            if (_meleeVisual.HasContactPose && _meleeHit)
                _impactPose = new MeleeImpact(elapsed, _impactDirection, _meleeNorth, _impactMaterial,
                    _impactBlood, _meleeVisual, MeleeHold);
            float u = _impactPose.Active ? _impactPose.Progress : Mathf.Clamp01(elapsed);
            if (_swingCue.HasValue && u >= _meleeVisual.Contact - (_meleeVisual.IsSpear ? .20f : .16f))
            {
                if (_meleeVisual.IsThrust) _meleeAudio.TryPlayThrustRush(_swingCue.Value, _meleePan, _meleeVisual.IsSpear);
                else _meleeAudio.TryPlayCombat(_swingCue.Value, _meleePan);
                _swingCue = null;
            }
            if (_impactCue.HasValue && !BeforeMeleeContact)
            {
                if (_meleeVisual.IsThrust && _meleeHit)
                    _thrustDraw = _meleeAudio.TryPlayThrustHit(_impactCue.Value, _meleePan, _impactMaterial, _meleeVisual.IsSpear);
                else if (MeleeHold > 0)
                    _hatchetRelease = _meleeAudio.PlayHatchetHit(_impactCue.Value, _meleePan, _impactMaterial);
                else if (_meleeVisual.IsOverhead && _meleeHit)
                    _meleeAudio.TryPlayOverheadHit(_impactCue.Value, _meleePan, _impactMaterial,
                        _meleeVisual.Motion == ToolFieldGuide.MeleeMotion.HammerSmash);
                else _meleeAudio.TryPlayCombat(_impactCue.Value, _meleePan);
                _impactCue = null;
            }
            if (_hatchetRelease != null && u >= _impactPose.Push)
            {
                if (u < _impactPose.Clear) _meleeAudio.TryPlayHatchetRelease(_hatchetRelease, _meleePan);
                _hatchetRelease = null;
            }
            if (_thrustDraw && u >= _impactPose.Pull)
            {
                if (u < _impactPose.Guard) _meleeAudio.TryPlayThrustDraw(_meleePan, _impactMaterial, _meleeVisual.IsSpear);
                _thrustDraw = false;
            }
            if (_meleeHit && WorkTerrain) WorkTerrain.AdvanceMeleeHit(MeleeRecoil(u), u, _meleeVisual.Contact, _impactPose);
        }

        private PeatWorksFigures.MeleeBodies _peatCombat, _openingCombat, _northPeat, _northOpening;
        private PeatWorksFigures.HatchetBodies _northPeatChop, _northOpeningChop;
        private PeatWorksFigures.HatchetBodies _peatChop, _openingChop;

        public bool IsMeleeSwingActive => _meleeActor != null;
        public string ActiveMeleeWeaponKey => _meleeActor != null ? _meleeVisual.Key : null;

        private void EnsureWorkPlanes(EntityView owner)
        {
            if (_work != null) return;
            _workBack = CreateWorkPlane("Tool worksite", owner);
            _workFront = CreateWorkPlane("Tool action", owner);
            _work = new ToolFieldGuide.WorkArt
            {
                back = new ToolFieldGuide.Sheet(_workBack),
                front = new ToolFieldGuide.Sheet(_workFront)
            };
        }

        private SpriteRenderer CreateWorkPlane(string label, EntityView owner)
        {
            var plane = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            // A carried flame only paints the front. Leave each plane hidden
            // until its first real work frame supplies pixels and a position.
            plane.enabled = false;
            plane.transform.SetParent(transform, false);
            plane.gameObject.layer = owner.Body.gameObject.layer;
            plane.sharedMaterial = owner.Body.sharedMaterial;
            return plane;
        }

        private static Entity ResolvePrimaryMeleeWeapon(Entity attacker)
        {
            if (attacker == null) return null;
            var body = attacker.GetPart<Body>();
            if (body != null)
            {
                var attacks = CombatSystem.PreviewHandAttacks(attacker);
                Entity firstNatural = null;
                for (int i = 0; i < attacks.Count; i++)
                {
                    var weaponEntity = attacks[i].Weapon?.ParentEntity;
                    if (weaponEntity == null) continue;
                    // Prefer an equipped hand item over a default natural fist behavior
                    bool isEquippedItem = attacks[i].BodyPart?.Equipped == weaponEntity;
                    if (isEquippedItem) return weaponEntity;
                    if (firstNatural == null
                        && !string.Equals(weaponEntity.BlueprintName, "Fist", System.StringComparison.OrdinalIgnoreCase)
                        && (weaponEntity.BlueprintName == null || !weaponEntity.BlueprintName.StartsWith("NaturalWeapon_", System.StringComparison.OrdinalIgnoreCase)))
                        firstNatural = weaponEntity;
                }
                if (firstNatural != null) return firstNatural;
            }
            var inv = attacker.GetPart<InventoryPart>();
            return inv?.GetEquippedWithPart<MeleeWeaponPart>();
        }

        private bool TryStartMeleeSwing(Entity attacker, Entity defender, Zone zone, EntityView view)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled
                || zone != _zone || attacker == null || !attacker.HasTag("Player")
                || defender == null || ReferenceEquals(attacker, defender)) return false;
            if (!defender.HasTag("Creature") && defender.GetStat("Hitpoints") == null) return false;

            Cell targetCell = zone.GetEntityCell(defender);
            if (targetCell == null || targetCell.ParentZone != zone || !targetCell.IsVisible || !targetCell.Explored) return false;
            Cell originCell = zone.GetEntityCell(attacker);
            if (originCell == null || originCell.ParentZone != zone) return false;
            if (Mathf.Abs(originCell.X - targetCell.X) > 2 || Mathf.Abs(originCell.Y - targetCell.Y) > 2) return false;

            var visual = ToolFieldGuide.ResolveMeleeWeapon(ResolvePrimaryMeleeWeapon(attacker));
            EndWork();
            EndMeleeSwing();
            view.CellX = originCell.X;
            view.CellY = originCell.Y;
            view.HasPendingReaction = false;
            BeginState(view, EntityVisualState.Attack, visual.Duration);
            view.RootTransform.position = CellAnchor(originCell.X, originCell.Y, attacker);

            _meleeActor = view;
            _meleeTargetCell = targetCell;
            _meleePreviousFlip = view.Body.flipX;
            _meleeVisual = visual;
            _meleeTarget = defender;
            _meleeNorth = targetCell.X == originCell.X && targetCell.Y == originCell.Y - 1;
            _meleeMetal = defender.HasTag("Metal");
            EnsureWorkPlanes(view);

            Vector3 targetAnchor = CellAnchor(targetCell.X, targetCell.Y);
            if (zone.UpperLayout != null)
                targetAnchor.y += ArchwayArt.FootHeight(targetCell) / PixelsPerWorldUnit;
            Vector3 delta = (targetAnchor - view.RootTransform.position) * PixelsPerWorldUnit;

            bool west = delta.x < 0f || (Mathf.Approximately(delta.x, 0f) && _meleePreviousFlip);
            _meleeFacing = west && !_meleeNorth ? -1 : 1;
            _meleeX = 76 + Mathf.RoundToInt(delta.x * _meleeFacing);
            if (_meleeVisual.HasContactPose)
            {
                _impactDirection = ((Vector2)delta).normalized;
                _impactBase = new Vector2Int(_meleeX, 44 + Mathf.RoundToInt(delta.y));
                _impactMaterial = MeleeImpact.Surface(defender);
                _impactBlood = MeleeImpact.Blood(defender.GetTag("BloodColor", "&r"));
            }
            // Rows are 24px tall and columns only 16px wide. Choose the near
            // face of the body and vary strike height by weapon.
            if (Mathf.Abs(delta.x) > 1f) _meleeX--;
            int height = visual.HitHeight;
            if (targetCell.Y < originCell.Y)
                height = visual.Motion == ToolFieldGuide.MeleeMotion.UnarmedStrike ? 7 : 9;
            if (_meleeNorth && visual.Motion == ToolFieldGuide.MeleeMotion.BluntSwing) height = 11;
            if (targetCell.Y > originCell.Y) height = 15;
            // Fallback for frames with no readable silhouette, or a miss.
            if (visual.IsOverhead)
            {
                height = _meleeNorth ? 18 : 19;
                _meleeX += _meleeNorth ? 2 : Mathf.Abs(delta.x) > 1 ? -1 : 0;
            }
            _meleeY = 44 + Mathf.RoundToInt(delta.y) + height;
            if (_meleeNorth && visual.Motion == ToolFieldGuide.MeleeMotion.UnarmedStrike)
                _meleeX += 3; // Strike beside the hood with the right fist.

            Vector3 origin = view.RootTransform.position - new Vector3(76 * _meleeFacing, 44, 0) / PixelsPerWorldUnit;
            _workBack.transform.position = _workFront.transform.position = origin;
            _workBack.transform.localScale = _workFront.transform.localScale = new Vector3(_meleeFacing, 1, 1);
            // A northward weapon passes behind the hood but in front of the
            // defender. Place the wood midway between their row depths.
            bool betweenActors = _meleeNorth && (visual.IsSpear || visual.IsOverhead);
            if (betweenActors) _workBack.transform.position = origin + Vector3.forward * (delta.z * .5f / PixelsPerWorldUnit);
            _workBack.sortingOrder = view.Body.sortingOrder - (betweenActors ? 0 : 1);
            _workFront.sortingOrder = view.Body.sortingOrder + 2;
            _workBack.color = _workFront.color = Color.white;
            _workBack.enabled = _workFront.enabled = false;
            _meleeTime = 0f;
            return true;
        }

        private void AdvanceMeleeSwing()
        {
            if (_meleeTime >= _meleeActor.StateDuration || _meleeTargetCell == null || !_meleeTargetCell.IsVisible || !_meleeTargetCell.Explored)
            {
                EndMeleeSwing();
                return;
            }

            float u = _impactPose.Active ? _impactPose.Progress : Mathf.Clamp01(_meleeTime / _meleeVisual.Duration);
            var view = _meleeActor;
            _workBack.enabled = _workFront.enabled = true;
            _work.contactSurface = _meleeReceiver != null ? _meleeBody : WorkTerrain ? WorkTerrain.MeleeSurface : null;
            _work.MeleeFrame(_meleeX, _meleeY, _meleeVisual, u, _meleeHit, _meleeMetal, _meleeNorth, _impactPose, _meleeFacing);

            if (view.Lids) view.Lids.enabled = false;
            view.Body.flipX = _meleeFacing < 0;
            bool peat = _peatFigures?.Traveler == view.Asset;
            if (_meleeVisual.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet)
            {
                ref var cache = ref (_meleeNorth
                    ? ref (peat ? ref _northPeatChop : ref _northOpeningChop)
                    : ref (peat ? ref _peatChop : ref _openingChop));
                var bodies = cache ??= new PeatWorksFigures.HatchetBodies(peat, _meleeNorth);
                view.Body.sprite = bodies[_work.chopPose];
            }
            else
            {
                ref var cache = ref (_meleeNorth
                    ? ref (peat ? ref _northPeat : ref _northOpening)
                    : ref (peat ? ref _peatCombat : ref _openingCombat));
                var bodies = cache ??= new PeatWorksFigures.MeleeBodies(peat, _meleeNorth);
                view.Body.sprite = _impactPose.Active && _meleeVisual.IsThrust && !_impactPose.Spear ? bodies.Dagger(_work.meleePhase)
                    : bodies[_meleeVisual.Motion, _work.meleePhase];
            }
            Vector3 step = new Vector3(
                (_work.actorX - 76) * _meleeFacing,
                _work.actorY - 44, 0) / PixelsPerWorldUnit;
            view.BodyTransform.localPosition += step;
            // Recheck the footprint on the displayed terrain after a lunge.
            // The actor's logical cell and the camera stay where they were.
            if (_meleeVisual.HasContactPose && WorkTerrain) WorkTerrain.MoveMeleeFooting(view.CellX, view.CellY, step);
            var shadow = view.Shadow.transform;
            if (shadow.localPosition != ContactShadowOffset + step)
            {
                shadow.localPosition = ContactShadowOffset + step;
                UpdateFlatContactShadow(view);
            }

            float opacity = Mathf.Min(Mathf.Clamp01(u / 0.12f), Mathf.Clamp01((1f - u) / 0.18f));
            _workBack.color = _workFront.color = new Color(1f, 1f, 1f, opacity);
        }

        private void EndMeleeSwing()
        {
            if (_meleeActor == null) return;
            if (_meleeTarget != null)
            {
                _meleeActor.Body.sprite = _meleeActor.Asset.GetFrame(EntityVisualState.Idle, _meleeActor.Facing, 0);
                if (_meleeHit && WorkTerrain) WorkTerrain.ReleaseMeleeHit();
                _meleeAudio = null;
                _swingCue = _impactCue = null;
                _meleeMetal = false;
                _meleeHit = false;
            }
            if (_meleeVisual.HasContactPose && WorkTerrain) WorkTerrain.ReleaseMeleeFooting();
            var receiver = _meleeReceiver;
            if (receiver != null && receiver.Entity == _meleeTarget && receiver.Body.sprite == _meleeBody.Frame)
            {
                var state = receiver.Dying ? EntityVisualState.Hurt : receiver.State;
                receiver.Body.sprite = receiver.Asset.GetFrame(state, receiver.Facing, 0);
                if (!receiver.Dying) receiver.Body.color = Color.white;
            }
            _meleeReceiver = null;
            _meleeTarget = null;
            _impactPose = default;
            _thrustDraw = false;
            _hatchetRelease = null;
            _meleeNorth = false;
            if (_work != null) _work.meleeNorth = false;
            _meleeActor.BodyTransform.localPosition = Vector3.zero;
            _meleeActor.Shadow.transform.localPosition = ContactShadowOffset;
            _meleeActor.Body.flipX = _meleePreviousFlip;
            if (_workBack) _workBack.enabled = false;
            if (_workFront) _workFront.enabled = false;
            _meleeTargetCell = null;
            _meleeActor = null;
            _meleeTime = 0f;
        }
    }
}
