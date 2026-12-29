using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A player's saved choice of a machine, box and standing point for a future pickup.</summary>
    public sealed class FieldPickupPlanPart : Part, IDescribeState, IMenuStatus
    {
        public override string Name => "FieldPickupPlan";
        public Entity SiteOwner, Storage, MachineGround, StorageGround, LoadingGround;
        public string MachinePlacement, StoragePlacement;
        public int LoadingX, LoadingY, Revision;
        public bool RequireLoadingGuard;

        public ReaderScope Scope => ReaderScope.Full;
        public int Order => 31;

        public string DescribeState(DescribeContext context) => DescribeRoles(context, out _);

        private string DescribeRoles(DescribeContext context, out Cell loading)
        {
            loading = null;
            if (Storage == null || context.Owner != ParentEntity || context.Viewer != SiteOwner || SiteOwner == null
                || context.Zone is not Zone zone || !Visible(ParentEntity, zone)) return null;
            const string draft = "Field site draft · ";
            if (!MachineCurrent(zone)) return draft + "machine placement changed. Plan pickup again.";
            var spot = zone.GetCell(LoadingX, LoadingY);
            if (!RouteWorkMenu.Visible(spot) || !Visible(Storage, zone) && !Visible(StorageGround, zone))
                return draft + "storage or loading spot out of sight.";
            if (!StorageCurrent(zone)) return draft + "storage placement changed. Plan pickup again.";
            if (!Visible(Storage, zone)) return draft + "storage out of sight.";
            if (ObservedLoadingGround(zone, spot) != LoadingGround)
                return draft + "loading ground changed or is unsafe.";
            loading = spot;
            var machine = zone.GetEntityCell(ParentEntity);
            var box = zone.GetEntityCell(Storage);
            string summary = draft + $"storage {Storage.GetDisplayName()}, {Offset(machine, box)} · loading {Bearing(box, loading)} of the box.";
            if (!RequireLoadingGuard) return summary;
            return summary + "\n" + (LoadingGuardReaches(zone, loading, observed: true) switch
            {
                true => "Required guard reaches the loading square.",
                false => "Pickup waits until the box's guard reaches the loading square.",
                null => "Check the required guard from the loading square. Some ground is out of sight."
            });
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeRoles(context, out var loading) is string line) lines.Add(line);
            if (loading != null) lines.Add(DescribeSurvey(context, loading).summary);
        }

        internal string DescribeSurveyDetails(DescribeContext context)
        {
            DescribeRoles(context, out var loading);
            return loading == null ? null : DescribeSurvey(context, loading).details;
        }

        private (string summary, string details) DescribeSurvey(DescribeContext context, Cell loading)
        {
            var zone = context.Zone;
            var storageSite = Storage.GetPart<FieldSitePart>();
            var storageCoverage = storageSite?.SiteOwner == SiteOwner && FieldSiteAssignments.PlayerAssignment(storageSite) is { } assigned
                && (!Visible(assigned.ParentEntity, zone) || FieldSiteAssignments.HasFittedFrame(storageSite, zone))
                ? FieldSiteCoverage.Survey(storageSite, zone) : null;
            storageCoverage ??= FieldSiteCoverage.PreviewAssignment(Storage, zone, null);

            string box = storageCoverage switch
            {
                null => "box approaches out of sight",
                { FrameOutOfSight: true } => "box guard out of sight",
                { Contacts: { Count: 0 } } => "no box contacts observed",
                _ => $"box guard {storageCoverage.CoveredCount}/{storageCoverage.Contacts.Count}"
            };
            string boxDetail = char.ToUpperInvariant(box[0]) + box.Substring(1);
            if (storageCoverage?.GroundOutOfSight == true) boxDetail += " · some ground out of sight";
            const string heading = "Pickup survey · ";
            if (LocalPorterPart.ObserveApproachStep(zone, loading, context.Viewer) != true)
                return (heading + box + " · loading spot blocked", boxDetail + ".\nLoading spot blocked.");

            var open = new List<string>(4);
            var details = new List<string>(5) { boxDetail + "." };
            bool unseen = false;
            foreach (var (dx, dy) in LocalPorterPart.ApproachDirections)
            {
                var step = zone.GetCell(loading.X + dx, loading.Y + dy);
                bool? ready = LocalPorterPart.ObserveTransitStep(zone, step, context.Viewer);
                string direction = SoundingRodPart.Bearing(dx, dy).ToLowerInvariant();
                if (ready == true) open.Add(direction);
                unseen |= !ready.HasValue;
                details.Add(char.ToUpperInvariant(direction[0]) + direction.Substring(1) + ": "
                    + (ready == true ? "open" : ready == false ? "blocked" : "out of sight"));
            }

            string localAccess = open.Count == 0 ? "no open loading approach seen" : "loading approaches " + string.Join(", ", open);
            if (unseen || storageCoverage?.GroundOutOfSight == true) localAccess += " · some ground out of sight";
            return (heading + box + " · " + localAccess, string.Join("\n", details));
        }

        private bool MachineCurrent(Zone zone) => IsMachine(ParentEntity, zone) && MachineGround != null
            && GroundAt(zone, zone.GetEntityCell(ParentEntity)) == MachineGround && Placement(ParentEntity, zone) == MachinePlacement;

        private bool StorageCurrent(Zone zone) => FieldSitePart.StandingBox(Storage, zone)
            && Storage.GetPart<ContainerPart>()?.ParentEntity == Storage
            && StorageGround != null && GroundAt(zone, zone.GetEntityCell(Storage)) == StorageGround
            && Placement(Storage, zone) == StoragePlacement && UniqueGround(Storage, zone);

        // The buyer uses the saved physical arrangement. A temporary hazard or
        // occupant belongs to the route check and can pause the same order.
        internal bool TryGetStillPickupLayout(Entity seller, Zone zone, out Cell loading)
        {
            loading = null;
            return IsOwnedStandingStill(ParentEntity, zone) && TryGetPickupLayout(seller, zone, out loading);
        }

        private bool TryGetPickupLayout(Entity seller, Zone zone, out Cell loading)
        {
            loading = null;
            if (seller == null || seller != SiteOwner || zone == null
                || ParentEntity?.GetPart<FieldPickupPlanPart>() != this
                || !MachineCurrent(zone) || !StorageCurrent(zone)) return false;
            var spot = zone.GetCell(LoadingX, LoadingY);
            var box = zone.GetEntityCell(Storage);
            if (spot == null || LoadingGround == null || GroundAt(zone, spot) != LoadingGround
                || Math.Max(Math.Abs(spot.X - box.X), Math.Abs(spot.Y - box.Y)) != 1
                || SpatialQuery.Distance(zone, ParentEntity, Storage) > 2) return false;
            loading = spot;
            return true;
        }

        internal static string OutletAccessHint(Entity actor, Zone zone, Cell outlet)
        {
            if (LocalPorterPart.ObserveTransitStep(zone, outlet, actor) != true) return null;
            string approach = null;
            foreach (var machine in zone.GetReadOnlyEntitiesWithPart<FieldPickupPlanPart>())
            {
                var plan = machine.GetPart<FieldPickupPlanPart>();
                if (plan?.SiteOwner != actor || !Visible(machine, zone) || !Visible(plan.Storage, zone)
                    || !plan.TryGetPickupLayout(actor, zone, out var loading) || !RouteWorkMenu.Visible(loading)) continue;
                if (outlet == loading && LocalPorterPart.ObserveApproachStep(zone, outlet, actor) == true)
                    return "Puts a pool on your loading square.";
                if (Math.Abs(outlet.X - loading.X) + Math.Abs(outlet.Y - loading.Y) == 1)
                    approach ??= $"Closes the {Bearing(loading, outlet).ToLowerInvariant()} approach to your loading square.";
            }
            return approach;
        }

        internal bool LoadingGuardReady(Zone zone, Cell loading) => LoadingGuardReaches(zone, loading, observed: false) == true;

        internal static string GuardChoiceHint(Entity actor, Entity box, Zone zone, FieldSiteDefensePart response, bool withSpar = false)
        {
            if (FindForBox(actor, box, zone, out var loading) == null) return null;
            if (!RouteWorkMenu.Visible(loading)) return "Loading square is out of sight.";
            return response.ReachesContact(zone, loading, observed: true, withSpar: withSpar) switch
            {
                true => withSpar ? "With the spar, this frame reaches the planned loading square." : "Reaches the planned loading square.",
                false => withSpar ? "Even with the spar, this frame falls short or its line is blocked." : "Cannot reach the planned loading square.",
                null => "The line to the loading square is partly out of sight."
            };
        }

        internal static string GuardReleaseHint(Entity actor, Entity box, Zone zone)
        {
            var plan = FindForBox(actor, box, zone, out var loading);
            var order = box.GetPart<LocalPorterReservationPart>()?.Ledger?.GetPart<PeatWorksClayOrderPart>();
            if (plan?.RequireLoadingGuard != true || order?.HasReservedGuardedPickup(plan, zone) != true) return null;
            string consequence = RouteWorkMenu.Visible(loading) ? plan.LoadingGuardReaches(zone, loading, observed: true) switch
            {
                true => "Pauses the booked pickup.",
                false => "The booked pickup is already waiting for coverage.",
                null => "The booked pickup requires coverage."
            } : "The booked pickup requires coverage.";
            return consequence + " Its clay and payment stay reserved.";
        }

        internal static string GuardSwapBlocker(Entity actor, Entity box, Zone zone, FieldSiteDefensePart replacement, bool observed)
        {
            var order = box.GetPart<LocalPorterReservationPart>()?.Ledger?.GetPart<PeatWorksClayOrderPart>();
            if (order?.Still?.GetPart<FieldPickupPlanPart>() is not { } plan || order.Box != box
                || !plan.TryGetStillPickupLayout(actor, zone, out var loading) || !order.HasReservedGuardedPickup(plan, zone)) return null;
            if (observed && !RouteWorkMenu.Visible(loading)) return "Check the booked loading square from closer by.";
            return replacement.ReachesContact(zone, loading, observed) switch
            {
                true => null,
                false => "This frame cannot reach the booked loading square. Fit a spar or change its placement.",
                null => "Part of the line to the booked loading square is out of sight."
            };
        }

        internal static FieldPickupPlanPart FindForBox(Entity actor, Entity box, Zone zone, out Cell loading)
        {
            loading = null;
            if (actor == null || box == null || zone == null) return null;
            FieldPickupPlanPart result = null;
            foreach (var machine in zone.GetReadOnlyEntitiesWithPart<FieldPickupPlanPart>())
            {
                var plan = machine.GetPart<FieldPickupPlanPart>();
                if (plan?.Storage != box || !plan.TryGetStillPickupLayout(actor, zone, out var spot)) continue;
                if (result != null) return null;
                result = plan;
                loading = spot;
            }
            return result;
        }

        private bool? LoadingGuardReaches(Zone zone, Cell loading, bool observed)
        {
            var site = Storage?.GetPart<FieldSitePart>();
            if (site?.SiteOwner != SiteOwner || FieldSiteAssignments.PlayerAssignment(site) is not { } response)
                return false;
            var frame = response.ParentEntity;
            if (observed && !Visible(frame, zone)) return null;
            var at = zone.GetEntityCell(frame);
            if (!site.Current(zone) || !UniqueGround(frame, zone) || !FieldSiteAssignments.HasFittedFrame(site, zone)) return false;
            bool ready = observed ? !frame.HasEffect<BrokenEffect>() && !PlacementCheck.ObservedGroundHazard(zone, at)
                : response.Ready(zone);
            return ready ? response.ReachesContact(zone, loading, observed) : false;
        }

        private const string Plan = "PlanFieldPickup|";
        private const string Clear = "ClearFieldPickup|";
        private const string SetGuard = "SetPickupGuard|";
        private const string MoveBooked = "MoveBookedPickup|";

        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(Plan, StringComparison.Ordinal) || command.StartsWith(Clear, StringComparison.Ordinal)
                || command.StartsWith(SetGuard, StringComparison.Ordinal) || command.StartsWith(MoveBooked, StringComparison.Ordinal));

        internal static void AddActions(Entity actor, Entity machine, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !CanPlan(actor, machine, zone)) return;
            var prior = machine.GetPart<FieldPickupPlanPart>();
            if (prior != null && (prior.SiteOwner != actor || prior.Revision == int.MaxValue)) return;
            var booking = PeatWorksClayOrderPart.PendingForPlan(prior, actor, zone);
            if (prior?.Storage != null)
            {
                if (booking != null)
                    rows.AddDisabled("ClearFieldPickup", "clear pickup plan", "pickup-reserved", "First cancel the booked pickup.", priority: 4);
                else
                    rows.AddActionWithHint("ClearFieldPickup", "clear pickup plan", Quote(Clear, actor, machine, null, null, zone),
                        "Remove the plan. Everything stays where it is.", '\0', 4, time: ActionTime.Free);
            }
            if (prior?.TryGetStillPickupLayout(actor, zone, out _) == true)
            {
                string display = prior.RequireLoadingGuard ? "allow pickup without a loading guard" : "require a guard at loading";
                if (LocalPorterReservationPart.Blocks(prior.Storage))
                    rows.AddDisabled("SetPickupGuard", display, "pickup-reserved", "First cancel the booked pickup.", priority: 4);
                else
                    rows.AddActionWithHint("SetPickupGuard", display, Quote(SetGuard, actor, machine, prior.Storage, prior.LoadingGround, zone),
                        prior.RequireLoadingGuard ? "Allow collection when the walking route is usable."
                            : "Collection waits unless the box's assigned guard can reach the loading square.", priority: 4, time: ActionTime.Free);
            }

            var loading = zone.GetEntityCell(actor);
            var ground = ObservedLoadingGround(zone, loading);
            if (ground == null || loading == zone.GetEntityCell(machine)) return;
            if (booking != null)
            {
                if (!Candidate(actor, machine, prior.Storage, zone) || prior.SamePlan(zone, prior.Storage, ground, loading)) return;
                const string display = "move booked loading square here";
                if (booking.HasDoorVisit)
                    rows.AddDisabled("MoveBookedPickup", display, "door-visit",
                        "Cancel this pickup before changing the doorway or loading square.", priority: 8);
                else if (prior.RequireLoadingGuard && prior.LoadingGuardReaches(zone, loading, observed: true) != true)
                    rows.AddDisabled("MoveBookedPickup", display, "loading-guard-needed",
                        "The box's guard must reach this square. Check its reach or choose another spot.", priority: 8);
                else
                    rows.AddActionWithHint("MoveBookedPickup", display, MoveQuote(actor, machine, prior.Storage, ground, zone, booking),
                        booking.PickupWalk == null ? "Keep the same clay and payment. Ressa checks the route when you step aside."
                            : "Keep the same clay and payment. Ressa uses her usual route to the new square.", priority: 8, time: ActionTime.Free);
                return;
            }
            var at = zone.GetEntityCell(machine);
            foreach (var storage in zone.GetReadOnlyEntitiesWithPart<ContainerPart>())
            {
                if (!Candidate(actor, machine, storage, zone)) continue;
                if (prior?.SamePlan(zone, storage, ground, loading) == true) continue;
                var box = zone.GetEntityCell(storage);
                string verb = prior?.Storage == null ? "plan pickup here" : "replace pickup plan here";
                rows.AddActionWithHint("PlanFieldPickup", $"{verb} · {storage.GetDisplayName()}, {Offset(at, box)}",
                    Quote(Plan, actor, machine, storage, ground, zone),
                    "Record this box as storage and the spot under your feet for loading. Planning only.",
                    '\0', 4, time: ActionTime.Free);
            }
        }

        internal static bool TryAct(Entity actor, Entity machine, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !IsCommand(command) || !CanPlan(actor, machine, zone)) return false;
            var prior = machine.GetPart<FieldPickupPlanPart>();
            if (prior != null && (prior.SiteOwner != actor || prior.Revision == int.MaxValue)) return false;
            if (command.StartsWith(SetGuard, StringComparison.Ordinal)) return ToggleGuard(prior, actor, machine, zone, command, tx);
            bool moveBooked = command.StartsWith(MoveBooked, StringComparison.Ordinal);
            var booking = PeatWorksClayOrderPart.PendingForPlan(prior, actor, zone);
            if (moveBooked != (booking != null)) return false;
            bool clear = command.StartsWith(Clear, StringComparison.Ordinal);
            var next = new FieldPickupPlanPart
            {
                SiteOwner = actor, Revision = (prior?.Revision ?? 0) + 1,
                RequireLoadingGuard = !clear && prior?.RequireLoadingGuard == true
            };
            if (clear)
            {
                if (prior?.Storage == null || command != Quote(Clear, actor, machine, null, null, zone)) return false;
            }
            else
            {
                string[] fields = command.Split('|');
                if (fields.Length != (moveBooked ? 10 : 9)) return false;
                var storage = WorldResourceActions.ExactGround(zone, fields[4]);
                var loading = zone.GetEntityCell(actor);
                var ground = LoadingGroundAt(zone, loading, actor);
                if (moveBooked && (storage != prior.Storage || prior.RequireLoadingGuard && !prior.LoadingGuardReady(zone, loading))) return false;
                string expected = moveBooked ? MoveQuote(actor, machine, storage, ground, zone, booking)
                    : Quote(Plan, actor, machine, storage, ground, zone);
                if (ground == null || loading == zone.GetEntityCell(machine) || !Candidate(actor, machine, storage, zone)
                    || prior?.SamePlan(zone, storage, ground, loading) == true
                    || command != expected
                    || !tx.TryClaim(storage, actor, command) || !tx.TryClaim(ground, actor, command)) return false;
                next.MachinePlacement = Placement(machine, zone);
                next.StoragePlacement = Placement(storage, zone);
                next.Storage = storage;
                next.MachineGround = GroundAt(zone, zone.GetEntityCell(machine));
                next.StorageGround = GroundAt(zone, zone.GetEntityCell(storage));
                next.LoadingGround = ground;
                next.LoadingX = loading.X;
                next.LoadingY = loading.Y;
            }

            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(machine, actor, command)) return false;
            if (moveBooked && !booking.TryStageLandingMove(prior, next, actor, zone, tx)) return false;
            var origin = zone.GetEntityCell(actor);
            var placement = Placement(machine, zone);
            var recorded = Snapshot(next);
            tx.Do(() =>
            {
                if (prior != null) machine.RemovePart(prior);
                machine.AddPart(next);
            }, () =>
            {
                if (machine.GetPart<FieldPickupPlanPart>() != next) return;
                machine.RemovePart(next);
                if (prior != null) machine.AddPart(prior);
            });
            tx.BeforeCommit(() => machine.GetPart<FieldPickupPlanPart>() == next && CanPlan(actor, machine, zone)
                && zone.GetEntityCell(actor) == origin && Placement(machine, zone) == placement
                && Snapshot(next) == recorded
                && (clear || next.MachineCurrent(zone) && next.StorageCurrent(zone) && Candidate(actor, machine, next.Storage, zone)
                    && LoadingGroundAt(zone, origin, actor) == next.LoadingGround
                    && (!moveBooked || !next.RequireLoadingGuard || next.LoadingGuardReady(zone, origin))));
            tx.AfterCommit(() => MessageLog.Add(clear ? "You clear the pickup plan."
                : moveBooked ? "You move the booked loading square. The clay and payment stay reserved."
                : "You plan to use this box for storage and this spot for loading."));
            return true;
        }

        private static string MoveQuote(Entity actor, Entity machine, Entity storage, Entity ground, Zone zone, PeatWorksClayOrderPart order)
            => Quote(MoveBooked, actor, machine, storage, ground, zone) + "|" + Uri.EscapeDataString(order.OrderID);

        private static bool ToggleGuard(FieldPickupPlanPart plan, Entity actor, Entity machine, Zone zone, string command, InventoryTransaction tx)
        {
            if (plan?.TryGetStillPickupLayout(actor, zone, out _) != true || LocalPorterReservationPart.Blocks(plan.Storage)
                || command != Quote(SetGuard, actor, machine, plan.Storage, plan.LoadingGround, zone)
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(machine, actor, command)
                || !tx.TryClaim(plan.Storage, actor, command)) return false;
            bool prior = plan.RequireLoadingGuard;
            int revision = plan.Revision;
            var origin = zone.GetEntityCell(actor);
            tx.Do(() => { plan.RequireLoadingGuard = !prior; plan.Revision++; },
                () => { plan.RequireLoadingGuard = prior; plan.Revision = revision; });
            var recorded = Snapshot(plan);
            tx.BeforeCommit(() => Snapshot(plan) == recorded && CanPlan(actor, machine, zone) && zone.GetEntityCell(actor) == origin
                && plan.TryGetStillPickupLayout(actor, zone, out _) && !LocalPorterReservationPart.Blocks(plan.Storage));
            tx.AfterCommit(() => MessageLog.Add(prior ? "A clear route is enough for this pickup."
                : "You require the box's guard to reach the loading square before pickup."));
            return true;
        }

        private static (Entity, Entity, Entity, Entity, Entity, string, string, int, int, int, bool) Snapshot(FieldPickupPlanPart plan)
            => (plan.SiteOwner, plan.Storage, plan.MachineGround, plan.StorageGround, plan.LoadingGround,
                plan.MachinePlacement, plan.StoragePlacement, plan.LoadingX, plan.LoadingY, plan.Revision, plan.RequireLoadingGuard);

        private static bool CanPlan(Entity actor, Entity machine, Zone zone) => actor?.HasTag("Player") == true
            && !string.IsNullOrEmpty(actor.ID) && WorldResourceActions.Nearby(actor, machine, zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && IsMachine(machine, zone) && Visible(machine, zone) && Placement(machine, zone) != null;

        private static bool IsMachine(Entity machine, Zone zone)
            => (FieldSiteCoverage.IsMire(machine) && FieldSitePart.StandingTarget(machine, zone)
                || IsOwnedStandingStill(machine, zone)) && UniqueGround(machine, zone);

        private static bool IsOwnedStandingStill(Entity machine, Zone zone)
            => machine?.BlueprintName == "CampStill" && WorldResourceActions.Ground(machine, zone)
                && HeldFixtureActions.IsPlayerHeld(machine)
                && machine.GetPart<PackableFixturePart>() is { Kind: CampKinds.Still, SetTick: >= 0 } kit
                && kit.ParentEntity == machine
                && machine.GetPart<InstallablePart>() is { State: InstallablePart.Installed, Mode: InstallablePart.Portable } installation
                && installation.ParentEntity == machine
                && machine.GetPart<LiquidSettlingPart>()?.ParentEntity == machine
                && machine.GetPart<PhysicsPart>() is { Solid: false, Takeable: false }
                && machine.GetPart<DestructiblePart>() is not { Gone: true } and not { HP: <= 0 }
                && (WorldLocationContext.For(zone) is not { } manager || manager.ActiveZone == zone);

        private static bool Candidate(Entity actor, Entity machine, Entity storage, Zone zone)
        {
            if (!FieldSitePart.StandingBox(storage, zone) || !Visible(storage, zone)
                || storage.GetPart<ContainerPart>()?.ParentEntity != storage
                || SpatialQuery.Distance(zone, actor, storage) != 1 || SpatialQuery.Distance(zone, machine, storage) > 2
                || Placement(storage, zone) == null || !UniqueGround(storage, zone))
                return false;
            foreach (var other in zone.GetReadOnlyEntitiesWithPart<FieldPickupPlanPart>())
            {
                if (other == machine) continue;
                var plan = other.GetPart<FieldPickupPlanPart>();
                if (plan?.Storage == storage && plan.MachineCurrent(zone) && plan.StorageCurrent(zone)) return false;
            }
            return true;
        }

        private static bool Visible(Entity entity, Zone zone) => entity != null && RouteWorkMenu.Visible(zone?.GetEntityCell(entity))
            && entity.GetPart<RenderPart>() is { Visible: true } render && render.ParentEntity == entity;

        private static bool UniqueGround(Entity entity, Zone zone)
            => WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(entity)) == entity;

        private bool SamePlan(Zone zone, Entity storage, Entity ground, Cell loading)
            => Storage == storage && LoadingGround == ground && LoadingX == loading.X && LoadingY == loading.Y
                && MachineCurrent(zone) && StorageCurrent(zone);

        private static Entity GroundAt(Zone zone, Cell cell) => cell?.Objects.Find(owner => owner.HasTag("Terrain")
            && WorldResourceActions.Ground(owner, zone) && owner.GetPart<PhysicsPart>()?.Solid == false);

        private static Entity LoadingGroundAt(Zone zone, Cell cell, Entity actor)
            => RouteWorkMenu.Visible(cell) && !cell.BlocksMovement(actor)
                && !PlacementCheck.Hazard(zone, cell, actor) ? GroundAt(zone, cell) : null;

        private static Entity ObservedLoadingGround(Zone zone, Cell cell)
            => RouteWorkMenu.Visible(cell) && !PlacementCheck.ObservedGroundHazard(zone, cell)
                ? GroundAt(zone, cell) : null;

        internal static string Placement(Entity fixture, Zone zone)
        {
            var cell = zone.GetEntityCell(fixture);
            var ground = GroundAt(zone, cell);
            var kit = fixture.GetPart<PackableFixturePart>();
            var marker = fixture.GetPart<InstallationMarkerPart>();
            if (ground == null || kit == null || string.IsNullOrEmpty(marker?.InstallationId)) return null;
            return FormattableString.Invariant($"{cell.X},{cell.Y},{kit.SetTick},{kit.PlacementSerial},{PreparationActions.Escaped(ground)},{Uri.EscapeDataString(marker.InstallationId)}");
        }

        private static string Quote(string prefix, Entity actor, Entity machine, Entity storage, Entity ground, Zone zone)
        {
            var cell = zone.GetEntityCell(actor);
            string storageID = storage == null ? "" : PreparationActions.Escaped(storage);
            string groundID = ground == null ? "" : PreparationActions.Escaped(ground);
            return FormattableString.Invariant($"{prefix}{Uri.EscapeDataString(zone.ZoneID ?? "")}|{PreparationActions.Escaped(actor)}|{PreparationActions.Escaped(machine)}|{storageID}|{cell.X},{cell.Y},{groundID}|{Placement(machine, zone)}|{(storage == null ? null : Placement(storage, zone))}|{machine.GetPart<FieldPickupPlanPart>()?.Revision ?? 0}");
        }

        private static string Bearing(Cell from, Cell to) => SoundingRodPart.Bearing(to.X - from.X, to.Y - from.Y);

        private static string Offset(Cell from, Cell to)
            => $"{Math.Max(Math.Abs(from.X - to.X), Math.Abs(from.Y - to.Y))} {Bearing(from, to)}";
    }
}
