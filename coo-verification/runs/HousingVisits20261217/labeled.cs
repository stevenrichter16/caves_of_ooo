        [TestCase(true)] [TestCase(false)]
        public void HousingVisitsTwoMarkedBoxesInOneRoomStayIdentifiable(bool named)
        {
            RevealPanelSite();
            var first = Standing("CampBox", "east");
            var second = Standing("CampBox", "west");
            if (named) Assert.True(Act(second, NameRow(second).Command));
            first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "Tools" });
            second.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "Bait" });
            var stack = Factory.CreateEntity("LakePerch");
            stack.GetPart<StackerPart>().StackCount = 4;
            Assert.True(second.GetPart<ContainerPart>().AddItem(stack));
            var (x, y, _) = WorldMap.FromZoneID(wildId);
            foreach (var note in new[] { HeldFixtureReader.ArrivalNote(wild), HeldFixtureReader.MapNotes(manager, x, y).Single() })
            {
                StringAssert.Contains("empty box [Tools]", note);
                StringAssert.Contains("box holds 4 [Bait]", note);
                StringAssert.DoesNotContain("perch", note);
                Assert.AreEqual(named, note.Contains("Home"));
            }
            Assert.AreEqual(4, stack.GetPart<StackerPart>().StackCount);
        }

