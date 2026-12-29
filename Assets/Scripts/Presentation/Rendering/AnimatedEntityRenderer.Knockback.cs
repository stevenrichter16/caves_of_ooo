using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using Push = CavesOfOoo.Core.MeleeSequence.Knockback;

namespace CavesOfOoo.Rendering
{
    // Absolute pose relative to the committed cell. Tile sprites pivot at
    // their centre. Native sprites pivot at their feet.
    internal readonly struct KnockbackPose
    {
        internal readonly Cell Cell;
        internal readonly Vector3 Feet, Shadow, Scale;
        internal readonly Quaternion Rotation;
        internal Vector3 Centre => Feet + Rotation * (Vector3.up * (.75f * Scale.y)) - Vector3.up * .75f;

        internal KnockbackPose(MeleeSequence action, Push push, float time)
        {
            Cell = push.To;
            bool slam = action.Ability == MeleeAbility.Slam;
            float land = MeleeBeat.LandingTime(action, push);
            float hit = push.Secondary ? land : MeleeBeat.ImpactTime(action.Ability, 0);
            float start = hit + (slam ? .05f : .039f);
            var delta = new Vector2(16 * (Cell.X - push.From.X), 24 * (push.From.Y - Cell.Y));
            if (Cell.ParentZone.UpperLayout != null)
                delta.y += ArchwayArt.FootHeight(Cell) - ArchwayArt.FootHeight(push.From);
            var dir = new Vector2(push.From.X - action.Origin.X, action.Origin.Y - push.From.Y).normalized;
            // Compress first, then coast. Only a real collision stops the
            // flight abruptly. With no travel the victim braces in place.
            float u = push.Distance == 0 ? 0 : Mathf.InverseLerp(start, land, time);
            float travel = push.Collision ? u : 1 - (1 - u) * (1 - u);
            float arc = 4 * u * (1 - u);
            float impact = Pulse(time - hit, .102f);
            float settle = push.Distance == 0 ? 0 : Pulse(time - land, push.Collision ? .163f : .133f);
            float recoil = (push.Secondary ? 3 : 1.75f) * impact - (push.Collision ? 3 : .5f) * settle;
            var along = delta * (travel - 1) + dir * recoil;
            Shadow = Snap(along);
            Feet = Snap(along + Vector2.up * (arc * (slam ? 5 + push.Distance : 4)));
            float lean = -dir.x * (6 * impact + (slam ? 12 : 7) * arc - 5 * settle);
            Rotation = Quaternion.Euler(0, 0, lean);
            float dip = .113f * impact + (push.Collision ? .145f : .105f) * settle;
            Scale = new Vector3(1 + dip * .55f, 1 - dip, 1);
        }

        static float Pulse(float age, float length) => age <= 0 || age >= length ? 0 : Mathf.Sin(Mathf.PI * age / length);
        static Vector3 Snap(Vector2 p) => new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), 0) / 16f;
    }

    public sealed partial class AnimatedEntityRenderer
    {
        private SpriteRenderer _slamLanding;
        private ToolFieldGuide.Sheet _landingSheet;

        private Push PushFor(Entity owner)
        {
            if (_meleeSequence?.Pushes != null)
                foreach (var push in _meleeSequence.Pushes)
                    if (push.Target == owner && !push.Cancelled) return push;
            return null;
        }

        private float PushImpactTime(Push push) => _meleeSequence.Ability == MeleeAbility.Slam
            ? MeleeBeat.LandingTime(_meleeSequence, push) : MeleeBeat.ImpactTime(MeleeAbility.GroundPound, 0);

        // Death can leave carried items and rolled loot above a corpse.
        // Identify the actual drops between the damage and death callbacks.
        // Anything already on the floor keeps its normal presentation.
        private const float DropDelay = .13f;
        private readonly HashSet<Entity> _beforePushDeath = new();
        private readonly HashSet<Entity> _pushDrops = new();

        private void RecordPushDrops(Push push)
        {
            foreach (var item in push.To.Occupants)
                if (!_beforePushDeath.Contains(item) && (item.HasTag("Corpse") ||
                    item.HasTag("Item") || item.GetPart<PhysicsPart>()?.Takeable == true))
                    _pushDrops.Add(item);
        }

        internal bool WaitingForPushRemains(Cell cell, Entity drop = null)
        {
            if (_meleeSequence?.Pushes == null || drop != null && !_pushDrops.Contains(drop)) return false;
            foreach (var push in _meleeSequence.Pushes)
            {
                if (!push.Lethal || push.Cancelled || cell != push.To) continue;
                return _meleeTime < PushImpactTime(push) + (drop == null ? 0 : DropDelay);
            }
            return false;
        }

        private bool WaitingForPush(Entity target, Cell cell)
        {
            var push = PushFor(target);
            if (push == null || cell != push.From && cell != push.To) return false;
            // Keep the number close to the victim as the ground wave
            // passes their feet. Slam deals damage only at landing.
            bool travelsWithWave = _meleeSequence.Ability == MeleeAbility.GroundPound && push.Distance > 0;
            return _meleeTime < PushImpactTime(push) + (travelsWithWave ? .09f : 0);
        }

        private bool TrackPush(Entity target, Zone zone, int x, int y, int nx, int ny, bool forced)
        {
            if (zone != _zone || PushFor(target) is not { } push) return false;
            var cell = zone.GetEntityCell(target);
            if (!forced || !push.Moving || _meleeTime != 0 || push.To.X != x || push.To.Y != y ||
                cell == null || cell.X != nx || cell.Y != ny || !cell.IsVisible || !cell.Explored ||
                cell.Level != push.From.Level || !cell.ShowsOccupant(target) ||
                Mathf.Abs(nx - x) > 1 || Mathf.Abs(ny - y) > 1)
            {
                ReleasePush(push);
                return false;
            }
            push.To = cell;
            var pose = new KnockbackPose(_meleeSequence, push, 0);
            if (_views.TryGetValue(target, out var view))
            {
                view.CellX = nx;
                view.CellY = ny;
                view.RootTransform.position = CellAnchor(nx, ny, target);
                view.HasPendingReaction = false;
                BeginState(view, EntityVisualState.Idle, 0);
                UpdateSortingDepth(view);
                PosePushedActor(view, pose);
            }
            else if (WorkTerrain) WorkTerrain.MoveTileActor(target, zone, x, y, nx, ny, true);
            if (WorkTerrain) WorkTerrain.SetKnockback(target, pose);
            return true;
        }

        private static void PosePushedActor(EntityView view, KnockbackPose pose)
        {
            view.BodyTransform.localPosition = pose.Feet;
            view.BodyTransform.localRotation = pose.Rotation;
            view.BodyTransform.localScale = pose.Scale;
            view.Shadow.transform.localPosition = ContactShadowOffset + pose.Shadow;
            if (view.Lids) view.Lids.enabled = false;
        }

        private bool DrawPushedActor(EntityView view)
        {
            if (PushFor(view.Entity) is not { } push) return false;
            float hit = PushImpactTime(push);
            if (view.Dying && _meleeTime >= hit) return false;
            if (_meleeTime >= MeleeBeat.LandingTime(_meleeSequence, push) + .17f)
                return false;
            bool hurt = push.Damaged && _meleeTime >= hit && _meleeTime < hit + .116f;
            var state = hurt ? EntityVisualState.Hurt : EntityVisualState.Idle;
            view.Body.sprite = InjuredFrame(view.Asset.GetFrame(state, view.Facing, 0), LimbSilhouette.Missing(view.Entity));
            view.Body.color = hurt ? new Color(1, .67f, .54f) : Color.white;
            PosePushedActor(view, new KnockbackPose(_meleeSequence, push, _meleeTime));
            return true;
        }

        private void CatchPushDamage(Push push, bool lethal)
        {
            push.Target.GetPart<DamageFlashPart>()?.ConsumeRenderFlash();
            push.Damaged = true;
            push.Lethal |= lethal;
            if (!lethal) return;
            foreach (var occupant in push.To.Occupants) _beforePushDeath.Add(occupant);
            if (!_views.ContainsKey(push.Target))
            {
                RememberVictim(push.Target, push.From, PushImpactTime(push), push);
                ShowHeldVictims();
            }
        }

        // Never carry a disclosed body through fog, across a change of
        // ownership or into a subsequent move on another turn.
        private bool PushVisible(Push push)
        {
            var end = push.To;
            if (!push.Lethal && (_zone.GetEntityCell(push.Target) != end || !end.ShowsOccupant(push.Target))) return false;
            for (int step = 0; step <= push.Distance; step++)
            {
                int x = push.From.X + step * System.Math.Sign(end.X - push.From.X);
                int y = push.From.Y + step * System.Math.Sign(end.Y - push.From.Y);
                var cell = _zone.GetCell(x, y, end.Level);
                if (cell == null || !cell.Explored || !cell.IsVisible) return false;
                var other = cell.GetTopVisibleObject();
                if (other != null && other != push.Target && (other.HasTag("Player") || other.HasTag("Creature"))) return false;
            }
            return true;
        }

        private void AdvancePushes()
        {
            if (_slamLanding) _slamLanding.enabled = false;
            foreach (var push in _meleeSequence.Pushes)
            {
                if (push.Cancelled) continue;
                if (!PushVisible(push))
                {
                    ReleasePush(push);
                    continue;
                }
                if (push.Lethal)
                {
                    float reveal = PushImpactTime(push) + DropDelay;
                    if (_previousSkillTime < reveal && _meleeTime >= reveal)
                        ZoneRenderHooks.MarkCellDirty(push.To, "Knockback remains");
                }
                else if (WorkTerrain)
                    WorkTerrain.SetKnockback(push.Target, new KnockbackPose(_meleeSequence, push, _meleeTime));
                if (push.Secondary || _meleeSequence.Ability != MeleeAbility.Slam) continue;
                float age = _meleeTime - MeleeBeat.LandingTime(_meleeSequence, push);
                if (age < 0 || age >= .31f || push.Distance == 0 && !push.Collision) continue;
                if (!_slamLanding)
                {
                    _slamLanding = CreateWorkPlane("Slam landing", _meleeActor);
                    _landingSheet = new ToolFieldGuide.Sheet(_slamLanding);
                }
                _slamLanding.transform.position = CellAnchor(push.To.X, push.To.Y, push.Target)
                    - new Vector3(76, 44, 0) / PixelsPerWorldUnit;
                _slamLanding.sortingOrder = _meleeActor.Body.sortingOrder + 3;
                _slamLanding.enabled = true;
                ToolFieldGuide.PaintSlamLanding(_landingSheet, age, _impactDirection, push.Collision);
            }
        }

        private void ReleasePush(Push push)
        {
            push.Cancelled = true;
            if (push.Lethal && _previousSkillTime < PushImpactTime(push) + DropDelay)
                ZoneRenderHooks.MarkCellDirty(push.To, "Interrupted knockback");
            if (WorkTerrain) WorkTerrain.SetKnockback(push.Target, default);
            if (!_views.TryGetValue(push.Target, out var view)) return;
            view.BodyTransform.localPosition = Vector3.zero;
            view.BodyTransform.localRotation = Quaternion.identity;
            view.BodyTransform.localScale = Vector3.one;
            view.Shadow.transform.localPosition = ContactShadowOffset;
            if (!view.Dying) view.Body.color = Color.white;
        }
    }
}
