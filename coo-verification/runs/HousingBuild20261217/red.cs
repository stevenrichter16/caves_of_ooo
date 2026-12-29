        [Test] public void HousingBuildFromThePackShowsAvailableStockAndKeepsSinglePlacement()
        {
            RevealPanelSite();
            var selected = Carry("TimberWallPanel");
            var rows = SetDownRows(selected).Select(a => a.Command).ToArray();
            Assert.AreEqual(8, rows.Length);
            StringAssert.Contains("(1)", Actions(selected).Single(a => a.Name == "BuildPanels").Display);
            var other = Carry("TimberWallPanel");
            StringAssert.Contains("(2)", Actions(selected).Single(a => a.Name == "BuildPanels").Display);
            CollectionAssert.AreEquivalent(rows, SetDownRows(selected).Select(a => a.Command));
            Assert.False(World(selected).Any(a => a.Name == "BuildPanels"));
            Assert.True(Act(selected, SetDownRow(selected, "north")));
            Assert.False(World(selected).Any(a => a.Name == "BuildPanels"));
            Assert.True(Pack.Objects.Contains(other));
        }

        [TestCase("damage")] [TestCase("mark")] [TestCase("other")] [TestCase("loan")]
        [TestCase("claimed")] [TestCase("effect")] [TestCase("duplicate")]
        public void HousingBuildNeverVolunteersTheWrongPanel(string why)
        {
            RevealPanelSite();
            var selected = Carry("TimberWallPanel");
            var other = Carry(why == "other" ? "HingedTimberDoor" : "TimberWallPanel");
            if (why == "damage") --other.GetPart<DestructiblePart>().HP;
            if (why == "mark") other.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "North" });
            if (why == "claimed") other.SetTag("Owned", "true");
            if (why == "loan") other.Properties["OwnerID"] = "neighbour";
            if (why == "effect") other.ApplyEffect(new BrokenEffect());
            if (why == "duplicate") Pack.Objects.Add(other);
            StringAssert.Contains("(1)", Actions(selected).Single(a => a.Name == "BuildPanels").Display);
            if (why != "mark" && why != "duplicate")
                Assert.False(Actions(other).Any(a => a.Name == "BuildPanels"));
            Assert.IsEmpty(Held());
        }

        [Test] public void HousingBuildRecoveredAndNewWholePanelsCanWorkTogether()
        {
            RevealPanelSite();
            var first = Standing("TimberWallPanel", "northwest");
            Assert.True(Act(first, World(first).Single(a => a.Name == "TakeUpFixture").Command));
            var second = Carry("TimberWallPanel");
            StringAssert.Contains("(2)", Actions(first).Single(a => a.Name == "BuildPanels").Display);
            StringAssert.Contains("(2)", Actions(second).Single(a => a.Name == "BuildPanels").Display);
            Assert.AreEqual(1, first.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.AreEqual(0, second.GetPart<PackableFixturePart>().PlacementSerial);
        }

