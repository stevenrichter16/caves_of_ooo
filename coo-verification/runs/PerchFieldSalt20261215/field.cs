        private const string SaltPrefix = "CureFromSalt|";
        internal static bool IsSaltCommand(string value) => value?.StartsWith(SaltPrefix, StringComparison.Ordinal) == true;

        private static string NameOf(Entity item) => StorageLabels.ChoiceName(item, includeStackCount: false);

        private static InventoryAction Offer(InventoryActionList rows, Entity fish, Entity other, Entity salt, bool fromSalt)
        {
            const string action = "salt perch for the road";
            if (other == null || salt == null)
            {
                string need = fish == null ? "2 fresh perch" : other == null ? "1 more fresh perch" : "";
                if (salt == null) need += (need.Length == 0 ? "" : " and ") + "1 pale-salt";
                string help = other == null ? " Lake or cutlass perch works." : "";
                return rows.AddDisabled("SaltCure", action, "missing-ingredients", "Need " + need + "." + help + " No fire needed.");
            }

            string pair = fish == other ? "2 " + NameOf(fish) : "1 " + NameOf(fish) + " and 1 " + NameOf(other);
            string hint = "Use " + pair + " and 1 " + NameOf(salt) + ". Makes one 1 lb meal. No fire needed.";
            string command = (fromSalt ? SaltPrefix : Prefix) + Uri.EscapeDataString(fish.ID) + "|"
                + Uri.EscapeDataString(other.ID) + "|" + Uri.EscapeDataString(salt.ID);
            bool ordinary = fish.BlueprintName == "LakePerch" && other.BlueprintName == "LakePerch";
            return rows.AddActionWithHint("SaltCure", fromSalt ? "salt " + pair : action, command, hint,
                '\0', fromSalt && ordinary ? 19 : 18, time: ActionTime.OneAction);
        }

        internal static void AddAction(Entity actor, Entity fish, EntityFactory factory, InventoryActionList rows)
        {
            if (!AvailableFish(factory, actor, fish)) return;
            var pack = actor.GetPart<InventoryPart>();
            // Prefer the selected stack, then another of its species. The preview names both fish.
            var other = Count(fish) >= 2 ? fish : pack.Objects
                .Where(item => item != fish && AvailableFish(factory, actor, item))
                .OrderByDescending(item => item.BlueprintName == fish.BlueprintName).FirstOrDefault();
            var salt = pack.Objects.FirstOrDefault(item => AvailableSalt(actor, item));
            var row = Offer(rows, fish, other, salt, false);
            var preview = PackRecipeEffects.FromBlueprint(factory, Product);
            string name = MaterialProcessActions.Label(factory, Product);
            row.AsRecipe(PackRecipeCategory.Food, name, name, preview.Details, row.IsDisabled ? row.DisabledReason : row.Hint,
                preview.Highlights, preview.Purpose, Recipe);
        }

        internal static void AddFromSalt(Entity actor, Entity salt, EntityFactory factory, InventoryActionList rows)
        {
            if (rows == null || !AvailableSalt(actor, salt)) return;
            // One choice per species pair. Fish actions still own the recipe and allow selecting a specific catch.
            var kinds = actor.GetPart<InventoryPart>().Objects.Where(item => AvailableFish(factory, actor, item))
                .GroupBy(item => item.BlueprintName).Select(group => group.Take(2).ToArray()).ToArray();
            if (kinds.Length == 0 || (kinds.Length == 1 && kinds[0].Length == 1 && Count(kinds[0][0]) < 2))
            {
                Offer(rows, kinds.FirstOrDefault()?.First(), null, salt, true);
                return;
            }
            for (int i = 0; i < kinds.Length; i++)
            {
                var fish = kinds[i][0];
                var second = Count(fish) >= 2 ? fish : kinds[i].ElementAtOrDefault(1);
                if (second != null) Offer(rows, fish, second, salt, true);
                for (int j = i + 1; j < kinds.Length; j++)
                    Offer(rows, fish, kinds[j][0], salt, true);
            }
        }

