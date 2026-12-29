        [TestCase("two names")] [TestCase("same name")] [TestCase("one unnamed")]
        [TestCase("empty")] [TestCase("foreign")] [TestCase("withdraw")] [TestCase("lift")]
        public void HousingVisitsAContinuousWallDoesNotPoolSupplies(string change)
        {
            RevealPanelSite();
            var home = Standing("CampBox", "north");
            Assert.True(Act(home, NameRow(home).Command));
            var food = Factory.CreateEntity("LakePerch");
            food.GetPart<StackerPart>().StackCount = 4;
            Assert.True(home.GetPart<ContainerPart>().AddItem(food));
            // The older box at the east end has the smaller ID, but is listed last.
            for (int i = 1; i < 10; ++i)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
                Standing("TimberWallPanel", "north");
            }
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            var workshop = Standing("CampBox", "north");
            if (change != "one unnamed")
                foreach (string name in HeldFixtureReader.CampNames)
                {
                    Assert.True(Act(workshop, NameRow(workshop).Command));
                    if (change == "same name" || name == "Workshop") break;
                }
            var contents = workshop.GetPart<ContainerPart>();
            var first = Factory.CreateEntity("Dagger");
            if (change != "empty")
            {
                Assert.True(contents.AddItem(first));
                Assert.True(contents.AddItem(Factory.CreateEntity("Dagger")));
            }
            if (change == "withdraw") Assert.True(contents.RemoveItem(first));
            Assert.AreEqual(2, HeldFixtureReader.ClustersIn(wildId, wild).Count);
            if (change == "foreign") workshop.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (change == "lift") Assert.True(Act(workshop, World(workshop).Single(a => a.Name == "TakeUpFixture").Command));
            var (x, y, _) = WorldMap.FromZoneID(wildId);
            var map = HeldFixtureReader.MapNotes(manager, x, y + 1).Single();
            StringAssert.Contains("1 north", map);
            foreach (var note in new[] { map, HeldFixtureReader.ArrivalNote(wild) })
            {
                StringAssert.DoesNotContain("panel", note);
                if (change is "foreign" or "lift")
                {
                    StringAssert.DoesNotContain("Workshop", note);
                    StringAssert.DoesNotContain("holds 2", note);
                    StringAssert.Contains("Home", note);
                    StringAssert.Contains("box holds 4", note);
                    continue;
                }
                string other = change == "same name" ? $"Home ({AX - 10},{AY - 1})"
                    : change == "one unnamed" ? $"Camp ({AX - 10},{AY - 1})" : "Workshop";
                string older = change == "same name" ? $"Home ({AX},{AY - 1})" : "Home";
                StringAssert.Contains(older + " (box holds 4)", note);
                StringAssert.Contains(other + (change == "empty" ? " (empty box)" : change == "withdraw" ? " (box holds 1)" : " (box holds 2)"), note);
            }
            Assert.AreEqual(4, food.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(9, Held().Count(PackableFixturePart.IsStructure));
        }

        [Test] public void HousingVisitsTheLastNamedFittingLeavesTheLaterBoxAndWallsAlone()
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "west");
            Assert.True(Act(bench, NameRow(bench).Command));
            var box = Standing("CampBox", "east");
            var panel = Standing("TimberWallPanel", "north");
            StringAssert.Contains("Home (camp bench, camp box)", HeldFixtureReader.ArrivalNote(wild));
            Assert.True(Act(bench, World(bench).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.AreEqual("You keep here: camp box.", HeldFixtureReader.ArrivalNote(wild));
            Assert.True(Act(box, World(box).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.IsNull(HeldFixtureReader.ArrivalNote(wild));
            Assert.AreSame(panel, Held().Single());
        }

