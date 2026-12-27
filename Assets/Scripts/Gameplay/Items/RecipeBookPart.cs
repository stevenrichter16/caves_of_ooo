using System;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Learned ordinary crafting methods, saved on the reader.</summary>
    public sealed class RecipeKnowledgePart : Part
    {
        public override string Name => "RecipeKnowledge";
        public bool KnowsAll;
        public bool StarterBookGranted;
        public string[] KnownIds = Array.Empty<string>();

        public bool Knows(string id) => KnowsAll || Array.IndexOf(KnownIds, id) >= 0;

        internal void Learn(bool all, string[] ids)
        {
            KnowsAll |= all;
            if (!KnowsAll) KnownIds = KnownIds.Concat(ids).Distinct(StringComparer.Ordinal).ToArray();
        }
    }

    /// <summary>Read a physical book once to keep its lessons in the character's recipe list.</summary>
    public sealed class RecipeBookPart : Part, IInventoryActionReceiptOwner
    {
        public const string StarterBlueprint = "GodRecipeBook";
        public const string ReadCommand = "ReadRecipeBook";
        private const string QuotePrefix = ReadCommand + "|";
        public override string Name => "RecipeBook";

        // A reference volume can cover the whole catalogue. Regional books list explicit IDs.
        public bool TeachAll;
        public string RecipeIds = "";

        public bool OwnsInventoryReceipt(string command) => command == ReadCommand
            || command?.StartsWith(QuotePrefix, StringComparison.Ordinal) == true;

        public static bool GrantStarter(Entity player, EntityFactory factory)
        {
            var inventory = player?.GetPart<InventoryPart>();
            if (inventory == null || factory == null) return false;
            var knowledge = player.GetPart<RecipeKnowledgePart>();
            if (knowledge?.StarterBookGranted == true) return false;
            bool HasStarter(Entity item) => item?.BlueprintName == StarterBlueprint
                && item.GetPart<RecipeBookPart>() is { TeachAll: true };
            bool ownsBook = inventory.Objects.Any(item => HasStarter(item) || CarriedStorage.UsesCarriedContents(item)
                && item.GetPart<ContainerPart>().Contents.Any(HasStarter));
            if (!ownsBook)
            {
                var book = factory.CreateEntity(StarterBlueprint);
                if (!HasStarter(book) || !inventory.AddWeightlessGrant(book)) return false;
            }
            if (knowledge == null)
            {
                knowledge = new RecipeKnowledgePart();
                player.AddPart(knowledge);
            }
            knowledge.StarterBookGranted = true;
            return true;
        }

        public override bool HandleEvent(GameEvent e)
        {
            bool listing = e.ID == "GetInventoryActions";
            string command = e.GetStringParameter("Command");
            if (!listing && (e.ID != "InventoryAction" || !OwnsInventoryReceipt(command))) return true;

            var reader = e.GetParameter<Entity>("Actor");
            var book = ParentEntity;
            var zone = reader?.SpatialZone;
            var requestedZone = e.GetParameter<Zone>("Zone");
            bool carried = CanReadCarried(reader, book);
            if (!carried && (requestedZone != null && requestedZone != zone || !CanReadGround(reader, zone))) return true;
            var readerCell = zone?.GetEntityCell(reader);
            var bookCell = carried ? null : zone.GetEntityCell(book);
            var knowledge = reader.GetPart<RecipeKnowledgePart>();
            bool all = TeachAll;
            string authored = RecipeIds;
            var factory = all ? null : CatalogueFor(zone);
            var ids = all ? Array.Empty<string>() : (authored ?? "").Split(',').Select(id => id.Trim())
                .Where(id => id.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
            var available = ResolveLessons(factory, ids);
            var pending = available.Where(lesson => knowledge?.Knows(lesson.RecipeId) != true).ToArray();
            bool hasLesson = all ? knowledge?.KnowsAll != true : pending.Length > 0;
            string quote = carried ? (all ? ReadCommand : Quote(reader, book, pending))
                : GroundQuote(reader, book, readerCell, bookCell, all, pending);
            if (listing)
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (hasLesson)
                {
                    string label = all ? (carried ? "read recipe book" : "read recipe book here")
                        : $"read ({RecipeCount(pending.Length)}): {pending[0].RecipeTitle}"
                        + (pending.Length > 1 ? " and more" : "");
                    string hint = all ? "List every recipe in Crafting. You still need materials."
                        : "Learn " + string.Join(", ", pending.Take(3).Select(lesson => lesson.RecipeTitle))
                            + (pending.Length > 3 ? " and " + (pending.Length - 3) + " more." : ".");
                    if (!carried) hint += " The book stays where it is.";
                    actions?.AddActionWithHint(ReadCommand, label, quote, hint, 'r', 20, time: ActionTime.OneAction);
                }
                else if (!all && ids.Length == 0)
                    actions?.AddDisabled(ReadCommand, "read recipe book", "no-lessons", "This book lists no recipes.", 'r', 20);
                else if (!all && factory == null)
                    actions?.AddDisabled(ReadCommand, "read recipe book", "recipe-catalogue-unavailable", "The recipe list is unavailable.", 'r', 20);
                else if (!all && available.Length == 0)
                    actions?.AddDisabled(ReadCommand, "read recipe book", "no-available-lessons", "The recipes in this book are unavailable.", 'r', 20);
                else
                    actions?.AddDisabled(ReadCommand, "read recipe book", "no-new-recipes",
                        "This book has no recipes left for you to learn.", 'r', 20);
                return true;
            }

            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (!hasLesson || command != quote && !(carried && command == ReadCommand)
                || tx == null || !tx.TryClaim(reader, reader, ReadCommand)
                || !tx.TryClaim(book, reader, ReadCommand)) return true;
            var pack = reader.GetPart<InventoryPart>();
            var packItems = pack?.Objects;
            var physical = book.GetPart<PhysicsPart>();
            string bookID = book.ID, readerID = reader.ID;
            string[] newIds = pending.Select(lesson => lesson.RecipeId).ToArray();
            tx.BeforeCommit(() => book.ID == bookID && reader.ID == readerID && book.GetPart<PhysicsPart>() == physical
                && TeachAll == all && RecipeIds == authored && reader.GetPart<InventoryPart>() == pack && pack?.Objects == packItems
                && reader.SpatialZone == zone && zone?.GetEntityCell(reader) == readerCell
                && (carried ? CanReadCarried(reader, book)
                    : CanReadGround(reader, zone) && zone.GetEntityCell(book) == bookCell
                        && command == GroundQuote(reader, book, readerCell, bookCell, all, pending))
                && reader.GetPart<RecipeKnowledgePart>() == knowledge && knowledge?.KnowsAll != true
                && (all || CatalogueFor(zone) == factory && newIds.SequenceEqual(ResolveLessons(factory, ids)
                    .Where(lesson => knowledge?.Knows(lesson.RecipeId) != true).Select(lesson => lesson.RecipeId))));
            tx.AfterCommit(() =>
            {
                var learned = knowledge ?? new RecipeKnowledgePart();
                learned.Learn(all, newIds);
                if (knowledge == null) reader.AddPart(learned);
                MessageLog.AddAnnouncement(all
                    ? "You read the God Recipe Book. All recipes are now listed in Crafting."
                    : "Learned " + RecipeCount(pending.Length) + "\n- "
                        + string.Join("\n- ", pending.Select(lesson => lesson.RecipeTitle)));
            });
            e.Handled = true;
            return false;
        }

        private bool IsBook(Entity book) => book != null && ParentEntity == book && book.GetPart<RecipeBookPart>() == this
            && book.Parts.Count(part => part is RecipeBookPart) == 1 && !LocalPorterReservationPart.Blocks(book);

        private bool CanReadCarried(Entity reader, Entity book)
            => IsBook(book) && WorldResourceActions.Carried(reader, book);

        internal bool CanReadGround(Entity reader, Zone zone, bool requireReach = true)
        {
            var book = ParentEntity;
            if (!IsBook(book) || string.IsNullOrEmpty(reader?.ID) || !WorldResourceActions.ActorCurrent(reader, zone)
                || requireReach && SpatialQuery.Distance(zone, reader, book) > 1
                || reader.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || WorldLocationContext.For(zone) is OverworldZoneManager manager && manager.ActiveZone != zone)
                return false;
            var stack = book.GetPart<StackerPart>();
            if (stack != null && (stack.ParentEntity != book || stack.StackCount <= 0)) return false;
            var cell = zone.GetEntityCell(book);
            return WorldResourceActions.DisclosedGroundOccupant(book, zone, cell)
                && cell.Objects.Count(item => item?.ID == book.ID) == 1
                && !book.HasPart<DraggedPart>() && !MaterialProcessService.IsProtected(book)
                && !ConcernItems.IsConsignment(book) && !book.HasPart<RegionalCargoPart>() && !book.HasPart<RentalPart>()
                && !book.HasTag("Owned") && !book.HasTag("NoTake") && !book.HasTag("QuestItem") && !book.HasTag("Quest")
                && !book.Properties.ContainsKey("Owner") && !book.Properties.ContainsKey("OwnerID")
                && !book.Properties.ContainsKey("QuestID")
                && reader.GetPart<InventoryPart>()?.Contains(book) != true;
        }

        private static EntityFactory CatalogueFor(Zone zone)
            => WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;

        private static InventoryAction[] ResolveLessons(EntityFactory factory, string[] ids)
        {
            if (factory == null || ids.Length == 0) return Array.Empty<InventoryAction>();
            var catalogue = PackRecipeCatalog.Build(factory).Actions;
            return ids.Select(id => catalogue.FirstOrDefault(row => row.RecipeId == id && !string.IsNullOrWhiteSpace(row.RecipeTitle)))
                .Where(row => row != null).ToArray();
        }

        private static string Quote(Entity reader, Entity book, InventoryAction[] pending)
            => QuotePrefix + Uri.EscapeDataString(reader.ID ?? "") + "|" + Uri.EscapeDataString(book.ID)
                + "|" + string.Join("|", pending.Select(lesson => Uri.EscapeDataString(lesson.RecipeId)));

        private static string GroundQuote(Entity reader, Entity book, Cell readerCell, Cell bookCell, bool all, InventoryAction[] pending)
            => Quote(reader, book, pending) + "|ground|"
                + Uri.EscapeDataString(bookCell.ParentZone.ZoneID ?? "") + "|"
                + Uri.EscapeDataString(WorldLocationContext.For(bookCell.ParentZone)?.Exploration?.WorldKey ?? "") + "|"
                + $"{readerCell.X},{readerCell.Y}|{bookCell.X},{bookCell.Y}|{(all ? "all" : "lessons")}";

        private static string RecipeCount(int count) => count == 1 ? "1 new recipe" : $"{count} new recipes";
    }
}
