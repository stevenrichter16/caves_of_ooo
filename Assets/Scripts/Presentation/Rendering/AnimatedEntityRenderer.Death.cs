using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private sealed class Fall
        {
            internal Entity Victim;
            internal Cell Cell;
            internal MeleeSequence Sequence;
            internal MeleeSequence.Knockback Push;
            internal string Spell;
            internal Entity Caster;
            internal int CastFrame;
            internal WorldFxPlayback Playback;
            // Commands can run after LateUpdate, in which case admission
            // happens next frame. After admission use only the FX clock.
            internal bool BeforeSpellHit => !Started && Spell != null &&
                (Playback == null ? Time.frameCount - CastFrame <= 1 && SpellFxBus.PendingCount > 0 :
                    Art.StartsOnContact ? Playback.Before(Contact) : Playback.BeforeContact);
            internal float Contact, Age;
            internal bool NormalStrike, Started;
            internal Vector3 Offset;
            internal SpriteRenderer Plane;
            internal DeathArt Art;
            internal readonly HashSet<Entity> Previous = new();
            internal readonly HashSet<Entity> Drops = new();
        }

        private readonly List<Fall> _falls = new();
        private readonly DeathVariants _deathVariants = new(System.Environment.TickCount);

        private Fall FallFor(Entity target)
        {
            foreach (var f in _falls)
                if (f.Victim != null && f.Victim == target) return f;
            return null;
        }

        internal void ScheduleSpellFalls(SpellFxSequence sequence, WorldFxPlayback playback)
        {
            if (!_flatPixelMode || sequence.Zone != _zone) return;
            foreach (var f in _falls)
            {
                if (f.Spell == null || f.Started || f.Playback != null ||
                    f.Spell != sequence.SpellId || f.Caster != sequence.Caster) continue;
                foreach (var hit in sequence.Targets)
                    if (hit != null && hit.Died && hit.TargetId == (f.Victim.ID ?? "") &&
                        hit.AnchorCell.X == f.Cell.X && hit.AnchorCell.Y == f.Cell.Y)
                    {
                        f.Playback = playback;
                        if (f.Art.StartsOnContact) f.Contact = playback.ArrivalAt(hit);
                        break;
                    }
            }
        }

        // Follow the anatomy factory's Humanoid default. An explicit animal
        // anatomy, a non-flesh body or a special killing condition wins.
        internal static bool CanUnravel(Entity victim, DeathStyle style)
            => style is (DeathStyle.None or DeathStyle.Stab or DeathStyle.Impale or DeathStyle.Slash
                    or DeathStyle.Chop or DeathStyle.Blow or DeathStyle.Crush or DeathStyle.Stagger)
                && victim.HasPart<Body>() && victim.GetProperty("Anatomy") is (null or "" or "Humanoid")
                && MeleeImpact.Surface(victim) == ThrustMaterial.Flesh;

        private void OnFatalHit(Entity victim, Entity killer, Zone zone, Damage cause, Entity weapon)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled || zone == null || zone != _zone ||
                !FlatPixelFallbackCatalog.IsCurrentGraph(zone) || victim == null ||
                !victim.HasTag("Creature") && !victim.HasTag("Player") || victim.HasTag("GhostDeath")) return;
            var cell = zone.GetEntityCell(victim);
            if (cell == null || !cell.IsVisible || !cell.Explored || cell.GetTopVisibleObject() != victim) return;
            bool torn = _lace?.TornOnDeath(victim,cell) == true;
            bool echo = zone.SharingWound && _filaments?.Pending(victim,cell) == true;
            bool melee = _meleeActor != null && _meleeActor.Entity == killer && _meleeTime == 0;
            var push = melee ? PushFor(victim) : null;
            var sweep = melee ? SweepFor(victim) : null;
            bool direct = melee && _meleeHit && _meleeTarget == victim && _meleeTargetCell == cell;
            var style = DeathArt.Choose(victim, cause, weapon, direct || sweep != null || push != null ? _meleeVisual.Motion : null);
            var bloom = DeathArt.Fruiting(victim,style,weapon,echo,torn);
            var spell = SpellFxCapture.ResolvingSpell(zone, killer);
            var fire = DeathArt.Ignition(style, cause, weapon, spell);
            bool humanFire = DeathArt.CanActOutFire(victim, style, cause);
            bool canUnravel = bloom == FinalBloom.None && CanUnravel(victim, style);
            if (style == DeathStyle.None && bloom == FinalBloom.None)
            {
                // An otherwise untyped death can show the Naming directly.
                if (!canUnravel) return;
                style = DeathStyle.LastKnot;
                canUnravel = false;
            }

            bool native = _views.TryGetValue(victim, out var view) && view.Flat && view.Body && view.Body.enabled;
            Sprite source = native ? view.Asset.GetFrame(EntityVisualState.Idle, view.Facing, 0)
                : WorkTerrain ? WorkTerrain.DisclosedBody(victim, push?.From ?? cell, beforeInjury: true) : null;
            if (!source && WorkTerrain && style is DeathStyle.Poison or DeathStyle.Burn or DeathStyle.Dissolve)
                source = WorkTerrain.BodyBeforeStep(victim, cell);
            if (!source) return;
            source = InjuredFrame(source, LimbSilhouette.Missing(victim));
            var from = killer != null ? zone.GetEntityCell(killer) : null;
            int direction = from != null && from.X > cell.X ? -1 : 1;
            bool flip = native && view.Body.flipX;
            int blood = MeleeImpact.Surface(victim) == ThrustMaterial.Flesh
                ? MeleeImpact.Blood(victim.GetTag("BloodColor", "&r")) : 0;

            Fall fall = null;
            foreach (var available in _falls)
                if (available.Victim == null) { fall = available; break; }
            if (fall == null)
            {
                var plane = new GameObject("Fatal impact", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                plane.transform.SetParent(transform, false);
                plane.gameObject.layer = gameObject.layer;
                plane.sharedMaterial = _flatMaterial;
                fall = new Fall { Plane = plane, Art = new DeathArt(plane) };
                _falls.Add(fall);
            }
            if (!fall.Art.Prepare(source, flip, style, direction, blood, choices: _deathVariants,
                    canUnravel: canUnravel, loreTake: victim.GetIntProperty("DeathAnimationTake"), bloom: bloom, fire: fire,
                    humanFire: humanFire, poisonHands: style == DeathStyle.Poison && DeathArt.CanGesture(victim),
                    acidHands: style == DeathStyle.Dissolve && DeathArt.CanGesture(victim))) return;
            fall.Cell = cell;
            fall.Victim = victim;
            // Retort records a spell burst but the damage is untyped beyond
            // its element. Etch belongs to the original blade contact.
            bool spellImpact = cause?.HasAttribute("Spell") == true ||
                style == DeathStyle.Dissolve && spell == "Corrosion_AcidRetort";
            if (spellImpact && (fire != FireFinish.None || humanFire || style is DeathStyle.Poison or DeathStyle.Dissolve))
            {
                fall.Spell = spell;
                fall.Caster = killer;
                fall.CastFrame = Time.frameCount;
            }
            fall.Sequence = melee ? _meleeSequence : null;
            fall.Push = push;
            fall.NormalStrike = direct && push == null && sweep == null;
            fall.Contact = push != null ? PushImpactTime(push) : sweep != null ? MeleeBeat.SweepTime(_meleeTargetCell, cell) : 0;
            fall.Started = false;
            fall.Age = 0;
            fall.Offset = fall.Art.Origin(native);
            fall.Plane.sortingOrder = native ? view.Body.sortingOrder : BodySortingOrder;
            fall.Plane.transform.position = CellAnchor(cell.X, cell.Y, victim) + fall.Offset;
            if (!native && (fall.Spell != null || _filaments?.Pending(victim,cell) == true))
                fall.Art.Paint(0, beforeContact: true);
            foreach (var item in cell.Occupants) fall.Previous.Add(item);
        }

        // The death callback runs after inventory and corpse creation. Track
        // only the new pickups at this cell, never existing scenery or loot.
        private void CommitFall(Fall f)
        {
            foreach (var item in f.Cell.Occupants)
                if (!f.Previous.Contains(item) && (item.HasTag("Corpse") || item.HasTag("Item") ||
                    item.GetPart<PhysicsPart>()?.Takeable == true)) f.Drops.Add(item);
            var corpse = f.Victim.GetPart<CorpsePart>()?.CreatedCorpse;
            if (corpse != null && f.Drops.Contains(corpse) && corpse.HasTag("Corpse"))
                corpse.Properties[DeathArt.RestKey] = f.Art.RestingPixels();
        }

        internal bool DrawsDeathParticles(Entity owner, Cell cell) =>
            FallFor(owner) is { } f && f.Cell == cell;

        internal bool WaitingForFire(Cell cell)
        {
            foreach (var fall in _falls)
                if (fall.Cell == cell && fall.BeforeSpellHit) return true;
            return false;
        }

        internal bool CrownSeedTaken(Entity owner, Cell cell) =>
            FallFor(owner) is { } f && f.Cell == cell && f.Art.HasSeed(f.Age);

        private bool WaitingForStain(Cell cell)
        {
            foreach (var f in _falls)
            {
                if (f.Cell != cell) continue;
                // Echo damage is committed before its visible pulse arrives.
                // Keep any old stain, but wait to expose the new pool.
                if (_filaments?.Pending(f.Victim,cell) == true) return true;
                float start = f.Art.Style switch
                {
                    DeathStyle.Freeze or DeathStyle.Burn => .35f,
                    DeathStyle.Poison => f.NormalStrike ? 0 : .61f * f.Art.Duration,
                    DeathStyle.Dissolve => .2f,
                    DeathStyle.Shock => .62f,
                    _ => 0
                };
                if (f.Age < start) return true;
            }
            return false;
        }

        internal bool WaitingForRemains(Cell cell, Entity drop)
        {
            foreach (var f in _falls)
                if (f.Cell == cell && f.Drops.Contains(drop)) return true;
            return WaitingForPushRemains(cell, drop);
        }

        private bool AwaitingRelease(Fall fall)
        {
            if (fall.BeforeSpellHit) return true;
            if (_filaments?.Pending(fall.Victim,fall.Cell) == true) return true;
            if (fall.Sequence != _meleeSequence || _meleeActor == null) return false;
            if (!fall.NormalStrike) return _meleeTime < fall.Contact;
            if (_meleeTarget != fall.Victim || !_meleeHit) return false;
            if (fall.Art.StartsOnContact)
                return _meleeSequence == null ? BeforeMeleeContact : !_meleeBeat.Last || _meleeTime < _meleeBeat.Contact;
            if (_meleeSequence != null) return !_meleeBeat.Last || _meleeTime < _meleeBeat.Clear;
            return _impactPose.Active && _impactPose.Progress < _impactPose.Clear;
        }

        // The spell clock advances in LateUpdate, after actors have moved.
        // Paint newly arrived hits before this frame is presented, without
        // advancing the age of any existing fall a second time.
        internal void ResolveSpellImpacts() => AdvanceFalls(0, spellImpactsOnly: true);

        private void AdvanceFalls(float seconds, bool spellImpactsOnly = false)
        {
            foreach (var f in _falls)
            {
                if (f.Victim == null) continue;
                if (spellImpactsOnly && (f.Started || f.Playback == null || !f.Art.StartsOnContact)) continue;
                var cell = f.Cell;
                var top = cell.GetTopVisibleObject();
                if (cell.ParentZone != _zone || !cell.IsVisible || !cell.Explored ||
                    !FlatPixelFallbackCatalog.IsCurrentGraph(_zone) || f.Push is { Cancelled: true } && !f.Started ||
                    top != null && top != f.Victim && (top.HasTag("Player") || top.HasTag("Creature")))
                {
                    ReleaseFall(f);
                    continue;
                }
                if (!f.Started)
                {
                    if (AwaitingRelease(f)) continue;
                    // Transfer the silhouette once, even if the weapon is still embedded.
                    f.Started = true;
                    // Let the burst surround the body without hiding the first jolt.
                    if (f.Art.StartsOnContact && f.Spell != null)
                        f.Plane.sortingOrder = SpriteSpellFxRenderer.EffectSortingOrder + 1;
                    if (f.Spell != null) ZoneRenderHooks.MarkCellDirty(cell, "Fatal spell contact");
                    if (f.NormalStrike && _meleeTarget == f.Victim && WorkTerrain) WorkTerrain.ReleaseMeleeHit();
                    if (_views.TryGetValue(f.Victim, out var dead) && dead.Dying)
                    {
                        if (_meleeReceiver == dead) _meleeReceiver = null;
                        ReleaseView(f.Victim);
                    }
                }
                else f.Age += seconds;
                if (f.Age >= f.Art.Duration) { ReleaseFall(f); continue; }
                f.Plane.transform.position = CellAnchor(cell.X, cell.Y)
                    + Vector3.up * (ArchwayArt.FootHeight(cell) / PixelsPerWorldUnit)
                    + f.Offset * (1 - Mathf.SmoothStep(0, 1, f.Age / .25f));
                f.Art.Paint(f.Age);
            }
        }

        private static void ReleaseFall(Fall f)
        {
            if (f.Cell == null) return;
            var cell = f.Cell;
            f.Plane.enabled = false;
            f.Victim = null;
            f.Cell = null;
            f.Push = null;
            f.Sequence = null;
            f.Spell = null;
            f.Caster = null;
            f.Playback = null;
            f.Previous.Clear();
            f.Drops.Clear();
            ZoneRenderHooks.MarkCellDirty(cell, "Death pose released");
        }
    }
}
