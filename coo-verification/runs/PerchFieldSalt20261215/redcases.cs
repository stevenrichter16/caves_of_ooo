        private Entity Mark(Entity item, string name)
        {
            item.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = name, ColorIndex = 2 });
            return item;
        }

        [TestCase("LakePerch", "LakePerch")]
        [TestCase("CutlassPerch", "CutlassPerch")]
        [TestCase("CutlassPerch", "LakePerch")]
        public void StartFromTheExactSaltWithoutAddingAnyRecipeRows(string first, string second)
        {
            var keep = Mark(Carry("PaleSalt"), "Trade");
            var salt = Mark(Carry("PaleSalt"), "Lunch");
            var fish = first == second ? Two(first) : Carry(first);
            if (first != second) Carry(second);
            var row = Actions(salt).Single(a => a.Name == "SaltCure");
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(row.RecipeId, Is.Null.Or.Empty);
            Assert.That(row.Hint, Does.Contain("Lunch").And.Not.Contain("Trade"));
            Assert.That(Actions(fish).Count(a => a.RecipeId == "cure:" + Product), Is.EqualTo(1));
            Assert.False(Act(keep, row.Command));
            Assert.True(Act(salt, row.Command));
            Assert.True(Pack.Objects.Contains(keep));
            Assert.False(Pack.Objects.Contains(salt));
            Assert.AreEqual(0, Count(first) + Count(second));
            Assert.AreEqual(1, Count(Product));
            Assert.False(Act(keep, row.Command));
        }

        [Test]
        public void QuoteEachSpeciesPairOnceAndShowBothMarkedStacks()
        {
            var salt = Carry("PaleSalt");
            var rare = Two("CutlassPerch");
            Mark(Carry("LakePerch"), "Trap");
            Mark(Carry("LakePerch"), "Pond");
            var rows = Actions(salt).Where(a => a.Name == "SaltCure").ToArray();
            Assert.AreEqual(3, rows.Length);
            Assert.That(rows[0].Hint, Does.Contain("Trap").And.Contain("Pond").And.Not.Contain("cutlass"));
            Assert.That(rows.Select(a => a.Display).Distinct().Count(), Is.EqualTo(3));
            Assert.True(Act(salt, rows[0].Command));
            Assert.AreEqual(2, rare.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, Count(Product));
        }

        [TestCase("removed")] [TestCase("reserved")] [TestCase("salt")] [TestCase("smaller")] [TestCase("veto")]
        public void CureFromSaltNeverReplacesTheQuotedInputsOrPartiallyPays(string change)
        {
            var salt = Mark(Carry("PaleSalt"), "Use");
            var fish = Two("LakePerch");
            var quote = Actions(salt).Single(a => a.Name == "SaltCure").Command;
            var spare = Two("CutlassPerch");
            var spareSalt = Mark(Carry("PaleSalt"), "Spare");
            if (change == "removed") Assert.True(Pack.RemoveObject(fish));
            if (change == "reserved") fish.AddPart(new LocalPorterReservationPart());
            if (change == "salt") salt.AddPart(new LocalPorterReservationPart());
            if (change == "smaller") fish.GetPart<StackerPart>().StackCount = 1;
            if (change == "veto") FailAfter();
            Assert.False(Act(salt, quote));
            Assert.That(Count(Product), Is.Zero);
            Assert.That(Pack.Objects, Does.Contain(salt).And.Contain(spareSalt).And.Contain(spare));
            Assert.AreEqual(change != "removed", Pack.Objects.Contains(fish));
            Assert.AreEqual(change == "smaller" ? 1 : 2, fish.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, Count("CutlassPerch"));
        }

        [Test]
        public void NameOnlyTheActualShortageAndDoNotAcceptGlacierSalt()
        {
            var ice = Carry("GlacierSalt");
            var fish = Two("LakePerch");
            Assert.False(Actions(ice).Any(a => a.Name == "SaltCure"));
            var missing = Actions(fish).Single(a => a.Name == "SaltCure");
            Assert.That(missing.DisabledReason, Does.Contain("1 pale-salt").And.Not.Contains("perch"));
            fish.GetPart<StackerPart>().StackCount = 1;
            var salt = Carry("PaleSalt");
            var other = Carry("CutlassPerch");
            other.AddPart(new LocalPorterReservationPart());
            foreach (var from in new[] { salt, fish })
                Assert.That(Actions(from).Single(a => a.Name == "SaltCure").DisabledReason,
                    Does.Contain("1 more fresh perch").And.Not.Contain("pale-salt"));
            fish.AddPart(new LocalPorterReservationPart());
            Assert.That(Actions(salt).Single(a => a.Name == "SaltCure").DisabledReason, Does.Contain("2 fresh perch"));
        }

