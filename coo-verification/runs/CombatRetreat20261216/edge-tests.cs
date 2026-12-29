        [TestCase(true)] [TestCase(false)]
        public void HeldContactDependsOnTheVisibleEdgeOfALargeOpponent(bool edgeVisible)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var opponent = Item("Creature");
            opponent.GetPart<PhysicsPart>().Solid = true;
            opponent.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            opponent.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            opponent.GetStat("Hitpoints").BaseValue = opponent.GetStat("Hitpoints").Max = 1000;
            Assert.True(Zone.AddEntity(opponent, 8, 10));
            Assert.True(Zone.GetCell(9, 10).Occupants.Contains(opponent));
            var input = Prepare(false, out var response);
            Zone.GetCell(8, 10).Explored = Zone.GetCell(9, 10).Explored = true;
            Zone.GetCell(8, 10).IsVisible = !edgeVisible;
            Zone.GetCell(9, 10).IsVisible = edgeVisible;
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Call(input, "ExecuteMovementStep", -1, 0);
            Assert.AreEqual(edgeVisible ? 1 : 0, probe.Attempts);
            Assert.AreEqual(edgeVisible ? 1 : 0, response.Turns);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual((8, 10), Zone.GetEntityPosition(opponent));
        }

