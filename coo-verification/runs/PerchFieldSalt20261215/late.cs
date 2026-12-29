        private sealed class ChangeAtPayment : Part
        {
            public Entity Ingredient;
            public bool Freeze;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction") return true;
                if (Freeze) Ingredient.ApplyEffect(new FrozenEffect(1));
                else Ingredient.AddPart(new LocalPorterReservationPart());
                return true;
            }
        }

        [TestCase(true, "first")] [TestCase(true, "second")] [TestCase(true, "salt")]
        [TestCase(false, "first")] [TestCase(false, "second")] [TestCase(false, "salt")]
        public void NewlyFrozenOrPromisedFoodIsNotPaidEvenDuringTheAction(bool freeze, string which)
        {
            var fish = Carry("LakePerch");
            var other = Carry("CutlassPerch");
            var salt = Two("PaleSalt");
            var changed = which == "first" ? fish : which == "second" ? other : salt;
            var source = freeze ? salt : fish;
            var quote = Actions(source).Single(a => a.Name == "SaltCure");
            Actor.AddPart(new ChangeAtPayment { Ingredient = changed, Freeze = freeze });
            Assert.False(Act(source, quote.Command));
            Assert.True(Pack.Objects.Contains(fish) && Pack.Objects.Contains(other) && Pack.Objects.Contains(salt));
            Assert.AreEqual(2, Count("PaleSalt"));
            Assert.AreEqual(0, Count(Product));
            Assert.True(freeze ? changed.HasEffect<FrozenEffect>() : changed.HasPart<LocalPorterReservationPart>());
        }

