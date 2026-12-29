using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private Vector3 _skillTravel, _skillOffset;
        private bool _followStep;
        private ToolFieldGuide.MeleeWeaponVisual _droppedWeapon;
        private float _previousSkillTime;

        private void SetUpSkillMotion(MeleeSequence action, EntityView view)
        {
            if (action.Dropped != null) _droppedWeapon = ToolFieldGuide.ResolveMeleeWeapon(action.Dropped);
            if (action.Ability == MeleeAbility.Slam)
            {
                // Read the near edge once, before the simulation pushes the
                // defender. Movement below owns the body after that.
                if (WorkTerrain) WorkTerrain.HoldMeleeHit(action.Target, action.Contact, false);
                LocateMeleeEntry();
                if (WorkTerrain) WorkTerrain.ReleaseMeleeHit();
                _meleeReceiver = null;
            }
            if (action.EffectOnly)
            {
                _meleeHit = true;
                if (WorkTerrain) WorkTerrain.HoldMeleeHit(action.Target, action.Contact, false);
                LocateMeleeEntry();
            }
            if (action.Ability is MeleeAbility.Disengage or MeleeAbility.ChargingStrike &&
                action.Origin is { IsVisible: true, Explored: true } start && start.ParentZone == _zone)
            {
                _skillTravel = view.RootTransform.position - CellAnchor(start.X, start.Y);
                if (_zone.UpperLayout != null)
                    _skillTravel.y -= ArchwayArt.FootHeight(start) / PixelsPerWorldUnit;
                _skillTravel.z = 0;
                HoldSkillOrigin(view);
            }
            if (action.Self)
            {
                var face = view.Entity.GetPart<RenderPart>().VisualFacing;
                bool retreat = action.Ability == MeleeAbility.Disengage;
                _meleeNorth = _skillTravel == Vector3.zero ? face == EntityVisualFacing.North :
                    _skillTravel.x == 0 && (retreat ? _skillTravel.y < 0 : _skillTravel.y > 0);
                _meleeFacing = _skillTravel.x == 0 ? face == EntityVisualFacing.West ? -1 : 1
                    : (_skillTravel.x < 0) != retreat ? -1 : 1;
                if (action.Sweep != null) { _meleeFacing = 1; _meleeNorth = false; }
                _impactDirection = ((Vector2)_skillTravel).normalized;
                _workBack.transform.localScale = _workFront.transform.localScale = new Vector3(_meleeFacing, 1, 1);
            }
            if (Application.isPlaying && !action.RequiresRoll && !_workAudio)
                _workAudio = FindFirstObjectByType<WorldAudioRuntime>();
        }

        // Commands commit after the animator can already have ticked for
        // this frame. Keep both feet and shadow at the takeoff point now.
        private void HoldSkillOrigin(EntityView view)
        {
            _skillOffset = -_skillTravel;
            view.BodyTransform.localPosition = _skillOffset;
            view.Shadow.transform.localPosition = ContactShadowOffset + _skillOffset;
            UpdateFlatContactShadow(view);
            if (WorkTerrain) WorkTerrain.MoveMeleeFooting(view.CellX, view.CellY, _skillOffset);
        }

        // Take over only the single committed kill step. A later walk, shove
        // or interruption still uses the ordinary movement path.
        private bool FollowDefeatedTarget(Entity actor, Zone zone, int x, int y)
        {
            if (_meleeSequence is not { Ability: MeleeAbility.FollowThrough, Count: 1 } sequence ||
                actor != sequence.Actor || zone != _zone || _meleeTime != 0 || _followStep ||
                !sequence[0].Killed || sequence.Contact.X != x || sequence.Contact.Y != y) return false;
            var view = _meleeActor;
            var next = CellAnchor(x, y, actor);
            _skillTravel = next - view.RootTransform.position;
            _skillTravel.z = 0;
            _followStep = true;
            view.CellX = x;
            view.CellY = y;
            view.RootTransform.position = next;
            UpdateSortingDepth(view);
            HoldSkillOrigin(view);
            ShowHeldVictims();
            return true;
        }

        private Vector3 SkillTravel(EntityView view)
        {
            if (_skillTravel == Vector3.zero && !_meleeSequence.Self) return Vector3.zero;
            float u = _meleeBeat.Ability switch
            {
                MeleeAbility.Disengage => _meleeBeat.At(.104f, .493f),
                MeleeAbility.ChargingStrike => _meleeBeat.At(.049f, _meleeBeat.Contact),
                _ => _meleeBeat.At(_meleeBeat.Clear, _meleeBeat.End - .042f)
            };
            _skillOffset = (u - 1) * _skillTravel;
            _skillOffset.x = PixelSnap(_skillOffset.x);
            _skillOffset.y = PixelSnap(_skillOffset.y);
            var origin = view.RootTransform.position + _skillOffset
                - new Vector3(76 * _meleeFacing, 44, 0) / PixelsPerWorldUnit;
            _workFront.transform.position = _workBack.transform.position = origin;
            return _skillOffset;
        }

        private void AdvanceSkillMotion(MeleeBeat beat)
        {
            if (_meleeSequence.Sweep != null) AdvanceSweep();
            if (_meleeSequence.Pushes != null) AdvancePushes();
            if (_heldCount > 0) ShowHeldVictims();
            if (_workAudio && _workAudio.Player is { } player && (beat.Self || beat.EffectOnly || beat.Ability == MeleeAbility.Slam))
            {
                bool Crossed(float t) => _previousSkillTime < t && _meleeTime >= t;
                float pan = _meleeFacing * .17f;
                if (Crossed(beat.Drive) && beat.Ability != MeleeAbility.Whirlwind)
                    player.TryPlay(beat.Ability is MeleeAbility.Disarm or MeleeAbility.ChargingStrike
                        or MeleeAbility.Slam or MeleeAbility.GroundPound ?
                        WorldAudioCue.SwingBlunt : WorldAudioCue.SwingBlade, pan);
                if (Crossed(beat.Contact))
                {
                    if (beat.Ability == MeleeAbility.EnGarde) player.TryPlay(WorldAudioCue.Guard, pan);
                    if (beat.Ability is MeleeAbility.Berserk or MeleeAbility.Slam or MeleeAbility.GroundPound)
                        player.TryPlay(WorldAudioCue.HitBlunt, pan);
                    if (beat.Ability == MeleeAbility.GroundPound) player.TryPlay(WorldAudioCue.WorkRepairStone, 0);
                    if (beat.Ability == MeleeAbility.Disarm) player.TryPlay(WorldAudioCue.Parry, pan);
                    if (beat.Ability == MeleeAbility.RendArmor) player.TryPlay(WorldAudioCue.WorkRepairMetal, pan);
                }
                if (beat.Ability == MeleeAbility.Slam && _meleeSequence.Pushes.Count > 0 &&
                    _meleeSequence.Pushes[0] is { Cancelled: false } thrown &&
                    Crossed(MeleeBeat.LandingTime(_meleeSequence, thrown)) && (thrown.Collision || thrown.Distance > 0))
                    player.TryPlay(thrown.Collision ? WorldAudioCue.WorkRepairStone : WorldAudioCue.StepStone, pan);
                if (beat.Ability == MeleeAbility.Disarm && Crossed(.752f)) player.TryPlay(WorldAudioCue.HandleMetal, pan);
            }
            _previousSkillTime = _meleeTime;
        }

        private struct SweepSound
        {
            public MeleeSequence.SweepContact Cut;
            public WorldAudioCue Cue;
            public float Pan;
        }

        private readonly List<SweepSound> _sweepSounds = new();

        private MeleeSequence.SweepContact SweepFor(Entity target)
        {
            if (_meleeSequence?.Sweep != null)
                foreach (var cut in _meleeSequence.Sweep)
                    if (cut.Target == target) return cut;
            return null;
        }

        private bool WaitingForSweep(Entity target, Cell cell, bool miss = false)
        {
            if (_meleeSequence?.Sweep == null || cell == null && target == null) return false;
            foreach (var cut in _meleeSequence.Sweep)
            {
                if (target != null && cut.Target != target || cell != null && cell != cut.Cell) continue;
                if (miss ? cut.Result.Outcome != MeleeStrikeOutcome.NaturalMiss :
                    cut.Result.ActualDamage <= 0 && _meleeTime > 0) continue;
                if (cell == null && !CombatSystem.IsDeathHandled(target) && _zone.GetEntityCell(target) != cut.Cell) continue;
                return _meleeTime < MeleeBeat.SweepTime(_meleeTargetCell, cut.Cell);
            }
            return false;
        }

        private bool QueueSweepAudio(WorldAudioCombatReceipt receipt, WorldAudioPlayer player, float pan)
        {
            var attempt = receipt.Attempt;
            if (_meleeTime != 0 || attempt.Attacker != _meleeSequence.Actor || attempt.Zone != _zone ||
                MeleeStrikeScope.Current.Origin != MeleeStrikeOrigin.ActiveAbility ||
                SweepFor(attempt.Defender) is not { } cut) return false;
            _meleeAudio = player;
            if (receipt.IsDefense || receipt.IsImpact)
                _sweepSounds.Add(new SweepSound { Cut = cut, Cue = receipt.Cue, Pan = pan });
            else _skillEvents[0].Swing = receipt.Cue;
            return true;
        }

        private MeleeSequence.SweepContact _sweepRecoil;

        private void AdvanceSweep()
        {
            if (WorkTerrain)
            {
                foreach (var cut in _meleeSequence.Sweep)
                {
                    float hit = MeleeBeat.SweepTime(_meleeTargetCell, cut.Cell);
                    if (_previousSkillTime >= hit || _meleeTime < hit || cut.Result.ActualDamage <= 0 ||
                        _views.ContainsKey(cut.Target) || !cut.Cell.IsVisible || !cut.Cell.Explored ||
                        !cut.Cell.ShowsOccupant(cut.Target)) continue;
                    if (_sweepRecoil != null) WorkTerrain.ReleaseMeleeHit();
                    _sweepRecoil = cut;
                    WorkTerrain.HoldMeleeHit(cut.Target, cut.Cell, false);
                }
                if (_sweepRecoil != null)
                {
                    var cell = _sweepRecoil.Cell;
                    float phase = (_meleeTime - MeleeBeat.SweepTime(_meleeTargetCell, cell)) / .143f;
                    if (phase >= 1 || !cell.IsVisible || !cell.Explored)
                    {
                        WorkTerrain.ReleaseMeleeHit();
                        _sweepRecoil = null;
                    }
                    else
                    {
                        var kick = new Vector2(_meleeTargetCell.Y - cell.Y, _meleeTargetCell.X - cell.X).normalized;
                        WorkTerrain.AdvanceMeleeHit(kick * (2 * Mathf.Sin(phase * Mathf.PI)), phase * .42f, 0);
                    }
                }
            }
            foreach (var sound in _sweepSounds)
            {
                var cell = sound.Cut.Cell;
                float hit = MeleeBeat.SweepTime(_meleeTargetCell, cell);
                if (cell.IsVisible && cell.Explored && _previousSkillTime < hit && _meleeTime >= hit)
                    _meleeAudio?.TryPlayCombat(sound.Cue, sound.Pan);
            }
        }

        private void CatchSweepHit(Entity target, bool lethal)
        {
            if (SweepFor(target) is not { } cut) return;
            target.GetPart<DamageFlashPart>()?.ConsumeRenderFlash();
            if (lethal && !_views.ContainsKey(target))
                RememberVictim(target, cut.Cell, MeleeBeat.SweepTime(_meleeTargetCell, cut.Cell));
        }

        // A lethal spin can remove several tile sprites at once. Likewise a
        // successful sword step replaces the victim's cell with the player.
        // Retain only those disclosed frames, through their own contact times.
        private struct HeldVictim
        {
            public Cell Cell;
            public float Hit;
            public SpriteRenderer Plane;
            public MeleeSequence.Knockback Push;
            public Entity Target;
        }
        private readonly List<HeldVictim> _heldVictims = new();
        private int _heldCount;

        private void RememberVictim(Entity target, Cell cell, float hit, MeleeSequence.Knockback push = null)
        {
            bool actor = _views.TryGetValue(target, out var view);
            var sprite = actor ? view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0) :
                WorkTerrain ? WorkTerrain.DisclosedBody(target, cell) : null;
            if (!sprite || !cell.IsVisible || !cell.Explored) return;
            if (_heldCount == _heldVictims.Count)
                _heldVictims.Add(new HeldVictim { Plane = CreateWorkPlane("Melee victim", _meleeActor) });
            var item = _heldVictims[_heldCount];
            item.Cell = push?.To ?? cell;
            item.Push = push;
            item.Target = target;
            item.Hit = hit;
            var plane = item.Plane;
            plane.sprite = sprite;
            plane.flipX = actor && view.Body.flipX;
            plane.sortingOrder = _meleeActor.Body.sortingOrder - 1;
            plane.transform.position = CellAnchor(item.Cell.X, item.Cell.Y, target) + (actor ? Vector3.zero : Vector3.up * .75f);
            _heldVictims[_heldCount++] = item;
        }

        private void ShowHeldVictims()
        {
            for (int i = 0; i < _heldCount; ++i)
            {
                var item = _heldVictims[i];
                var plane = item.Plane;
                float age = _meleeTime - item.Hit;
                var occupant = item.Cell.GetTopVisibleObject();
                plane.enabled = (age < 0 || FallFor(item.Target) == null) &&
                    (_followStep || _meleeSequence.Sweep != null || item.Push is { Cancelled: false }) && age < .22f &&
                    item.Cell.IsVisible && item.Cell.Explored && (occupant == null || occupant == _meleeSequence.Actor ||
                        !occupant.HasTag("Creature") && !occupant.HasTag("Player"));
                if (!plane.enabled) continue;
                if (item.Push != null)
                {
                    var pose = new KnockbackPose(_meleeSequence, item.Push, _meleeTime);
                    plane.transform.position = CellAnchor(item.Cell.X, item.Cell.Y) + Vector3.up * .75f + pose.Centre;
                    plane.transform.localRotation = pose.Rotation;
                }
                float fall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.065f, .22f, age));
                var ink = Color.Lerp(Color.white, new Color(1, .26f, .14f), age < 0 ? 0 : 1 - age * 10);
                ink.a = 1 - fall;
                plane.color = ink;
                plane.transform.localScale = new Vector3(1 + fall * .16f, 1 - fall * .48f, 1);
            }
        }

        private void ClearSkillMotion()
        {
            if (_meleeSequence?.Pushes != null)
            {
                foreach (var push in _meleeSequence.Pushes)
                    if (!push.Cancelled) ReleasePush(push);
                _beforePushDeath.Clear();
                _pushDrops.Clear();
            }
            if (_slamLanding) _slamLanding.enabled = false;
            _skillOffset = _skillTravel = Vector3.zero;
            _followStep = false;
            _previousSkillTime = 0;
            _droppedWeapon = default;
            if (_sweepRecoil != null && WorkTerrain) WorkTerrain.ReleaseMeleeHit();
            _sweepRecoil = null;
            _sweepSounds.Clear();
            for (int i = 0; i < _heldCount; i++)
            {
                var plane = _heldVictims[i].Plane;
                plane.enabled = false;
                plane.transform.localRotation = Quaternion.identity;
                plane.sprite = null;
                _heldVictims[i] = new HeldVictim { Plane = plane };
            }
            _heldCount = 0;
        }
    }
}
