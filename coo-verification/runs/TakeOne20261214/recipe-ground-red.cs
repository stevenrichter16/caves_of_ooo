        [TestCase("GodRecipeBook")]
        [TestCase("LanternOilRecipe")]
        public void AnUnreadRecipeBookInPlainSightOffersOneActionToReadItHere(string blueprint)
        {
            var book = Carry(blueprint);
            Assert.True(Pack.RemoveObject(book));
            Assert.True(Zone.AddEntity(book, 10, 11));
            var row = WorldInteractionSystem.GatherActions(book, Actor).SingleOrDefault(action =>
                action.Name == RecipeBookPart.ReadCommand && !action.IsDisabled);
            Assert.NotNull(row, "The readable book belongs to the adjacent visible floor.");
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreSame(Zone.GetCell(10, 11), Zone.GetEntityCell(book));
            Assert.False(Actor.GetPart<RecipeKnowledgePart>()?.Knows("make_ward_oil") == true);
        }

