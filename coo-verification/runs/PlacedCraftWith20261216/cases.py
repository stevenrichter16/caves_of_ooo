exec(open(__file__.replace("cases.py","edit.py")).read().split("s=g/'Stations")[0])
c=Path("Assets/Tests/EditMode/Presentation/Input/GameAuditCraftingFlowTests.cs")
sub(c,'''            var wood = Carry("SalvagedTimber", 6);
            Assert.False(FocusIngredient(wood).Single(a => a.RecipeId == "make_wooden_chest").IsDisabled);''','''            var wood = Carry("SalvagedTimber", 6);
            var prior = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                Assert.False(FocusIngredient(wood).Single(a => a.RecipeId == "make_wooden_chest").IsDisabled);
            }
            finally { SeedPart.Factory = prior; }''')
sub(c,'        void OpenRecipes()', '''        [TestCase("make_hand_pump")] [TestCase("make_hand_sieve")] [TestCase("make_cargo_sled")]
        [TestCase("make_hand_bellows")] [TestCase("make_field_haft_bellows")]
        [TestCase("make_hearth_nozzle")] [TestCase("make_discharge_rod")] [TestCase("make_steam_condenser")]
        public void CraftWithFindsEveryInputOfBenchToolsWithoutAStation(string id)
        {
            var recipe = MaterialProcessRegistry.Get(id);
            Assert.True(Zone.MoveEntity(Station, 5, 5));
            foreach (var blueprint in recipe.AdditionalInputBlueprints.Prepend(recipe.SourceBlueprint))
            {
                var item = Inventory.Objects.FirstOrDefault(i => i.BlueprintName == blueprint) ?? Carry(blueprint, 1);
                var actions = FocusIngredient(item);
                Assert.That(actions.Any(a => a.RecipeId == id), Is.True, id + " / " + blueprint);
                Assert.That(actions.Where(a => a.RecipeId == id).All(a => a.IsDisabled), Is.True);
            }
        }

        [Test]
        public void CraftWithGroveRedDoesNotPromiseMendingFromAToxicIngredient()
        {
            var herb = Carry("GroveRed");
            var actions = FocusIngredient(herb);
            Assert.False(actions.Any(a => a.RecipeId == "brew:brew_mending"));
            Assert.True(actions.Any(a => a.RecipeId.StartsWith("brew:")));
        }

        [Test]
        public void CraftWithWeaponCombinationOpensTheHandPickerWithoutSpendingOrMarking()
        {
            Assert.True(Zone.MoveEntity(Station, 6, 4));
            Assert.True(FocusIngredient(Steel).Any(a => a.RecipeId == "forge:assembly"));
            CraftFocused("forge:assembly");
            Assert.AreEqual("Forge", Get("_craftingMode").ToString());
            Assert.AreEqual(Row(Steel), Get("_craftCursorIndex"));
            Assert.False(CraftingMarkPart.IsMarked(Steel));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void CraftWithAnvilMustBeNearbyOnAnotherTile()
        {
            var anvil = Item("SmithAnvil");
            Assert.True(Zone.AddEntity(anvil, 10, 10));
            Assert.Null(StationQuery.Resolve(Player, Zone, "anvil-dressing"));
            Assert.True(Zone.MoveEntity(anvil, 9, 9));
            Assert.AreSame(anvil, StationQuery.Resolve(Player, Zone, "anvil-dressing"));
            Assert.True(Zone.MoveEntity(anvil, 8, 10));
            Assert.Null(StationQuery.Resolve(Player, Zone, "anvil-dressing"));
        }

        void OpenRecipes()''')
