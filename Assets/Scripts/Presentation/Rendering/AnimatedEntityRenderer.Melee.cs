using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private EntityView _meleeActor;
        private bool _replyAfterContact;
        private Cell _meleeTargetCell;
        private ToolFieldGuide.MeleeWeaponVisual _meleeVisual;
        private float _meleeTime;
        private int _meleeX, _meleeY, _meleeFacing;
        private bool _meleePreviousFlip;
        private Entity _meleeTarget;
        private bool _meleeHit, _meleeMetal, _meleeNorth;
        private bool _weaponMissed;
        private StructureHit _structureHit;
        private WorldAudioPlayer _meleeAudio;
        private WorldAudioCue? _swingCue, _impactCue;
        private WorldAudioLibrary.Entry _cutRelease;
        private float MeleeHold => _meleeHit && _meleeSequence == null ? MeleeImpact.HoldExtension(_meleeVisual, _impactMaterial) : 0;
        private float _meleePan;
        private ThrustMaterial _impactMaterial;
        private MeleeImpact _impactPose;
        private Vector2 _impactDirection;
        private Vector2Int _impactBase;
        private bool _thrustDraw;
        private int _impactBlood;
        private MeleeTargetBody _meleeBody;
        private EntityView _meleeReceiver;
        private LimbRegion _meleeLoss, _priorLoss;
        private CriticalTake _meleeCritical;
        private bool _meleeDeath, _meleeSpilled;

        private void LocateMeleeEntry()
        {
            bool high = _meleeSequence == null ? _meleeVisual.AimsHigh(_impactDirection)
                : MeleeBeat.AimsHigh(_meleeSequence.Ability, _impactDirection);
            Vector2 entry;
            if (_views.TryGetValue(_meleeTarget, out var view) && view.Flat && view.Body.enabled)
            {
                var idle = view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0);
                _meleeBody ??= new MeleeTargetBody(tile: false);
                if (!_meleeBody.Prepare(InjuredFrame(idle, _priorLoss), _impactDirection, view.Body.flipX, high)) return;
                _meleeReceiver = view;
                entry = _meleeBody.Entry;
            }
            else if (!WorkTerrain || !WorkTerrain.TryMeleeEntry(_meleeTarget, _meleeTargetCell,
                    _impactDirection, high, out entry)) return;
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
            _meleeBody.Bend(_impactPose, view.Dying && (_meleeSequence == null || _meleeBeat.Last)
                ? Mathf.InverseLerp(_impactPose.Clear, 1, _impactPose.Progress) : 0);
            view.Body.sprite = _meleeBody.Frame;
            if (view.Lids) view.Lids.enabled = false;
            var tint = Color.Lerp(Color.white, new Color(1, .32f, .22f), _impactPose.Flash);
            tint.a = view.Body.color.a;
            view.Body.color = tint;
            return true;
        }

        private bool BeforeMeleeContact => _meleeTarget != null && _structureHit == StructureHit.None &&
            _meleeTime < (_meleeSequence != null ? FirstSkillContact(false) : _meleeVisual.Duration * _meleeVisual.Contact);

        internal bool WaitingForMeleeContact(Entity target, Cell cell)
            => target == _meleeTarget && cell == _meleeTargetCell &&
                (_meleeHit && BeforeMeleeContact ||
                    _meleeSequence is { Ability: MeleeAbility.EnGarde or MeleeAbility.Berserk } stance &&
                    _meleeTime < MeleeBeat.ImpactTime(stance.Ability, 0))
                || WaitingForSweep(target, cell) || WaitingForPush(target, cell);

        void OnWeaponHit(Entity attacker, Entity target, Zone zone, Entity weapon, bool critical)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled ||
                zone == null || zone != _zone || SpellFxSettings.Mode == SpellFxMode.Off ||
                attacker == null || target == null || weapon == null) return;
            var kind = target.HasTag("Creature") ? MyceliumGraft.Read(weapon) : MyceliumKind.None;
            critical = critical && (target.HasTag("Creature") || target.HasTag("Player")) &&
                weapon != attacker && weapon.GetPart<MeleeWeaponPart>() != null &&
                ToolFieldGuide.ResolveMeleeWeapon(weapon).Motion != ToolFieldGuide.MeleeMotion.UnarmedStrike;
            if (!critical && kind == MyceliumKind.None) return;
            var from = zone.GetEntityCell(attacker);
            var to = zone.GetEntityCell(target);
            if (from == null || to == null || from == to || !from.ShowsOccupant(attacker) ||
                !to.ShowsOccupant(target) || from.GetTopVisibleObject() != attacker ||
                to.GetTopVisibleObject() != target) return;
            var strike = MeleeStrikeScope.Current;
            if (kind != MyceliumKind.None)
            {
                _mycelium ??= new MyceliumStrikeArt(this);
                _mycelium.Queue(target, from, to, kind, strike);
            }
            if (!critical) return;
            _criticals ??= new CriticalStrikeArt(this);
            var take = _criticals.Queue(target, from, to, strike.StrikeId);
            if (_meleeActor?.Entity != attacker || _meleeTime != 0 ||
                _meleeTarget != target || _meleeTargetCell != to) return;
            // Record appends the result just after this callback. Only the
            // corresponding beat of a multi-hit skill should bend further.
            if (_meleeSequence == null) _meleeCritical = take;
            else if (_meleeSequence.Sweep == null && _meleeSequence.Count < _skillEvents.Length)
                _skillEvents[_meleeSequence.Count].Critical = take;
        }

        // Use the sampled body surface after LocateMeleeEntry. Secondary
        // targets of a sweep have their own contact cell and direction.
        internal Vector2 MeleeContactOffset(Entity target, Cell at, Vector2 direction)
        {
            if (_meleeTarget == target && _meleeTargetCell == at && _meleeHit)
                return new Vector2((_meleeX-_impactBase.x)*_meleeFacing, 12-(_meleeY-_impactBase.y));
            return -direction*5;
        }

        internal bool WaitingForMeleeMiss(int x, int y)
            => _meleeSequence?.Sweep != null ? WaitingForSweep(null, _zone.GetCell(x, y), miss: true)
                : _meleeTargetCell != null && _meleeTargetCell.X == x && _meleeTargetCell.Y == y &&
                (_meleeSequence != null ? _meleeTime < FirstSkillContact(true) : !_meleeHit && BeforeMeleeContact);

        internal bool QueueMeleeAudio(WorldAudioCombatReceipt receipt, WorldAudioPlayer player, float pan)
        {
            var attempt = receipt.Attempt;
            if (receipt.IsImpact && WorkTerrain && WorkTerrain.QueueDesertImpact(receipt, player, pan)) return true;
            if (_meleeSequence != null) return QueueSkillAudio(receipt, player, pan);
            if (!BeforeMeleeContact || attempt.Attacker != _meleeActor.Entity || attempt.Defender != _meleeTarget
                || attempt.Zone != _zone || receipt.IsDefense) return false;
            // Secondary natural attacks may follow in the same turn. Keep
            // the primary weapon's audio if its cue is already queued.
            if (!_meleeVisual.IsThrust && attempt.Family == WorldAudioCombatFamily.Natural &&
                (receipt.IsImpact ? _impactCue.HasValue : _swingCue.HasValue)) return true;
            _meleeAudio = player;
            _meleePan = pan;
            if (receipt.IsImpact)
            {
                // Damage is reported per victim. When only the fist connected,
                // keep its feedback but let the missed weapon swing through.
                _weaponMissed = !_meleeVisual.IsThrust && _meleeVisual.Motion != ToolFieldGuide.MeleeMotion.UnarmedStrike
                    && _meleeVisual.Geometry != ToolFieldGuide.MeleeGeometry.Hatchet && attempt.Family == WorldAudioCombatFamily.Natural;
                _impactCue = receipt.Cue;
            }
            else _swingCue = receipt.Cue;
            return true;
        }

        private void AdvanceMeleeContact(float delta)
        {
            _meleeTime += delta;
            if (!_meleeTargetCell.IsVisible || !_meleeTargetCell.Explored) return;
            if (_meleeSequence != null)
            {
                AdvanceMeleeSequence();
                return;
            }
            float elapsed = _meleeTime / _meleeVisual.Duration;
            if (_meleeHit)
                _impactPose = new MeleeImpact(elapsed, _impactDirection, _meleeNorth, _impactMaterial,
                    _impactBlood, _meleeVisual, MeleeHold, _meleeLoss, _meleeCritical);
            float u = _impactPose.Active ? _impactPose.Progress : Mathf.Clamp01(elapsed);
            if (_meleeHit && !_meleeSpilled && _impactMaterial == ThrustMaterial.Flesh &&
                u >= (_meleeVisual.IsKnife ? _impactPose.Clear : _impactPose.Pull))
            {
                _meleeSpilled = true;
                if (_meleeDeath)
                    Bloodstain.Add(_meleeTargetCell, _impactBlood, 5, 0);
                else if (!_weaponMissed && _meleeLoss == 0 && (_meleeVisual.IsKnife || _meleeVisual.IsSword))
                    Bloodstain.Add(_meleeTargetCell, _impactBlood, 1, _meleeFacing * (_meleeVisual.IsKnife ? -4 : 4));
            }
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
                else if (MeleeHold > 0 || _meleeVisual.IsSword && _meleeHit && !_weaponMissed)
                    _cutRelease = _meleeAudio.PlayCutHit(_impactCue.Value, _meleePan, _impactMaterial);
                else if (_meleeVisual.IsOverhead && _meleeHit && !_weaponMissed)
                    _meleeAudio.TryPlayOverheadHit(_impactCue.Value, _meleePan, _impactMaterial,
                        _meleeVisual.Motion == ToolFieldGuide.MeleeMotion.HammerSmash);
                else _meleeAudio.TryPlayCombat(_impactCue.Value, _meleePan);
                _impactCue = null;
            }
            if (_cutRelease != null && u >= (_meleeVisual.IsSword ? _impactPose.Pull : _impactPose.Push))
            {
                if (u < _impactPose.Clear) _meleeAudio.TryPlayCutRelease(_cutRelease, _meleePan);
                _cutRelease = null;
            }
            if (_thrustDraw && u >= _impactPose.Pull)
            {
                if (u < _impactPose.Guard) _meleeAudio.TryPlayThrustDraw(_meleePan, _impactMaterial, _meleeVisual.IsSpear);
                _thrustDraw = false;
            }
            if (_meleeHit && WorkTerrain) WorkTerrain.AdvanceMeleeHit(_impactPose.Shift, u, _meleeVisual.Contact, _impactPose);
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
            plane.sharedMaterial = owner.Flat ? _flatMaterial : owner.Body.sharedMaterial;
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

        internal void StrikeSurface(Entity attacker, Entity target, Zone zone, Cell face, bool broken)
        {
            if (!_flatPixelMode || _meleeSequence != null || face == null ||
                !TryFlatEventView(attacker, zone, false, out var view) ||
                !StartTargetSwing(attacker, target, zone, view, null, face)) return;

            _structureHit = target.BlueprintName == "TentWall"
                ? broken ? StructureHit.Tear : StructureHit.Snag
                : broken ? StructureHit.Break : StructureHit.Chip;
            // Aim at the face nearest the fist, well inside its footprint.
            if (face.X != view.CellX) _meleeX -= 5;
            if (face.Y < view.CellY) _meleeY = 44 + 24 + 3;
            // Down-screen the projected top starts immediately below our
            // sandals. Use that seam, or a fist would plant in the wall.
            else if (face.Y > view.CellY) _meleeY = 43;
            // The opening is already live. Meet it on the contact pose and
            // finish the recoil without resurrecting a wall over the rubble.
            if (broken)
            {
                _meleeTime = view.StateTime = _meleeVisual.Duration * _meleeVisual.Contact;
                AdvanceMeleeSwing();
            }
            else
            {
                // Input may arrive after the body update. Hold the guard
                // facing the surface until the first articulated windup,
                // instead of flashing the unrelated default attack pose.
                view.Body.sprite = view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0);
                view.Body.flipX = _meleeFacing < 0;
            }
            var loss = LimbSilhouette.Missing(attacker);
            if (loss != 0) view.Body.sprite = InjuredFrame(view.Body.sprite, loss);
        }

        private bool TryStartMeleeSwing(Entity attacker, Entity defender, Zone zone, EntityView view,
            MeleeSequence blade = null)
        {
            return StartTargetSwing(attacker, defender, zone, view, blade, null);
        }

        private bool StartTargetSwing(Entity attacker, Entity defender, Zone zone, EntityView view,
            MeleeSequence blade, Cell fixture)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled
                || zone != _zone || attacker == null || !attacker.HasTag("Player")
                || defender == null || ReferenceEquals(attacker, defender) && blade?.Self != true) return false;
            if (fixture == null && !defender.HasTag("Creature") && defender.GetStat("Hitpoints") == null) return false;

            Cell targetCell = fixture ?? blade?.Contact ?? zone.GetEntityCell(defender);
            if (targetCell == null || targetCell.ParentZone != zone || !targetCell.IsVisible || !targetCell.Explored) return false;
            Cell originCell = zone.GetEntityCell(attacker);
            if (originCell == null || originCell.ParentZone != zone) return false;
            if (Mathf.Abs(originCell.X - targetCell.X) > 2 || Mathf.Abs(originCell.Y - targetCell.Y) > 2) return false;

            var visual = ToolFieldGuide.ResolveMeleeWeapon(blade?.Weapon ?? ResolvePrimaryMeleeWeapon(attacker));
            EndWork();
            EndMeleeSwing();
            view.CellX = originCell.X;
            view.CellY = originCell.Y;
            view.HasPendingReaction = false;
            BeginState(view, EntityVisualState.Attack, blade == null ? visual.Duration : MeleeBeat.Length(blade.Ability, Skills.ShortBlades_Flurry.FLURRY_STRIKE_COUNT));
            view.RootTransform.position = CellAnchor(originCell.X, originCell.Y, attacker);

            _meleeActor = view;
            _meleeSequence = blade;
            _meleeTargetCell = targetCell;
            _meleePreviousFlip = view.Body.flipX;
            _meleeVisual = visual;
            _meleeTarget = defender;
            _priorLoss = LimbSilhouette.Missing(defender);
            _meleeNorth = targetCell.X == originCell.X && targetCell.Y < originCell.Y;
            _meleeMetal = defender.HasTag("Metal");
            EnsureWorkPlanes(view);

            Vector3 targetAnchor = CellAnchor(targetCell.X, targetCell.Y);
            if (zone.UpperLayout != null)
                targetAnchor.y += ArchwayArt.FootHeight(targetCell) / PixelsPerWorldUnit;
            Vector3 delta = (targetAnchor - view.RootTransform.position) * PixelsPerWorldUnit;

            bool west = delta.x < 0f || (Mathf.Approximately(delta.x, 0f) && _meleePreviousFlip);
            _meleeFacing = west && !_meleeNorth ? -1 : 1;
            _meleeX = 76 + Mathf.RoundToInt(delta.x * _meleeFacing);
            _impactDirection = ((Vector2)delta).normalized;
            _impactBase = new Vector2Int(_meleeX, 44 + Mathf.RoundToInt(delta.y));
            _impactMaterial = MeleeImpact.Surface(defender);
            _impactBlood = MeleeImpact.Blood(defender.GetTag("BloodColor", "&r"));
            // Rows are 24px tall and columns only 16px wide. Choose the near
            // face of the body and vary strike height by weapon.
            if (Mathf.Abs(delta.x) > 1f) _meleeX--;
            int height = visual.HitHeight;
            if (targetCell.Y < originCell.Y)
                height = visual.Motion == ToolFieldGuide.MeleeMotion.UnarmedStrike ? 7 : 9;
            if (_meleeNorth && visual.Motion == ToolFieldGuide.MeleeMotion.BluntSwing) height = 11;
            if (targetCell.Y > originCell.Y) height = visual.AimsHigh(_impactDirection) ? 19 : 15;
            // Fallback for frames with no readable silhouette, or a miss.
            if (blade == null && visual.IsOverhead)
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
            bool betweenActors = _meleeNorth && visual.Geometry != ToolFieldGuide.MeleeGeometry.Dagger;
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
            if (_meleeTime >= _meleeActor.StateDuration || _meleeTargetCell == null || !_meleeTargetCell.IsVisible || !_meleeTargetCell.Explored
                || (_structureHit is StructureHit.Chip or StructureHit.Snag) && _meleeTargetCell.GetTopVisibleObject() != _meleeTarget)
            {
                EndMeleeSwing();
                return;
            }

            float u = _impactPose.Active ? _impactPose.Progress : Mathf.Clamp01(_meleeTime / _meleeVisual.Duration);
            var view = _meleeActor;
            _workBack.enabled = _workFront.enabled = true;
            _work.contactSurface = _structureHit != StructureHit.None ? null
                : _meleeReceiver != null ? _meleeBody : WorkTerrain ? WorkTerrain.MeleeSurface : null;
            if (_meleeSequence != null)
            {
                u = Mathf.Clamp01(_meleeTime / view.StateDuration);
                if (_meleeBeat.Ability is MeleeAbility.Backstab or MeleeAbility.Lunge)
                    _work.BackstabOrLungeFrame(_meleeX, _meleeY, _meleeVisual, _meleeBeat, _impactPose, _meleeFacing);
                else if (_meleeBeat.Thrust)
                    _work.ShortBladeFrame(_meleeX, _meleeY, _meleeVisual, _meleeBeat, _impactPose, _meleeFacing);
                else
                    _work.WeaponSkillFrame(_meleeX, _meleeY, _meleeVisual, _meleeBeat, _impactPose, _meleeFacing,
                        _meleeSequence, _droppedWeapon, _followStep);
            }
            else
                _work.MeleeFrame(_meleeX, _meleeY, _meleeVisual, u, _meleeHit && !_weaponMissed,
                    _meleeMetal, _meleeNorth, _impactPose, _meleeFacing, _structureHit,
                    _replyAfterContact && _impactDirection.y<-.99f);

            if (view.Lids) view.Lids.enabled = false;
            bool spin = _meleeSequence?.Ability == MeleeAbility.Whirlwind;
            view.Body.flipX = spin ? _work.turnLeft : _meleeFacing < 0;
            bool peat = _peatFigures?.Traveler == view.Asset;
            if (_meleeSequence == null && _meleeVisual.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet)
            {
                ref var cache = ref (_meleeNorth
                    ? ref (peat ? ref _northPeatChop : ref _northOpeningChop)
                    : ref (peat ? ref _peatChop : ref _openingChop));
                var bodies = cache ??= new PeatWorksFigures.HatchetBodies(peat, _meleeNorth);
                view.Body.sprite = bodies[_work.chopPose];
            }
            else
            {
                bool behind = spin ? _work.meleeNorth : _meleeNorth;
                ref var cache = ref (behind
                    ? ref (peat ? ref _northPeat : ref _northOpening)
                    : ref (peat ? ref _peatCombat : ref _openingCombat));
                var bodies = cache ??= new PeatWorksFigures.MeleeBodies(peat, behind);
                view.Body.sprite = _meleeSequence != null ? bodies.Blade(_meleeBeat.Ability, _work.meleePhase)
                    : _meleeVisual.IsThrust && (_structureHit != StructureHit.None ? !_meleeVisual.IsSpear
                        : _impactPose.Active && !_impactPose.Spear) ? bodies.Dagger(_work.meleePhase)
                    : bodies[_meleeVisual.Motion, _work.meleePhase];
            }
            Vector3 step = new Vector3(
                (_work.actorX - 76) * _meleeFacing,
                _work.actorY - 44, 0) / PixelsPerWorldUnit;
            if (_meleeSequence != null) step += SkillTravel(view);
            view.BodyTransform.localPosition += step;
            // Recheck the footprint on the displayed terrain after a lunge.
            // The actor's logical cell and the camera stay where they were.
            if (WorkTerrain) WorkTerrain.MoveMeleeFooting(view.CellX, view.CellY, step);
            var shadow = view.Shadow.transform;
            if (shadow.localPosition != ContactShadowOffset + step)
            {
                shadow.localPosition = ContactShadowOffset + step;
                UpdateFlatContactShadow(view);
            }

            // Flurry's first draw is only a few frames. Show the steel before the drive.
            float fadeIn = _meleeSequence != null ? .045f : .12f;
            float opacity = Mathf.Min(Mathf.Clamp01(u / fadeIn), Mathf.Clamp01((1f - u) / 0.18f));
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
                _weaponMissed = false;
            }
            if (WorkTerrain) WorkTerrain.ReleaseMeleeFooting();
            ClearSkillMotion();
            var receiver = _meleeReceiver;
            if (receiver != null && receiver.Entity == _meleeTarget && receiver.Body.sprite == _meleeBody.Frame)
            {
                var state = receiver.Dying ? EntityVisualState.Hurt : receiver.State;
                receiver.Body.sprite = receiver.Asset.GetFrame(state, receiver.Facing, 0);
                if (!receiver.Dying) receiver.Body.color = Color.white;
            }
            _meleeReceiver = null;
            _structureHit = StructureHit.None;
            _meleeLoss = _priorLoss = 0;
            _meleeCritical = default;
            _meleeDeath = _meleeSpilled = false;
            CancelPendingLosses();
            _meleeTarget = null;
            if (_meleeSequence != null)
            {
                _meleeSequence = null;
                _meleeBeat = default;
                System.Array.Clear(_skillEvents, 0, _skillEvents.Length);
            }
            _impactPose = default;
            _thrustDraw = false;
            _cutRelease = null;
            _meleeNorth = false;
            if (_work != null) _work.meleeNorth = false;
            _meleeActor.BodyTransform.localPosition = Vector3.zero;
            _meleeActor.Shadow.transform.localPosition = ContactShadowOffset;
            _meleeActor.Body.flipX = _meleePreviousFlip;
            if (_workBack) _workBack.enabled = false;
            if (_workFront) _workFront.enabled = false;
            _meleeTargetCell = null;
            _replyAfterContact=false;
            _meleeActor = null;
            _meleeTime = 0f;
        }
    }
}
