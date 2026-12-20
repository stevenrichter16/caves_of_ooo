using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Shared handling metadata for carried and throwable items.
    /// GripType describes intended hand usage; other fields gate carry/throw behavior.
    ///
    /// Also declares a "Throw" action on the world action menu when the item
    /// is both carryable and throwable. Selecting Throw routes to the throw popup
    /// (InputHandler.ExecuteWorldActionSelection special-cases the command
    /// because throwing needs a target cell that only comes after aiming).
    /// </summary>
    public sealed class HandlingPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        public override string Name => "Handling";

        public GripType GripType = GripType.OneHand;
        public bool Carryable = true;
        public bool Throwable = true;
        public int Weight = 0;
        public string BulkClass = "Light";
        public int MinLiftStrength = 0;
        public int MinThrowStrength = 0;
        public int CarryMovePenalty = 0;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            string text = DescribeState(context);
            if (text != null) lines.Add(text);
        }

        public string DescribeState(DescribeContext context)
        {
            var load = ParentEntity;
            if (Carryable || load == null || context?.Owner != load || load.GetPart<HandlingPart>() != this
                || load.GetPart<PhysicsPart>()?.Takeable != false || load.HasTag("Creature")
                || LocalPorterReservationPart.Blocks(load) || load.HasPart<GuestLockerPart>()
                || SecondExplorationActions.Special(load) || load.GetPart<DestructiblePart>()?.Gone == true)
                return null;

            var box = load.GetPart<ContainerPart>();
            var cargo = load.GetPart<ContainerLoadPart>();
            if (!CargoPermitPart.Allows(load, context.Viewer, CargoUse.Open)
                || box?.IsLocked == true || cargo != null && (cargo.ParentEntity != load || box?.ParentEntity != load)
                || load.GetPart<SledLoadPart>() is SledLoadPart link && !CargoSledSupport.Paired(load, link.Sled))
                return null;

            var actor = context.Viewer;
            var zone = context.Zone;
            var cell = context.Cell;
            // Preserve the original weight-only quick description on real loaded containers.
            if (actor == null)
            {
                if (cargo == null || !WorldResourceActions.Ground(load, zone)) return null;
                int total = DragRules.WeightOf(load);
                return total == int.MaxValue ? null : $"Haul weight: {total} lb.";
            }
            if (!CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(load, zone, cell)
                || !WorldResourceActions.Nearby(actor, load, zone)
                || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1) return null;

            int weight = DragRules.WeightOf(load);
            if (weight == int.MaxValue) return null;
            string lid = box != null ? "" : load.BlueprintName switch
            {
                "StoneCoffer" => "The lid is fixed shut. ",
                "HaulBarrel" => "The barrel is sealed. ",
                _ => ""
            };
            string summary = $"{lid}Haul weight: {weight} lb. ";
            if (DragSystem.GetDragged(actor) == load && DragSystem.GetDragger(load) == actor)
            {
                int paid = DragSystem.CurrentSpeedLoss(actor);
                return summary + (paid > 0 ? $"Hauling. Speed reduced by {paid}." : "Hauling. Speed unchanged.");
            }
            int required = DragRules.RequiredStrength(weight, MinLiftStrength);
            switch (DragSystem.Evaluate(actor, load, zone))
            {
                case DragVerdict.TakenByAnother: return summary + "Already being hauled.";
                case DragVerdict.HandsFull: return summary + "Let go of your current load first.";
                case DragVerdict.TooHeavy:
                case DragVerdict.NotStrongEnough:
                    return summary + $"Requires Strength {required}. You have {actor.GetStatValue("Strength")}.";
                case DragVerdict.Ok:
                    int now = actor.GetStatValue("Speed");
                    int after = DragSystem.PreviewSpeed(actor, weight, CargoSledSupport.Assists(load));
                    return summary + $"Requires Strength {required}. " +
                        (after == now ? "Speed unchanged." : $"Speed {now} to {after}.");
                default: return null;
            }
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (Throwable && Carryable)
                {
                    // Priority 15 — above Examine (0), Chat (10), below Open (30).
                    // Hotkey 't' doesn't collide with Open/o, Chat/c, Examine/x.
                    bool claimed = LocalGatheringClaims.WarningFor(e.GetParameter<Entity>("Actor"), ParentEntity,
                        e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone) != null;
                    actions?.AddAction("Throw", claimed ? "throw (Nella's tied reserve)" : "throw", "Throw", 't', 15);
                }
                AddHaulAction(actions, e.GetParameter<Entity>("Actor"));
                return true;
            }

            if (e.ID == "InventoryAction")
                return HandleHaulCommand(e);

            // Throw command is handled by InputHandler.ExecuteWorldActionSelection
            // because it needs UI access to open the throw popup.
            return true;
        }

        /// <summary>
        /// Offer "haul" on a thing too heavy to carry, or "let go" on the one
        /// currently in tow. Never both — a menu that offers a state and its
        /// opposite at the same time is lying about one of them.
        ///
        /// <para><b>Adjacency is deliberately NOT checked here.</b> The
        /// <c>GetInventoryActions</c> event carries <c>Actions</c> and
        /// <c>Actor</c> but no <c>Zone</c> (<c>WorldInteractionSystem.cs:96-98</c>),
        /// so reach cannot be evaluated at declaration time. Enforcement
        /// lives in <see cref="DragSystem.TryGrab"/>, which has the zone —
        /// the same split <c>SeedPart</c> uses for "is this seed carried?".</para>
        /// </summary>
        private void AddHaulAction(InventoryActionList actions, Entity actor)
        {
            if (actions == null || actor == null || ParentEntity == null) return;

            if (DragSystem.GetDragged(actor) == ParentEntity)
            {
                // Priority 21 — just above Haul's 20, so the verb that ends
                // the current state sits where the eye already is.
                var release = actions.AddAction("LetGo", "let go", ReleaseCommand, 'g', 21, time: ActionTime.Free);
                if (CargoSledSupport.Paired(ParentEntity, ParentEntity.GetPart<SledLoadPart>()?.Sled))
                    release.Hint = "Leaves this load and its fitted sled in place.";
                return;
            }

            if (DragSystem.IsDragging(actor) || DragSystem.IsBeingDragged(ParentEntity)) return;
            if (DragRules.CanDrag(actor, ParentEntity) != DragVerdict.Ok) return;

            actions.AddAction("Haul", "haul", HaulCommand, 'g', 20);
        }

        /// <summary>Routing keys for the haul verbs. Public so tests and the
        /// input layer name them once.</summary>
        public const string HaulCommand = "HaulObject";
        public const string ReleaseCommand = "ReleaseHaul";

        public bool OwnsInventoryReceipt(string command) => command == ReleaseCommand;

        private bool HandleHaulCommand(GameEvent e)
        {
            string command = e.GetStringParameter("Command");
            if (command != HaulCommand && command != ReleaseCommand) return true;

            var actor = e.GetParameter<Entity>("Actor");
            if (actor == null) return true;

            if (command == ReleaseCommand)
            {
                var load = ParentEntity;
                var grip = actor.GetPart<DragPart>();
                if (load == null || grip?.Dragged != load) return true;

                var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                if (transaction == null)
                    DragSystem.Release(actor);
                else
                {
                    bool SameGrip() => ParentEntity == load && actor.GetPart<DragPart>() == grip && grip.Dragged == load;
                    transaction.BeforeCommit(SameGrip);
                    transaction.AfterCommit(() => { if (SameGrip()) DragSystem.Release(actor); });
                }
                e.Handled = true;
                return false;
            }

            var zone = e.GetParameter<Zone>("Zone");
            DragVerdict verdict = DragSystem.TryGrab(actor, ParentEntity, zone);
            if (verdict != DragVerdict.Ok)
                MessageLog.Add(DragMessages.Refusal(verdict, ParentEntity));
            return true;
        }
    }
}
