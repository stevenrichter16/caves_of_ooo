using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Saved authority for one opt-in contact attack on an installed fixture.</summary>
    public sealed class FieldSitePart : Part, IDescribeState, IMenuStatus
    {
        public override string Name => "FieldSite";
        public Entity SiteOwner, GroundAnchor, Attacker, Defense, MireSource;
        public string AttackerID, InstallationID;
        public int SetTick, PlacementSerial;
        public bool Attempted, Intercepted;

        public ReaderScope Scope => ReaderScope.Full;
        public int Order => 32;

        public string DescribeState(DescribeContext context)
        {
            string summary = DescribeCoverage(context, out string details);
            return details == null ? summary : summary + "\n" + details;
        }

        internal string DescribeCoverage(DescribeContext context, out string details)
        {
            details = null;
            var coverage = ReadCoverage(context);
            if (coverage == null) return null;
            string summary = CoverageSummary(coverage);
            if (coverage.Contacts.Count > 0 && !coverage.FrameOutOfSight)
            {
                var lanes = coverage.Contacts.Select(lane => $"{lane.Direction} {lane.Strength}/{FieldSiteCoverage.RequiredStrength}");
                details = "Response at possible contacts · " + string.Join(" · ", lanes);
            }
            string conditions = coverage.Mire ? "A local creature can bite from dry ground next to the intake."
                : "Doors, water, and temporary obstructions can change how an attacker reaches these contacts.";
            details = details == null ? conditions : details + "\n" + conditions;
            if (coverage.Mire)
            {
                if (Intercepted) summary += "\nThe guard stopped a bite. The braced intake held.";
                else if (Attempted) summary += "\nA ground bite reached the braced intake.";
                return summary;
            }
            if (Intercepted) summary += "\nA defense stopped the ground strike. The camp box stayed intact.";
            else if (Attempted) summary += "\nA ground attacker challenged this box.";
            else if (!string.IsNullOrEmpty(AttackerID) && Attacker == null) summary += "\nThe investigation ended before a ground strike.";
            return summary;
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (ReadCoverage(context) is { } coverage)
            {
                lines.Add(CoverageSummary(coverage));
                if (coverage.Mire && MireSource != null && context.Zone.GetEntityCell(MireSource)?.IsVisible == true
                    && MireSource.GetPart<RenderPart>()?.Visible == true
                    && MireFieldSites.ActiveDraw(MireSource) >= 0)
                    lines.Add("Mire disturbed by a recent draw.");
            }
        }

        private FieldSiteCoverage.Report ReadCoverage(DescribeContext context) =>
            context.Owner == ParentEntity && SiteOwner != null && context.Viewer == SiteOwner
                ? FieldSiteCoverage.Survey(this, context.Zone) : null;

        private static string CoverageSummary(FieldSiteCoverage.Report coverage)
        {
            string summary = coverage.Mire ? "Mire contact preview · " : "Ground contact preview · ";
            if (coverage.FrameOutOfSight) summary += "guard frame out of sight";
            else if (coverage.WeakestStrength is int strength)
            {
                var weakest = coverage.Contacts.Where(lane => lane.Strength == strength).ToArray();
                summary += $"weakest observed {strength}/{FieldSiteCoverage.RequiredStrength} · {weakest[0].Direction}";
                if (weakest.Length > 1) summary += $" and {weakest.Length - 1} more";
                summary += $" · {coverage.CoveredCount}/{coverage.Contacts.Count} covered";
            }
            else summary += coverage.Mire ? "no observed dry bite position" : "no observed outside approach";
            if (coverage.GroundOutOfSight) summary += " · some ground out of sight";
            return summary;
        }

        internal bool Current(Zone zone) => CurrentPlacement(zone)
            && (!FieldSiteCoverage.IsMire(ParentEntity) || MireFieldSites.BoundSource(this, zone));

        internal bool CurrentPlacement(Zone zone)
        {
            var box = ParentEntity;
            if (box?.GetPart<FieldSitePart>() != this || !StandingTarget(box, zone)
                || box.GetPart<PackableFixturePart>()?.SetTick != SetTick || SetTick < 0
                || string.IsNullOrEmpty(InstallationID)
                || box.GetPart<InstallationMarkerPart>()?.InstallationId != InstallationID)
                return false;
            if (FieldSiteCoverage.IsMire(box) && box.GetPart<PackableFixturePart>()?.PlacementSerial != PlacementSerial)
                return false;
            return GroundAnchor?.HasTag("Terrain") == true && GroundAnchor.SpatialZone == zone
                && zone.GetEntityCell(box) == zone.GetEntityCell(GroundAnchor);
        }

        internal static bool StandingTarget(Entity target, Zone zone) => StandingBox(target, zone)
            || target?.BlueprintName == "CampPumpIntake" && WorldResourceActions.Ground(target, zone)
                && HeldFixtureActions.IsPlayerHeld(target)
                && target.GetPart<CampPumpIntakePart>()?.ParentEntity == target
                && target.GetPart<PackableFixturePart>() is { Kind: CampKinds.PumpIntake, SetTick: >= 0 }
                && target.GetPart<InstallablePart>() is { State: InstallablePart.Installed, Mode: InstallablePart.Portable }
                && target.GetPart<PhysicsPart>() is { Solid: false, Takeable: false }
                && target.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 }
                && (WorldLocationContext.For(zone) is not { } manager || manager.ActiveZone == zone);

        internal static bool StandingBox(Entity box, Zone zone) => WorldResourceActions.Ground(box, zone)
            && box.BlueprintName == "CampBox" && HeldFixtureActions.IsPlayerHeld(box)
            && box.GetPart<PackableFixturePart>() is { Kind: CampKinds.Box, SetTick: >= 0 }
            && box.GetPart<PhysicsPart>() is { Solid: true, Takeable: false }
            && box.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 }
            && (WorldLocationContext.For(zone) is not { } manager || manager.ActiveZone == zone);

        internal bool HasStock()
        {
            var box = ParentEntity;
            var container = box.GetPart<ContainerPart>();
            if (container?.ParentEntity != box) return false;
            return container.Contents.Any(item => item?.BlueprintName == "LakePerch"
                && item.SpatialZone == null && !string.IsNullOrEmpty(item.ID)
                && item.GetPart<PhysicsPart>() is { Takeable: true, InInventory: var holder, Equipped: null } physics
                && physics.ParentEntity == item && holder == box
                && item.GetPart<StackerPart>() is { StackCount: > 0 } stack && stack.ParentEntity == item
                && container.Contents.Count(other => other?.ID == item.ID) == 1);
        }

        internal Entity ReadyDefense(Zone zone)
        {
            var response = Defense?.GetPart<FieldSiteDefensePart>();
            return response != null && response.Site == ParentEntity && response.ParentEntity == Defense && response.Ready(zone) ? Defense : null;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "Destroyed" && e.GetParameter<Entity>("Target") == ParentEntity)
            {
                FieldSiteAssignments.TryDetach(ParentEntity);
                Attacker?.GetPart<FieldSiteAttackerPart>()?.Stop();
                Attacker = null;
            }
            return true;
        }

        internal bool TryResolveContact(FieldSiteAttackerPart origin, Zone zone)
        {
            if (origin?.CanCommit(this, zone) != true) return false;
            var attacker = origin.ParentEntity;
            Attempted = true;
            Attacker = null;
            origin.Site = null;
            var defense = ReadyDefense(zone);
            if (defense?.GetPart<FieldSiteDefensePart>().Strength >= FieldSiteCoverage.RequiredStrength
                && SpatialQuery.Distance(zone, attacker, defense) == DestructionSystem.StrikeReach
                && FieldSiteAttackerPart.HasContactSight(attacker, defense, zone))
            {
                bool witness = MireSource == null || zone.GetEntityCell(attacker)?.IsVisible == true
                    && zone.GetEntityCell(ParentEntity)?.IsVisible == true;
                CombatSystem.HandleDeath(attacker, defense, zone, announce: witness);
                Intercepted = CombatSystem.IsDeathHandled(attacker);
                if (Intercepted && witness && zone.GetEntityCell(ParentEntity)?.IsVisible == true)
                    MessageLog.Add(MireSource == null ? "A defense stopped the ground strike. The camp box is intact."
                        : "The camp guard stops the bite. The braced intake is intact.");
                return true;
            }

            var brain = attacker.GetPart<BrainPart>();
            var target = ParentEntity;
            bool mire = MireSource != null;
            bool seen = zone.GetEntityCell(target)?.IsVisible == true
                && (!mire || zone.GetEntityCell(attacker)?.IsVisible == true);
            DestructionSystem.StrikeStructure(target, attacker, zone, brain.Rng, mire ? MireFieldSites.Bite(attacker) : null);
            if (seen)
                MessageLog.Add(mire ? "A maw-toad bites the braced intake." : $"{attacker.GetDisplayName()} strikes the camp box.");
            return true;
        }
    }

    /// <summary>A placed, exact response for the admitted contact attack.</summary>
    public sealed class FieldSiteDefensePart : Part
    {
        public override string Name => "FieldSiteDefense";
        public Entity Site;
        public int Strength;
        public bool Authored;
        public int AssignmentSerial;

        internal bool Standing(Zone zone)
        {
            var frame = ParentEntity;
            return WorldResourceActions.Ground(frame, zone) && frame.GetPart<FieldSiteDefensePart>() == this
                && frame != Site && !frame.HasTag("Creature") && !frame.HasTag("Player") && !frame.HasPart<BrainPart>()
                && !frame.HasPart<SpatialFootprintPart>() && HeldFixtureActions.IsPlayerHeld(frame)
                && frame.GetPart<PhysicsPart>()?.Takeable == false
                && frame.GetPart<DestructiblePart>() is not ({ Gone: true } or { HP: <= 0 });
        }

        internal bool Ready(Zone zone) => Standing(zone) && !ParentEntity.HasEffect<BrokenEffect>()
            && !PlacementCheck.Hazard(zone, zone.GetEntityCell(ParentEntity));

        public override bool HandleEvent(GameEvent e)
        {
            if (Authored && e.ID == "Destroyed" && e.GetParameter<Entity>("Target") == ParentEntity)
                FieldSiteAssignments.TryDetach(ParentEntity);
            return true;
        }
    }

    /// <summary>One explicitly admitted actor's site action, after its ordinary priorities.</summary>
    public sealed class FieldSiteAttackerPart : Part
    {
        public override string Name => "FieldSiteAttacker";
        public Entity Site;
        public bool Natural;
        public int RemainingApproachActions;
        public int MireDrawTick = -1;
        [NonSerialized] private bool _takingTurn;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "Died" && e.GetParameter<Entity>("Target") == ParentEntity) Stop();
            return true;
        }

        internal bool TryIdle(Zone zone)
        {
            var actor = ParentEntity;
            if (_takingTurn || Site == null || !ScheduledIdle(actor, zone, MireDrawTick >= 0 ? "MawToad" : "SariSnake")) return false;
            _takingTurn = true;
            try
            {
                var site = Site.GetPart<FieldSitePart>();
                if (!Available(actor, zone, site) || Natural && RemainingApproachActions <= 0 && !CanCommit(site, zone))
                {
                    if (Natural) Stop();
                    return false;
                }
                return TryTakeTurn(actor, zone, site);
            }
            finally { _takingTurn = false; }
        }

        internal void Stop()
        {
            var site = Site?.GetPart<FieldSitePart>();
            if (site != null && site.Attacker == ParentEntity && site.AttackerID == ParentEntity?.ID) site.Attacker = null;
            Site = null;
        }

        private bool TryTakeTurn(Entity actor, Zone zone, FieldSitePart site)
        {
            var from = zone.GetEntityCell(actor);
            if (CanCommit(site, zone))
                return site.TryResolveContact(this, zone);
            if (MireDrawTick >= 0)
            {
                Stop();
                return false;
            }

            if (Natural) RemainingApproachActions--;
            var path = FieldSiteEncounters.ContactPath(zone, actor, Site);
            if (!path.Usable || path.Steps.Count == 0)
            {
                if (Natural) Stop();
                return false;
            }
            var next = path.Steps[0];
            var dest = zone.GetCell(from.X + next.dx, from.Y + next.dy);
            return MovementSystem.TryMoveChecked(actor, zone, next.dx, next.dy,
                () => zone.GetEntityCell(actor) == from && Available(actor, zone, site)
                    && zone.CanPlaceFootprint(actor, dest.X, dest.Y)
                    && (next.dx == 0 || next.dy == 0 || !zone.GetCell(dest.X, from.Y).IsSolid() || !zone.GetCell(from.X, dest.Y).IsSolid())
                    && TerrainNavigationWeight.ForStep(zone, dest.X, dest.Y, actor) == 0);
        }

        internal bool CanCommit(FieldSitePart site, Zone zone) => _takingTurn
            && Available(ParentEntity, zone, site)
            && SpatialQuery.Distance(zone, ParentEntity, Site) == DestructionSystem.StrikeReach
            && !PlacementCheck.Hazard(zone, zone.GetEntityCell(ParentEntity));

        internal static bool ScheduledIdle(Entity actor, Zone zone, string blueprint = "SariSnake")
        {
            return actor?.BlueprintName == blueprint && WorldResourceActions.ActorCurrent(actor, zone)
                && !actor.HasTag("Player") && !actor.HasTag("Temporary") && !actor.HasTag("NoDropOnDeath")
                && actor.GetStatValue("Hitpoints") > 0 && !actor.HasEffect<SittingEffect>()
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && TurnManager.Active is { } turns && turns.CurrentActor == actor && turns.IsRegistered(actor)
                && actor.GetPart<BrainPart>() is { Target: null, PartyLeader: null, Passive: false } brain
                && brain.PeekGoal() is BoredGoal;
        }

        private bool Available(Entity actor, Zone zone, FieldSitePart site)
        {
            if (!ScheduledIdle(actor, zone, MireDrawTick >= 0 ? "MawToad" : "SariSnake") || actor.GetPart<FieldSiteAttackerPart>() != this
                || site == null || site.ParentEntity != Site || site.Attempted || site.Attacker != actor
                || site.AttackerID != actor.ID || !site.Current(zone)) return false;
            if (MireDrawTick >= 0) return MireFieldSites.Available(this, site, zone);
            if (site.MireSource != null || site.SiteOwner?.HasTag("Player") != true || CombatSystem.IsDeathHandled(site.SiteOwner)
                || Natural && (!FieldSiteEncounters.MatchesRoster(actor, zone) || !FieldSiteAssignments.HasFittedFrame(site, zone))
                || !FactionManager.IsHostile(actor, site.SiteOwner)
                || !site.HasStock())
                return false;

            return SpatialQuery.Distance(zone, actor, Site) <= actor.GetPart<BrainPart>().SightRadius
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
