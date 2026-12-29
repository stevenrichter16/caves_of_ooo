using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private MeleeSequence _meleeSequence;
        private MeleeBeat _meleeBeat;
        private struct SkillEvents
        {
            internal WorldAudioCue? Swing, Impact, Defense;
            internal bool Draw;
            internal LimbRegion Loss;
            internal CriticalTake Critical;
        }
        private readonly SkillEvents[] _skillEvents = new SkillEvents[Skills.ShortBlades_Flurry.FLURRY_STRIKE_COUNT];

        private void OnMeleeSequence(MeleeSequence action)
        {
            var zone = action.Contact.ParentZone;
            if (!_flatPixelMode || zone != _zone || !TryFlatEventView(action.Actor, zone, false, out var view)) return;
            var from = zone.GetEntityCell(action.Actor);
            if (from == null) return;
            int dx = action.Contact.X - from.X;
            int dy = action.Contact.Y - from.Y;
            var facing = dx != 0 ? (dx < 0 ? EntityVisualFacing.West : EntityVisualFacing.East)
                : dy < 0 ? EntityVisualFacing.North : EntityVisualFacing.South;
            if (!TryStartMeleeSwing(action.Actor, action.Target, zone, view, action)) return;
            if (!action.Self) view.Facing = facing;
            SetUpSkillMotion(action, view);
        }

        // Reserve the open side of a sweep for each recipient. The top
        // lane must also stay clear of raised weapons and the stun stars.
        internal bool SkillReadoutBelow(Entity target, Cell origin)
        {
            if (_meleeSequence == null || origin == null) return false;
            if (PushFor(target) is { } push && (origin == push.From || origin == push.To))
                return push.To.Y >= _meleeSequence.Origin.Y;
            if (SweepFor(target) is { } cut && origin == cut.Cell)
                return origin.Y >= _meleeTargetCell.Y;
            if (target != _meleeTarget || origin != _meleeTargetCell) return false;
            return _meleeSequence.Ability switch
            {
                MeleeAbility.EnGarde or MeleeAbility.Berserk => true,
                MeleeAbility.Conk => _impactDirection.y <= 0,
                MeleeAbility.Shank or MeleeAbility.Flurry => false,
                _ => _impactDirection.y < -.45f
            };
        }

        // Native damage numbers, status words and miss dashes can all be
        // queued in the same turn. Match the roll, even on equal damage.
        internal bool WaitingForSkillStrike(string id)
        {
            if (_meleeSequence == null || id == null) return false;
            if (id == _meleeSequence.FlankStrikeId)
                return _meleeTime < (_meleeSequence.Ability == MeleeAbility.Backstab ? MeleeBeat.FlankTime
                    : MeleeBeat.ImpactTime(_meleeSequence.Ability, 0));
            if (_meleeSequence.Sweep != null)
                foreach (var cut in _meleeSequence.Sweep)
                    if (id == cut.Result.Provenance.StrikeId)
                        return _meleeTime < MeleeBeat.SweepTime(_meleeSequence.Contact, cut.Cell);
            for (int i = 0; i < _meleeSequence.Count; ++i)
                if (_meleeSequence[i].Provenance.StrikeId == id)
                    return _meleeTime < MeleeBeat.ImpactTime(_meleeSequence.Ability, i);
            return false;
        }

        // The receiver and untagged effects start on the first matching roll.
        private float FirstSkillContact(bool miss)
        {
            if (!miss && (_meleeSequence.EffectOnly || _meleeSequence.Rider))
                return MeleeBeat.ImpactTime(_meleeSequence.Ability, 0);
            for (int i = 0; i < _meleeSequence.Count; ++i)
            {
                var roll = _meleeSequence[i];
                if (miss ? roll.Outcome == MeleeStrikeOutcome.NaturalMiss : roll.ActualDamage > 0)
                    return MeleeBeat.ImpactTime(_meleeSequence.Ability, i);
            }
            // During synchronous dispatch the current result isn't appended yet.
            return _meleeTime == 0 && MeleeStrikeScope.IsResolving ? MeleeBeat.ImpactTime(_meleeSequence.Ability, _meleeSequence.Count) : 0;
        }

        private bool QueueSkillAudio(WorldAudioCombatReceipt receipt, WorldAudioPlayer player, float pan)
        {
            var attempt = receipt.Attempt;
            if (_meleeSequence.Sweep != null) return QueueSweepAudio(receipt, player, pan);
            if (_meleeTime != 0 || attempt.Attacker != _meleeSequence.Actor || attempt.Defender != _meleeSequence.Target ||
                attempt.Zone != _zone || _meleeSequence.Count >= _skillEvents.Length ||
                MeleeStrikeScope.Current.Origin != MeleeStrikeOrigin.ActiveAbility) return false;
            _meleeAudio = player;
            _meleePan = pan;
            ref var audio = ref _skillEvents[_meleeSequence.Count];
            if (receipt.IsDefense) audio.Defense = receipt.Cue;
            else if (receipt.IsImpact) audio.Impact = receipt.Cue;
            else audio.Swing = receipt.Cue;
            return true;
        }

        private void PlaySkillAudio(MeleeBeat beat)
        {
            if (_meleeAudio == null) return;
            ref var sound = ref _skillEvents[beat.Index];
            if (sound.Swing.HasValue && _meleeTime >= beat.Drive - .026f)
            {
                if (beat.Thrust)
                    _meleeAudio.TryPlayThrustRush(sound.Swing.Value, _meleePan, _meleeVisual.IsSpear || beat.Ability == MeleeAbility.Lunge);
                else _meleeAudio.TryPlayCombat(sound.Swing.Value, _meleePan);
                sound.Swing = null;
            }
            if (_meleeTime < beat.Contact) return;
            if (sound.Defense.HasValue)
            {
                _meleeAudio.TryPlayCombat(sound.Defense.Value, _meleePan);
                sound.Defense = null;
            }
            if (sound.Impact.HasValue && beat.Hit)
            {
                if (beat.Ability is MeleeAbility.Conk or MeleeAbility.ChargingStrike)
                    _meleeAudio.TryPlayCombat(sound.Impact.Value, _meleePan);
                else if (beat.Ability is MeleeAbility.Lunge or MeleeAbility.HookAndDrag or MeleeAbility.FollowThrough)
                    _cutRelease = _meleeAudio.PlayCutHit(sound.Impact.Value, _meleePan, _impactMaterial);
                else
                    sound.Draw = _meleeAudio.TryPlayThrustHit(sound.Impact.Value, _meleePan, _impactMaterial, _meleeVisual.IsSpear);
                sound.Impact = null;
            }
            if (_cutRelease != null && _meleeTime >= beat.Pull)
            {
                if (_meleeTime < beat.Clear) _meleeAudio.TryPlayCutRelease(_cutRelease, _meleePan);
                _cutRelease = null;
            }
            if (sound.Draw && _meleeTime >= beat.Pull)
            {
                if (_meleeTime < beat.Clear) _meleeAudio.TryPlayThrustDraw(_meleePan, _impactMaterial, _meleeVisual.IsSpear);
                sound.Draw = false;
            }
        }

        private void AdvanceMeleeSequence()
        {
            var attack = _meleeSequence;
            if (attack.Count == 0 && attack.RequiresRoll)
            {
                BeginState(_meleeActor, EntityVisualState.Idle, 0);
                return;
            }
            _meleeActor.StateDuration = MeleeBeat.Length(attack.Ability, attack.Count);
            var beat = _meleeBeat = new MeleeBeat(attack, _meleeTime);
            LimbRegion visibleLoss = 0;
            if (_meleeLoss != 0)
                for (int i = 0; i <= beat.Index; ++i)
                    if (_meleeTime >= MeleeBeat.ImpactTime(attack.Ability, i))
                        visibleLoss |= _skillEvents[i].Loss;
            _impactPose = new MeleeImpact(beat, _impactDirection, _meleeNorth, _impactMaterial, _impactBlood,
                _meleeVisual, visibleLoss, _skillEvents[beat.Index].Critical);
            PlaySkillAudio(beat);
            AdvanceSkillMotion(beat);
            if (!_meleeHit) return;

            if (WorkTerrain)
            {
                // Keep previous wounds visible between jabs. A miss never triggers a tile flash.
                float contact = visibleLoss != 0 ? 0 : beat.Hit ? _impactPose.Contact : float.PositiveInfinity;
                WorkTerrain.AdvanceMeleeHit(_impactPose.Shift, beat.Progress, contact, _impactPose, beat.Last);
            }
            // Pool once on a kill, and leave the same small knife mark as a
            // regular stab on survival. The body's actual material decides.
            if (!_meleeSpilled && beat.Last && _meleeTime >= beat.Clear && _impactMaterial == ThrustMaterial.Flesh)
            {
                _meleeSpilled = true;
                if (_meleeDeath) Bloodstain.Add(_meleeTargetCell, _impactBlood, 5, 0);
                else if (_meleeLoss == 0 && (_meleeVisual.IsKnife || attack.Ability is MeleeAbility.Lunge or MeleeAbility.FollowThrough or MeleeAbility.HookAndDrag))
                    Bloodstain.Add(_meleeTargetCell, _impactBlood, 1, -4 * _meleeFacing);
            }
        }
    }
}
