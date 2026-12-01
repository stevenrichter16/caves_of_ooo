using System;
using System.Linq;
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
            if (!CanRead(reader, book)) return true;
            var knowledge = reader.GetPart<RecipeKnowledgePart>();
            bool all = TeachAll;
            string authored = RecipeIds;
            var zone = reader.SpatialZone;
            var factory = all ? null : CatalogueFor(zone);
            var ids = all ? Array.Empty<string>() : (authored ?? "").Split(',').Select(id => id.Trim())
                .Where(id => id.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
            var available = ResolveLessons(factory, ids);
            var pending = available.Where(lesson => knowledge?.Knows(lesson.RecipeId) != true).ToArray();
            bool hasLesson = all ? knowledge?.KnowsAll != true : pending.Length > 0;
            string quote = all ? ReadCommand : Quote(reader, book, pending);
            if (listing)
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (hasLesson)
                {
                    string label = all ? "read recipe book" : $"read ({RecipeCount(pending.Length)}): {pending[0].RecipeTitle}"
                        + (pending.Length > 1 ? " and more" : "");
                    string hint = all ? "Unlock the complete Crafting recipe list."
                        : "Learn " + string.Join(", ", pending.Take(3).Select(lesson => lesson.RecipeTitle))
                            + (pending.Length > 3 ? " and " + (pending.Length - 3) + " more." : ".");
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
            if (!hasLesson || command != ReadCommand && command != quote || tx == null || !tx.TryClaim(reader, reader, ReadCommand)
                || !tx.TryClaim(book, reader, ReadCommand)) return true;
            var pack = reader.GetPart<InventoryPart>();
            var physical = book.GetPart<PhysicsPart>();
            var cell = zone?.GetEntityCell(reader);
            string bookID = book.ID;
            string[] newIds = pending.Select(lesson => lesson.RecipeId).ToArray();
            tx.BeforeCommit(() => CanRead(reader, book) && book.ID == bookID && book.GetPart<PhysicsPart>() == physical
                && TeachAll == all && RecipeIds == authored && reader.GetPart<InventoryPart>() == pack
                && reader.SpatialZone == zone && zone?.GetEntityCell(reader) == cell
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

        private bool CanRead(Entity reader, Entity book) => WorldResourceActions.Carried(reader, book)
            && ParentEntity == book && book.GetPart<RecipeBookPart>() == this
            && book.Parts.Count(part => part is RecipeBookPart) == 1 && !LocalPorterReservationPart.Blocks(book);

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

        private static string RecipeCount(int count) => count == 1 ? "1 new recipe" : $"{count} new recipes";
    }
}
