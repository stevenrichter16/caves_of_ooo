using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A reusable sheet charged with one complete measure of writing ink.</summary>
    public sealed class InkNotePart : Part, IInventoryActionReceiptOwner, IDescribeState, IDescribeUse
    {
        public const int Denomination = 5;
        internal const string Blueprint = "InkNote";
        internal const string Issue = "IssueInkNote";
        private const string Fill = "FillInkNote", Extract = "ExtractInkNote";
        private const string Ink = MeasuredGrimoireInk.LiquidId;

        public override string Name => "InkNote";
        public int Blots;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        internal static bool IsIssue(string command) => HasVerb(command, Issue);
        private static bool HasVerb(string command, string verb) => command?.StartsWith(verb + "|", StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => HasVerb(command, Fill) || HasVerb(command, Extract);

        private bool HasState(int blots) => ParentEntity?.BlueprintName == Blueprint && Blots == blots
            && ParentEntity.GetPart<InkNotePart>() == this && ParentEntity.Parts.Count(part => part is InkNotePart) == 1
            && !ParentEntity.HasPart<StackerPart>() && !ParentEntity.HasPart<LiquidVesselPart>()
            && !ParentEntity.HasEffect<BrokenEffect>() && !ParentEntity.HasEffect<FrozenEffect>()
            && !LocalPorterReservationPart.Blocks(ParentEntity);

        internal bool IsFilledAndCarried(Entity actor, InventoryPart pack) => HasState(Denomination)
            && InkActionRules.Carried(actor, pack, ParentEntity);

        private static bool EligibleVessel(Entity actor, InventoryPart pack, Entity vessel, LiquidVesselPart liquid, bool extracting)
            => LiquidRegistry.Get(Ink) != null && InkActionRules.CarriedVessel(actor, pack, vessel, liquid)
                && !vessel.HasEffect<BrokenEffect>() && !vessel.HasEffect<FrozenEffect>()
                && liquid.Capacity > 0 && liquid.Volume >= 0 && liquid.Volume <= liquid.Capacity
                && (extracting
                    ? liquid.Capacity - liquid.Volume >= Denomination && liquid.LiquidId == (liquid.Volume == 0 ? "" : Ink)
                    : liquid.LiquidId == Ink && liquid.Volume >= Denomination);

        private static string Quote(string verb, Entity actor, Zone zone, Cell at, Entity owner, Entity vessel, LiquidVesselPart liquid)
            => FormattableString.Invariant($"{verb}|{Uri.EscapeDataString(actor.ID)}|{Uri.EscapeDataString(zone.ZoneID)}|{at.X}|{at.Y}|{Uri.EscapeDataString(owner.ID)}|{liquid.Volume}|{liquid.Capacity}|{Uri.EscapeDataString(vessel.ID)}");

        private static void AddChoices(Entity actor, Zone zone, Entity owner, string verb, InventoryActionList actions)
        {
            var at = actor == null ? null : zone?.GetEntityCell(actor);
            if (actions == null || !InkActionRules.CurrentActor(actor, zone, at) || actor.GetPart<InventoryPart>() is not { } pack) return;
            bool extracting = verb == Extract;
            int count = 0;
            foreach (var vessel in pack.Objects)
            {
                var liquid = vessel?.GetPart<LiquidVesselPart>();
                if (!EligibleVessel(actor, pack, vessel, liquid, extracting)) continue;
                count++;
                string title = InventoryPart.GetUnitDisplayName(vessel);
                string label = StorageLabels.Read(vessel).Text;
                if (!string.IsNullOrEmpty(label)) title += " [" + label + "]";
                string name = extracting ? $"Extract 5 blots into {title}"
                    : verb == Issue ? $"Prepare a 5-blot ink note from {title}" : $"Fill note with 5 blots from {title}";
                int next = liquid.Volume + (extracting ? Denomination : -Denomination);
                string hint = extracting ? $"{title} goes from {liquid.Volume} to {next}/{liquid.Capacity} blots. Keep the dry note."
                    : $"Move 5 blots into the note. {title} goes from {liquid.Volume} to {next}/{liquid.Capacity}.";
                actions.AddActionWithHint(verb, name, Quote(verb, actor, zone, at, owner, vessel, liquid), hint,
                    '\0', 24, false, ActionTime.OneAction);
            }
            if (count == 0)
                actions.AddDisabled(verb, extracting ? "Extract 5 blots" : "Prepare a 5-blot ink note", "ink-vessel-required",
                    extracting ? "Carry one empty or pure-ink vessel with room for five more blots."
                        : "Carry one vessel with at least five blots of pure writing ink.", '\0', 24);
        }

        internal static void AddIssueChoices(Entity actor, Zone zone, LoanShelfPart shelf, InventoryActionList actions)
        {
            if (shelf.ParentEntity?.BlueprintName == "QuillholdLoanShelf" && !shelf.InkNoteIssued)
                AddChoices(actor, zone, shelf.ParentEntity, Issue, actions);
        }

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (e.ID == "GetInventoryActions" && (HasState(0) || HasState(Denomination))
                && InkActionRules.Carried(actor, actor?.GetPart<InventoryPart>(), ParentEntity))
                AddChoices(actor, zone, ParentEntity, Blots == 0 ? Fill : Extract, e.GetParameter<InventoryActionList>("Actions"));
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))) return true;
            string command = e.GetStringParameter("Command");
            string verb = HasVerb(command, Extract) ? Extract : Fill;
            if (!Transfer(actor, zone, ParentEntity, this, null, verb, command, e.GetParameter<InventoryTransaction>("InventoryTransaction")))
                return true;
            e.Handled = true;
            return false;
        }

        internal static bool IssueFromShelf(Entity actor, Zone zone, LoanShelfPart shelf, string command, InventoryTransaction tx)
            => Transfer(actor, zone, shelf.ParentEntity, null, shelf, Issue, command, tx);

        private static bool Transfer(Entity actor, Zone zone, Entity owner, InkNotePart note, LoanShelfPart shelf,
            string verb, string command, InventoryTransaction tx)
        {
            var at = actor == null ? null : zone?.GetEntityCell(actor);
            if (tx == null || !InkActionRules.CurrentActor(actor, zone, at)
                || actor.GetPart<InventoryPart>() is not { } pack || string.IsNullOrEmpty(owner?.ID)) return false;
            var vessel = WorldResourceActions.ExactCarried(actor, command.Substring(command.LastIndexOf('|') + 1));
            var liquid = vessel?.GetPart<LiquidVesselPart>();
            bool extracting = verb == Extract, issuing = shelf != null;
            var shelfCell = issuing ? zone.GetEntityCell(owner) : null;
            bool ShelfReady() => shelfCell != null && zone.GetEntityCell(owner) == shelfCell
                && owner.BlueprintName == "QuillholdLoanShelf" && owner.GetPart<LoanShelfPart>() == shelf
                && owner.Parts.Count(part => part is LoanShelfPart) == 1 && !shelf.InkNoteIssued
                && SecondExplorationActions.Near(actor, owner, zone);

            int oldBlots = extracting ? Denomination : 0;
            Entity paper = issuing ? null : owner;
            string paperId = paper?.ID;
            var paperPhysics = paper?.GetPart<PhysicsPart>();
            bool NoteReady() => note != null && note.ParentEntity == paper && note.HasState(oldBlots) && paper != vessel
                && paper.ID == paperId && paper.GetPart<PhysicsPart>() == paperPhysics
                && InkActionRules.Carried(actor, pack, paper);
            if (!(issuing ? ShelfReady() : NoteReady()) || !EligibleVessel(actor, pack, vessel, liquid, extracting)
                || Quote(verb, actor, zone, at, owner, vessel, liquid) != command
                || !tx.TryClaimAction(actor)
                || !SecondExplorationActions.Claim(tx, actor, command, owner, vessel)) return false;

            var definition = LiquidRegistry.Get(Ink);
            var physics = vessel.GetPart<PhysicsPart>();
            string inkBefore = liquid.LiquidId;
            int before = liquid.Volume, capacity = liquid.Capacity;
            if (issuing)
            {
                paper = (SecondExplorationActions.Content(zone) ?? SeedPart.Factory)?.CreateEntity(Blueprint);
                note = paper?.GetPart<InkNotePart>();
                if (!SecondExplorationActions.Fresh(paper, Blueprint) || note?.HasState(0) != true
                    || pack.Objects.Any(item => item?.ID == paper.ID) || zone.GetReadOnlyEntities().Any(item => item?.ID == paper.ID)
                    || !tx.TryClaim(paper, actor, command)) return false;
                paperId = paper.ID;
                paperPhysics = paper.GetPart<PhysicsPart>();
                tx.Do(null, () => MaterialProcessService.Detach(paper));
                if (!pack.AddRetrievedObject(paper)) return false;
            }

            tx.BeforeCommit(() => InkActionRules.CurrentActor(actor, zone, at) && NoteReady()
                && (!issuing || ShelfReady() && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight))
                && vessel.GetPart<LiquidVesselPart>() == liquid && vessel.GetPart<PhysicsPart>() == physics
                && EligibleVessel(actor, pack, vessel, liquid, extracting) && liquid.Volume == before && liquid.Capacity == capacity
                && liquid.LiquidId == inkBefore && LiquidRegistry.Get(Ink) == definition
                && Quote(verb, actor, zone, at, owner, vessel, liquid) == command);
            int after = before + (extracting ? Denomination : -Denomination);
            tx.ApplyAtCommit(() =>
            {
                liquid.Volume = after;
                liquid.LiquidId = after == 0 ? "" : Ink;
                note.Blots = extracting ? 0 : Denomination;
                if (issuing) shelf.InkNoteIssued = true;
            }, () =>
            {
                liquid.Volume = before;
                liquid.LiquidId = inkBefore;
                note.Blots = oldBlots;
                if (issuing) shelf.InkNoteIssued = false;
            });
            tx.AfterCommit(() => MessageLog.Add(extracting ? "You extract five blots and keep the dry note." : "You fill the note with five blots."));
            return true;
        }

        public string DescribeState(DescribeContext context) => Blots switch
        {
            0 => "Dry note. Holds five blots when filled.",
            Denomination => "5 blots of writing ink.",
            _ => "The ink charge is damaged."
        };

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Open the note in your pack. Choose a carried vessel to fill the note or extract five blots.");
            guide.Needs.Add("one vessel with pure writing ink or room for five blots");
            guide.Limits.Add("One action. Extraction leaves the same note dry.");
        }
    }
}
