using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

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
                var lanes = coverage.Contacts.Select(lane => lane.Known
                    ? $"{lane.Direction} {lane.Strength}/{FieldSiteCoverage.RequiredStrength}" : $"{lane.Direction} out of sight");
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
            if (coverage.FrameOutOfSight) return "The guard frame is out of sight.";
            if (!coverage.Mire) return coverage.BoxReachText();

            var checkedApproaches = coverage.Contacts.Where(lane => lane.Known).ToArray();
            string summary;
            if (checkedApproaches.Length > 0)
            {
                string noun = checkedApproaches.Length == 1 ? "approach" : "approaches";
                summary = $"Guard covers {coverage.CoveredCount} of {checkedApproaches.Length} checked {noun}.";
                var exposed = checkedApproaches.Where(lane => lane.Strength < FieldSiteCoverage.RequiredStrength).ToArray();
                if (exposed.Length == 1) summary += $" Exposed from the {exposed[0].Direction}.";
                if (exposed.Length == 2) summary += $" Exposed from the {exposed[0].Direction} and {exposed[1].Direction}.";
                if (exposed.Length > 2) summary += $" Exposed from the {exposed[0].Direction} and {exposed.Length - 1} other directions.";
            }
            else if (coverage.Contacts.Count > 0) summary = "The guard's reach is out of sight.";
            else summary = "No dry approach in sight.";
            if (coverage.GroundOutOfSight) summary += " Some ground is out of sight.";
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

        internal static bool StandingBox(Entity box, Zone zone) => PlacedBox(box, zone)
            && (WorldLocationContext.For(zone) is not { } manager || manager.ActiveZone == zone);

        // A place-bound visitor can verify physical placement in a loaded
        // zone. Player management still requires the active zone above.
        internal static bool PlacedBox(Entity box, Zone zone) => WorldResourceActions.Ground(box, zone)
            && box.BlueprintName == "CampBox" && HeldFixtureActions.IsPlayerHeld(box)
            && box.GetPart<PackableFixturePart>() is { Kind: CampKinds.Box, SetTick: >= 0 }
            && box.GetPart<PhysicsPart>() is { Solid: true, Takeable: false }
            && box.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 };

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
            var response = defense?.GetPart<FieldSiteDefensePart>();
            if (response?.Strength >= FieldSiteCoverage.RequiredStrength
                && response.ReachesContact(zone, zone.GetEntityCell(attacker), observed: false) == true)
            {
                bool ordinaryStumpContact = MireSource == null && SpatialQuery.Distance(zone, attacker, defense) == DestructionSystem.StrikeReach;
                bool witness = ordinaryStumpContact || zone.GetEntityCell(attacker)?.IsVisible == true
                    && zone.GetEntityCell(ParentEntity)?.IsVisible == true && attacker.GetPart<RenderPart>()?.Visible == true;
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
    public sealed class FieldSiteDefensePart : Part, IInventoryActionReceiptOwner, IDescribeState
    {
        const string FitSpar = "FitFieldGuardSpar|";
        internal const int ExtendedReach = 2;
        public override string Name => "FieldSiteDefense";
        public Entity Site;
        public int Strength;
        public bool Authored;
        public int AssignmentSerial;
        public bool Extended;

        private bool CanonicalFrame => Authored && Strength == FieldSiteCoverage.RequiredStrength
            && ParentEntity?.BlueprintName == FieldSiteAssignments.GuardBlueprint
            && ParentEntity.GetPart<PackableFixturePart>()?.Kind == CampKinds.Guard
            && ParentEntity.GetPart<FieldSiteDefensePart>() == this;
        internal int Reach => CanonicalFrame && Extended ? ExtendedReach : DestructionSystem.StrikeReach;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 33;
        public string DescribeState(DescribeContext context) => CanonicalFrame
            ? Extended ? $"Guard spar fitted. Reach {Reach} cells." : "Guard reach is 1 cell." : null;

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

        /// <summary>Use the same short response line for the terrain preview and a live strike.
        /// Null means that the player cannot see the middle of a distance-two line.</summary>
        internal bool? ReachesContact(Zone zone, Cell contact, bool observed, bool withSpar = false, Cell wetOutlet = null)
        {
            var frame = zone?.GetEntityCell(ParentEntity);
            if (contact == null || frame == null || contact.ParentZone != zone) return false;
            int dx = frame.X - contact.X, dy = frame.Y - contact.Y;
            int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (distance == DestructionSystem.StrikeReach) return true;
            int reach = withSpar && CanonicalFrame ? ExtendedReach : Reach;
            if (distance != ExtendedReach || distance > reach) return false;

            // The first Bresenham step from contact to frame advances only on axes
            // that are two cells apart. At this range there is exactly one midpoint.
            var middle = zone.GetCell(contact.X + (Math.Abs(dx) == ExtendedReach ? Math.Sign(dx) : 0),
                contact.Y + (Math.Abs(dy) == ExtendedReach ? Math.Sign(dy) : 0));
            if (middle == null) return false;
            if (observed && !middle.IsVisible) return null;
            if (middle == wetOutlet) return false;
            if (observed ? PlacementCheck.ObservedGroundHazard(zone, middle) : PlacementCheck.Hazard(zone, middle)) return false;
            if (!observed && middle.IsSolid()) return false;
            foreach (var owner in middle.Occupants)
            {
                if (observed && !WorldResourceActions.DisclosedGroundOccupant(owner, zone, middle)) continue;
                if (owner.HasTag("Solid") || owner.GetPart<DoorPart>()?.IsClosed == true
                    || owner.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true
                    || !owner.HasTag("Creature") && owner.GetPart<PhysicsPart>()?.Solid == true) return false;
            }
            return true;
        }

        public bool OwnsInventoryReceipt(string command) => CanonicalFrame
            && command?.StartsWith(FitSpar, StringComparison.Ordinal) == true;

        private bool CanFit(Entity actor, Zone zone, bool observed = false) => CanonicalFrame && actor?.HasTag("Player") == true
            && !string.IsNullOrEmpty(actor.ID)
            && PreparationActions.CurrentActor(actor, zone) && WorldResourceActions.Nearby(actor, ParentEntity, zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && RouteWorkMenu.Visible(zone.GetEntityCell(ParentEntity)) && ParentEntity.GetPart<RenderPart>()?.Visible == true
            && ParentEntity.GetPart<InstallablePart>() is { State: InstallablePart.Installed, Mode: InstallablePart.Portable }
            && ParentEntity.GetPart<PackableFixturePart>()?.SetTick >= 0 && !ParentEntity.HasPart<StackerPart>()
            && !string.IsNullOrEmpty(ParentEntity.GetPart<InstallationMarkerPart>()?.InstallationId)
            && WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(ParentEntity)) == ParentEntity
            && (observed ? Standing(zone) && !ParentEntity.HasEffect<BrokenEffect>()
                && !PlacementCheck.ObservedGroundHazard(zone, zone.GetEntityCell(ParentEntity)) : Ready(zone));

        private static bool SoundTimber(Entity actor, Entity item) => item?.BlueprintName == "SalvagedTimber"
            && PreparationActions.Carried(actor, item) && PreparationRecipeService.SoundTimberReady(item)
            && actor.GetPart<InventoryPart>().CanConsumeOne(item);

        internal void AddSparAction(Entity actor, Zone zone, InventoryActionList rows)
        {
            if (rows == null || Extended || !CanFit(actor, zone, observed: true)) return;
            var timber = actor.GetPart<InventoryPart>().Objects.Find(item => SoundTimber(actor, item));
            if (timber == null)
            {
                rows.AddDisabled("FitFieldGuardSpar", "fit guard spar", "no-sound-timber", "Carry one sound salvaged timber.", '\0', 4);
                return;
            }
            string hint = $"Reach up to {ExtendedReach} cells over clear, dry ground. One action.";
            if (Site?.GetPart<FieldSitePart>() is { } site && FieldSiteAssignments.PlayerAssignment(site) == this
                && FieldPickupPlanPart.GuardChoiceHint(actor, Site, zone, this, withSpar: true) is string pickup) hint = pickup + " " + hint;
            rows.AddActionWithHint("FitFieldGuardSpar", "fit guard spar · 1 timber", Quote(actor, zone, timber),
                hint, '\0', 4, time: ActionTime.OneAction);
        }

        private string Placement(Zone zone)
        {
            var frame = ParentEntity;
            var kit = frame.GetPart<PackableFixturePart>();
            var at = zone.GetEntityCell(frame);
            return $"{PreparationActions.Escaped(frame)}|{at.X},{at.Y}|{kit.SetTick},{kit.PlacementSerial}|"
                + Uri.EscapeDataString(frame.GetPart<InstallationMarkerPart>().InstallationId);
        }

        private string Quote(Entity actor, Zone zone, Entity timber)
        {
            var at = zone.GetEntityCell(actor);
            return $"{FitSpar}{PreparationActions.Escaped(timber)}|{timber.GetPart<StackerPart>()?.StackCount ?? 1}|"
                + $"{Uri.EscapeDataString(zone.ZoneID ?? "")}|{PreparationActions.Escaped(actor)}|{at.X},{at.Y}|{Placement(zone)}";
        }

        private bool TryFit(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || Extended || !CanFit(actor, zone)) return false;
            var fields = command.Split('|');
            if (fields.Length != 10) return false;
            var timber = WorldResourceActions.ExactCarried(actor, fields[1]);
            var frame = ParentEntity;
            if (!SoundTimber(actor, timber) || command != Quote(actor, zone, timber) || !tx.TryClaimAction(actor)
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(frame, actor, command) || !tx.TryClaim(timber, actor, command)) return false;

            var origin = zone.GetEntityCell(actor);
            var placement = Placement(zone);
            var pack = actor.GetPart<InventoryPart>();
            var physics = timber.GetPart<PhysicsPart>();
            var stack = timber.GetPart<StackerPart>();
            int units = stack?.StackCount ?? 1;
            string timberId = timber.ID;
            bool SameTimber() => timber.ID == timberId && timber.GetPart<PhysicsPart>() == physics
                && timber.GetPart<StackerPart>() == stack;
            var receipt = InventoryTransferSnapshot.Capture(pack);
            tx.Do(null, () =>
            {
                bool moved = timber.SpatialZone != null || physics.Equipped != null
                    || (physics.InInventory != null && physics.InInventory != actor);
                if (SameTimber() && !moved && !pack.Objects.Any(item => item != timber && item?.ID == timberId))
                {
                    receipt.Restore();
                    return;
                }
                // Keep independently moved material in its new custody. Return only the staged unit.
                if (SameTimber() && moved && units > 1 && stack.StackCount == units - 1)
                {
                    stack.StackCount = units;
                    (physics.InInventory ?? physics.Equipped)?.GetPart<InventoryPart>()?.RefreshHandlingCarryPenalty();
                }
                receipt.RestoreExcept(new HashSet<Entity> { timber });
            });
            if (!receipt.Apply(() => pack.TryStageConsumeOne(timber, tx)) || !receipt.ClaimChanges(tx, actor, command)) return false;
            receipt.WatchChangedOwners(tx);
            tx.Do(() => Extended = true, () => Extended = false);
            tx.BeforeCommit(() => ParentEntity == frame && Extended && CanFit(actor, zone) && zone.GetEntityCell(actor) == origin
                && Placement(zone) == placement && actor.GetPart<InventoryPart>() == pack
                && SameTimber() && timber.BlueprintName == "SalvagedTimber" && PreparationRecipeService.SoundTimberReady(timber)
                && (units > 1 ? PreparationActions.Carried(actor, timber) && stack.StackCount == units - 1
                    : timber.SpatialZone == null && physics.InInventory == null && physics.Equipped == null
                        && !pack.Objects.Any(item => item?.ID == timberId) && !pack.EquippedItems.Values.Any(item => item?.ID == timberId)));
            tx.AfterCommit(() => MessageLog.Add("You fit a longer spar to the camp guard frame."));
            return true;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                AddSparAction(actor, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && TryFit(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone"), e.GetStringParameter("Command"),
                    e.GetParameter<InventoryTransaction>("InventoryTransaction")))
            { e.Handled = true; return false; }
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
