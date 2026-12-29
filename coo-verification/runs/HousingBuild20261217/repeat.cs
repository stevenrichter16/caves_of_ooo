        [Test] public void HousingBuildSelectedFirstThenPinTheActualNextPiece()
        {
            RevealPanelSite();
            var other = Carry("TimberWallPanel");
            var first = Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            var late = Carry("TimberWallPanel");
            Assert.AreSame(first, run.Piece);
            Assert.AreEqual(2, run.Left);
            var here = Zone.GetEntityCell(Actor);
            Assert.IsNull(run.Quote(here, out string why));
            Assert.IsNotEmpty(why);
            Assert.IsNull(run.Quote(Zone.GetCell(AX + 2, AY), out _));
            var west = Zone.GetCell(AX - 1, AY);
            var corner = Zone.GetCell(AX - 1, AY - 1);
            var quote = run.Quote(corner, out _);
            Assert.AreEqual(SetDownRow(first, "northwest"), quote);
            Assert.False(run.Advance(corner));
            Assert.True(Act(first, quote));
            Assert.True(run.Advance(corner));
            Assert.AreSame(other, run.Piece);
            Assert.AreEqual(1, run.Left);
            Assert.IsNull(run.Quote(corner, out _));
            Assert.AreEqual(SetDownRow(other, "west"), run.Quote(west, out _));
            Assert.True(Act(other, run.Quote(west, out _)));
            Assert.False(run.Advance(west));
            Assert.AreEqual(0, run.Left);
            Assert.True(Pack.Objects.Contains(late));
            CollectionAssert.AreEquivalent(new[] { first, other }, Held());
        }

        [TestCase("dark")] [TestCase("occupied")] [TestCase("loan")] [TestCase("loss")]
        [TestCase("new mark")] [TestCase("injury")] [TestCase("displaced")] [TestCase("damage")]
        public void HousingBuildRechecksThePlayerAndTheSelectedPiece(string change)
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            var spare = Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            var target = Zone.GetCell(AX - 1, AY);
            Assert.IsNotNull(run.Quote(target, out _));
            if (change == "dark") target.IsVisible = false;
            if (change == "occupied") Place("StoneWall", AX - 1, AY);
            if (change == "loan") first.SetTag("Owned", "true");
            if (change == "loss") Pack.Objects.Remove(first);
            if (change == "new mark") first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.ColorMark, ColorIndex = 4 });
            if (change == "injury") Actor.GetStat("Hitpoints").Penalty++;
            if (change == "displaced") Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            if (change == "damage") --first.GetPart<DestructiblePart>().HP;
            Assert.IsNull(run.Quote(target, out _));
            Assert.AreSame(first, run.Piece);
            Assert.True(Pack.Objects.Contains(spare));
            Assert.IsEmpty(Held());
        }

