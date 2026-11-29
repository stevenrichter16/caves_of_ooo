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
    public sealed class RecipeBookPart : Part
    {
        public const string StarterBlueprint = "GodRecipeBook";
        public const string ReadCommand = "ReadRecipeBook";
        public override string Name => "RecipeBook";

        // A reference volume can cover the whole catalogue. Regional books list explicit IDs.
        public bool TeachAll;
        public string RecipeIds = "";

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
            if (!listing && (e.ID != "InventoryAction" || e.GetStringParameter("Command") != ReadCommand)) return true;

            var reader = e.GetParameter<Entity>("Actor");
            var book = ParentEntity;
            if (!WorldResourceActions.Carried(reader, book)) return true;
            var knowledge = reader.GetPart<RecipeKnowledgePart>();
            bool all = TeachAll;
            string authored = RecipeIds;
            var ids = (authored ?? "").Split(',').Select(id => id.Trim()).Where(id => id.Length > 0).ToArray();
            bool hasLesson = knowledge?.KnowsAll != true
                && (all || ids.Any(id => knowledge?.Knows(id) != true));
            if (listing)
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (hasLesson)
                    actions?.AddAction("ReadRecipeBook", "read recipe book", ReadCommand, 'r', 20, time: ActionTime.OneAction);
                else
                    actions?.AddDisabled("ReadRecipeBook", "read recipe book", "no-new-recipes",
                        "This book has no recipes left for you to learn.", 'r', 20);
                return true;
            }

            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (!hasLesson || tx == null || !tx.TryClaim(reader, reader, ReadCommand)
                || !tx.TryClaim(book, reader, ReadCommand)) return true;
            tx.BeforeCommit(() => book.GetPart<RecipeBookPart>() == this && ParentEntity == book
                && TeachAll == all && RecipeIds == authored && WorldResourceActions.Carried(reader, book)
                && reader.GetPart<RecipeKnowledgePart>() == knowledge && knowledge?.KnowsAll != true
                && (all || ids.Any(id => knowledge?.Knows(id) != true)));
            tx.AfterCommit(() =>
            {
                var learned = knowledge ?? new RecipeKnowledgePart();
                learned.Learn(all, ids);
                if (knowledge == null) reader.AddPart(learned);
                MessageLog.AddAnnouncement(all
                    ? "You read the God Recipe Book. All recipes are now listed in Crafting."
                    : "You read the book. Its recipes are now listed in Crafting.");
            });
            e.Handled = true;
            return false;
        }
    }
}
