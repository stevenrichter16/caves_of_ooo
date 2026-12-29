using System;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Saved authority for one opt-in contact attack on an installed box.</summary>
    public sealed class FieldSitePart : Part, IDescribeState
    {
        public override string Name => "FieldSite";
        public Entity Owner, Defense;
        public string AttackerID, InstallationID, ZoneID;
        public int X, Y, SetTick;
        public bool Attempted, Intercepted;

        private const int ContactDefenseRequired = 6;

        public ReaderScope Scope => ReaderScope.Full;
        public int Order => 32;

        public string DescribeState(DescribeContext context)
        {
            if (context.Owner != ParentEntity || context.Viewer != Owner || !Current(context.Zone))
                return null;
            if (Intercepted) return "A defense stopped the ground strike. The camp box stayed intact.";
            return Attempted ? "A ground attacker challenged this box." : null;
        }

        internal bool Current(Zone zone)
        {
            var owner = ParentEntity;
            if (zone == null || zone.ZoneID != ZoneID || owner?.GetPart<FieldSitePart>() != this
                || !WorldResourceActions.Ground(owner, zone) || owner.BlueprintName != "CampBox"
                || !HeldFixtureActions.IsPlayerHeld(owner)
                || owner.GetPart<PhysicsPart>() is not { Solid: true, Takeable: false }
                || owner.GetPart<DestructiblePart>() is not { Gone: false, Indestructible: false, HP: > 0 }
                || owner.GetPart<PackableFixturePart>()?.SetTick != SetTick || SetTick < 0
                || string.IsNullOrEmpty(InstallationID)
                || owner.GetPart<InstallationMarkerPart>()?.InstallationId != InstallationID)
                return false;
            return zone.GetEntityPosition(owner) == (X, Y)
                && (WorldLocationContext.For(zone) is not { } manager || manager.ActiveZone == zone);
        }

        internal bool HasStock()
        {
            var box = ParentEntity;
            var container = box.GetPart<ContainerPart>();
            return container?.ParentEntity == box && container.Contents.Any(item =>
                item?.BlueprintName == "LakePerch" && item.SpatialZone == null
                && item.GetPart<PhysicsPart>() is { InInventory: var holder, Equipped: null }
                && holder == box && (item.GetPart<StackerPart>()?.StackCount ?? 1) > 0);
        }

        internal void ResolveContact(Entity attacker, Zone zone)
        {
            if (Attempted) return;
            Attempted = true;
            var response = Defense?.GetPart<FieldSiteDefensePart>();
            if (response?.Site == ParentEntity && response.ParentEntity == Defense
                && response.Strength >= ContactDefenseRequired
                && Defense != ParentEntity && !Defense.HasTag("Creature") && !Defense.HasTag("Player")
                && HeldFixtureActions.IsPlayerHeld(Defense) && WorldResourceActions.Ground(Defense, zone)
                && Defense.GetPart<PhysicsPart>()?.Takeable == false && !Defense.HasEffect<BrokenEffect>()
                && Defense.GetPart<DestructiblePart>() is not { Gone: true }
                && !PlacementCheck.Hazard(zone, zone.GetEntityCell(Defense))
                && DestructionSystem.IsWithinStrikeReach(attacker, Defense, zone)
                && FieldSiteAttackerPart.HasContactSight(attacker, Defense, zone))
            {
                CombatSystem.HandleDeath(attacker, Defense, zone);
                Intercepted = CombatSystem.IsDeathHandled(attacker);
                if (Intercepted && zone.GetEntityCell(ParentEntity)?.IsVisible == true)
                    MessageLog.Add("A defense stopped the ground strike. The camp box is intact.");
                return;
            }

            var brain = attacker.GetPart<BrainPart>();
            DestructionSystem.StrikeStructure(ParentEntity, attacker, zone, brain.Rng);
            if (zone.GetEntityCell(ParentEntity)?.IsVisible == true)
                MessageLog.Add($"{attacker.GetDisplayName()} strikes the camp box.");
        }
    }

    /// <summary>A placed, exact response for the admitted contact attack.</summary>
    public sealed class FieldSiteDefensePart : Part
    {
        public override string Name => "FieldSiteDefense";
        public Entity Site;
        public int Strength;
    }

    /// <summary>One explicitly admitted actor's site action, after its ordinary priorities.</summary>
    public sealed class FieldSiteAttackerPart : Part
    {
        public override string Name => "FieldSiteAttacker";
        public Entity Site;
        [NonSerialized] private bool _takingTurn;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || _takingTurn) return true;
            _takingTurn = true;
            try
            {
                if (!TryTakeTurn()) return true;
                e.Handled = true;
                return false;
            }
            finally { _takingTurn = false; }
        }

        private bool TryTakeTurn()
        {
            var actor = ParentEntity;
            var zone = actor?.SpatialZone;
            var site = Site?.GetPart<FieldSitePart>();
            if (!Available(actor, zone, site)) return false;

            var from = zone.GetEntityCell(actor);
            if (DestructionSystem.IsWithinStrikeReach(actor, Site, zone))
            {
                if (PlacementCheck.Hazard(zone, from)) return false;
                Site = null;
                site.ResolveContact(actor, zone);
                return true;
            }

            var path = FindPath.ToContact(zone, actor, Site, maxNodes: 128, avoidHazards: true);
            if (!path.Usable || path.Steps.Count == 0) return false;
            var next = path.Steps[0];
            var dest = zone.GetCell(from.X + next.dx, from.Y + next.dy);
            return MovementSystem.TryMoveChecked(actor, zone, next.dx, next.dy,
                () => zone.GetEntityCell(actor) == from && Available(actor, zone, site)
                    && TerrainNavigationWeight.ForStep(zone, dest.X, dest.Y, actor) == 0);
        }

        private bool Available(Entity actor, Zone zone, FieldSitePart site)
        {
            if (actor?.BlueprintName != "SariSnake" || actor.GetPart<FieldSiteAttackerPart>() != this
                || !WorldResourceActions.ActorCurrent(actor, zone)
                || actor.HasTag("Temporary") || actor.HasTag("NoDropOnDeath")
                || actor.GetStatValue("Hitpoints") <= 0 || actor.HasEffect<SittingEffect>()
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || TurnManager.Active is not { } turns || turns.CurrentActor != actor || !turns.IsRegistered(actor)
                || actor.GetPart<BrainPart>() is not { } brain || brain.Target != null || brain.PartyLeader != null
                || brain.Passive || brain.PeekGoal() is not BoredGoal
                || site == null || site.Attempted || site.AttackerID != actor.ID || !site.Current(zone)
                || site.Owner == null || !site.Owner.HasTag("Player") || !FactionManager.IsHostile(actor, site.Owner)
                || !site.HasStock())
                return false;

            return SpatialQuery.Distance(zone, actor, Site) <= brain.SightRadius
                && HasContactSight(actor, Site, zone);
        }

        internal static bool HasContactSight(Entity actor, Entity target, Zone zone)
        {
            var from = zone.GetEntityCell(actor);
            var to = zone.GetEntityCell(target);
            return from != null && to != null && AIHelpers.HasLineOfSight(zone, from.X, from.Y, to.X, to.Y);
        }
    }
}
