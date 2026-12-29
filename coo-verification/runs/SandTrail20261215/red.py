from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/RouteWorkToolsTests.cs')
s=p.read_text()
i=s.index('        [Test] public void SandMarkSpendsOneUnit')
s=s[:i]+'''        [TestCase("loose")] [TestCase("coating")] [TestCase("pool")]
        [TestCase("mark")] [TestCase("hidden mark")] [TestCase("hidden item")]
        public void TrailNotePreviewGivesOneLocalReasonAndKeepsItsSand(string obstacle)
        {
            Bed(10, 10, false);
            var sand = Carry("SilverSand");
            var cell = Zone.GetEntityCell(Actor);
            if (obstacle == "coating") Zone.TileState.WriteCoating(10, 10, "water", 4);
            else if (obstacle == "pool") Pool(1, "water", 10, 10);
            else
            {
                var item = Place(obstacle.EndsWith("mark") ? "TrailMark" : "Torch", 10, 10);
                if (obstacle.StartsWith("hidden")) item.GetPart<RenderPart>().Visible = false;
            }
            var bag = Actions(sand);
            Assert.False(bag.Any(a => a.Command.StartsWith("MakeTrailMark|")));
            var row = bag.Single(a => a.DisabledCode == "trail_ground");
            Assert.That(row.Display, Does.Contain("mark"));
            Assert.That(row.DisabledReason, Does.Contain("clear").And.Not.Contain("torch"));
            Assert.AreEqual(obstacle == "mark", row.DisabledReason.ToLowerInvariant().Contains("brush"));
            Assert.True(row.IsDisabled);
            Assert.True(row.ActsOnCell(10, 10));
            Assert.AreEqual(row.DisabledReason, row.Hint);
            var ground = CellMenu(10, 10).Single(a => a.DisabledCode == "trail_ground");
            Assert.AreSame(sand, ground.Via);
            Assert.AreEqual(row.DisabledReason, ground.DisabledReason);
            Assert.False(CellMenu(11, 10).Any(a => a.DisabledCode == "trail_ground"));
            Assert.False(Act(sand, row.Command));
            Assert.AreEqual(1, Count("SilverSand"));
            Assert.True(bag.Any(a => a.Command.StartsWith("ScatterGrit|") && !a.IsDisabled));
        }

        [TestCase("empty")] [TestCase("invisible")] [TestCase("unexplored")]
        [TestCase("foreign")] [TestCase("missing factory")] [TestCase("other grit")]
        public void TrailNotePreviewRequiresAnAvailableToolAndVisibleOrigin(string why)
        {
            Bed(10, 10, false);
            Place("Torch", 10, 10);
            var sand = Carry(why == "other grit" ? "CoarseGrit" : "SilverSand");
            var cell = Zone.GetEntityCell(Actor);
            if (why == "invisible") cell.IsVisible = false;
            if (why == "unexplored") cell.Explored = false;
            if (why == "empty") sand.GetPart<StackerPart>().StackCount = 0;
            if (why == "foreign") Pack.RemoveObject(sand);
            var factory = HarvestablePart.Factory;
            try
            {
                if (why == "missing factory") HarvestablePart.Factory = null;
                Assert.False(Actions(sand).Any(a => a.DisabledCode == "trail_ground" || a.Command.StartsWith("MakeTrailMark|")));
            }
            finally { HarvestablePart.Factory = factory; }
        }

        [Test] public void TrailNotePreviewReplacesStaleQuotesAndRecoversEveryChoice()
        {
            Bed(10, 10, false);
            var sand = Carry("SilverSand");
            var old = Choice(sand, "MakeTrailMark|north|");
            var torch = Place("Torch", 10, 10);
            Assert.AreEqual(1, Actions(sand).Count(a => a.DisabledCode == "trail_ground"));
            Zone.RemoveEntity(torch);
            Assert.False(Act(sand, old));
            var rows = Actions(sand);
            Assert.False(rows.Any(a => a.DisabledCode == "trail_ground"));
            CollectionAssert.AreEquivalent(new[] { "north", "east", "south", "west", "exit", "water", "danger" },
                rows.Where(a => a.Command.StartsWith("MakeTrailMark|")).Select(a => a.Command.Split('|')[1]));
            Assert.True(Act(sand, rows.Single(a => a.Command.StartsWith("MakeTrailMark|north|")).Command));
            Assert.AreEqual(0, Count("SilverSand"));
        }

'''+s[i:]
p.write_text(s)
