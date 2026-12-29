        Entity PlaceOpponent(int dx, int dy, bool hostile = true)
        {
            var target = Item("Creature");
            target.GetPart<PhysicsPart>().Solid = true;
            target.GetStat("Hitpoints").BaseValue = target.GetStat("Hitpoints").Max = 1000;
            if (hostile) target.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            var cell = Zone.GetCell(10 + dx, 10 + dy);
            cell.Explored = cell.IsVisible = true;
            Assert.True(Zone.AddEntity(target, cell.X, cell.Y));
            Assert.AreEqual(hostile, FactionManager.IsHostile(Player, target));
            return target;
        }

        [TestCase(1,0)] [TestCase(-1,0)] [TestCase(0,1)] [TestCase(0,-1)]
        [TestCase(1,1)] [TestCase(-1,1)] [TestCase(1,-1)] [TestCase(-1,-1)]
        public void RootDeniesRetreatButAllowsOneAdjacentResponse(int dx, int dy)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var opponent = PlaceOpponent(dx, dy);
            var input = Prepare(false, out var response);
            var hold = new RootedEffect(3);
            Assert.True(Player.ApplyEffect(hold, null, Zone));
            hold.JustApplied = false;
            int tick = input.TurnManager.TickCount;
            Call(input, "ExecuteMovementStep", -dx, -dy);
            Assert.AreEqual(0, probe.Attempts);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(3, hold.Duration);
            Assert.AreEqual(0, response.Turns);
            Call(input, "ExecuteMovementStep", dx, dy);
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual(1, response.Turns);
            Assert.AreEqual(tick + 10, input.TurnManager.TickCount);
            Assert.AreEqual(TurnManager.ActionThreshold, input.TurnManager.GetEnergy(Player));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(2, hold.Duration);
            Assert.True(Zone.GetCell(10 + dx, 10 + dy).Objects.Contains(opponent));
        }

        [TestCase(false)] [TestCase(true)]
        public void AttackingInPlaceDoesNotAttemptToEscapeAGrip(bool rootedToo)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var opponent = PlaceOpponent(1, 0);
            var input = Prepare(false, out var response);
            var grip = new GrappledEffect(opponent, 0);
            Assert.True(Player.ApplyEffect(grip, opponent, Zone));
            if (rootedToo) Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual(-1, grip.LastAttemptTick, "Stationary combat must not use a movement roll.");
            Assert.False(grip.Broken);
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual(1, response.Turns);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
        }

        [TestCase("wall")] [TestCase("unseen")] [TestCase("hidden")]
        [TestCase("dead")] [TestCase("unexplored")] [TestCase("neutral")]
        [TestCase("departed")] [TestCase("nonblocking")] [TestCase("remote")]
        public void RootedInputCannotFindAFreeTargetOrActThroughAnObstruction(string kind)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var wall = new Entity { ID = "front" };
            if (kind == "wall")
            {
                wall.AddPart(new PhysicsPart { Solid = true });
                wall.AddPart(new DestructiblePart { HP = 100, MaxHP = 100 });
                Assert.True(Zone.AddEntity(wall, 11, 10));
            }
            int dx = kind == "remote" ? 2 : 1;
            var other = PlaceOpponent(dx, 0, kind != "neutral");
            var input = Prepare(false, out var response);
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            if (kind == "unseen") Zone.GetCell(11, 10).IsVisible = false;
            if (kind == "hidden") other.GetPart<RenderPart>().Visible = false;
            if (kind == "unexplored") Zone.GetCell(11, 10).Explored = false;
            if (kind == "dead") other.GetStat("Hitpoints").BaseValue = 0;
            if (kind == "departed") Zone.RemoveEntity(other);
            if (kind == "nonblocking") other.GetPart<PhysicsPart>().Solid = false;
            int tick = input.TurnManager.TickCount;
            Call(input, "ExecuteMovementStep", dx, 0);
            Assert.AreEqual(0, probe.Attempts);
            Assert.AreEqual(0, response.Turns);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            if (kind == "wall") Assert.AreEqual(100, wall.GetPart<DestructiblePart>().HP);
        }

        [TestCase("stun")] [TestCase("frozen")] [TestCase("paralysis")]
        [TestCase("hibernating")] [TestCase("sleep")]
        public void AFullActionBlockStillWinsWhileRooted(string kind)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            PlaceOpponent(1, 0);
            var input = Prepare(false, out var response);
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Effect block = kind switch
            {
                "stun" => new StunnedEffect(1),
                "frozen" => new FrozenEffect(0.08f),
                "paralysis" => new ParalyzedEffect(1),
                "hibernating" => new HibernatingEffect(1),
                _ => new AsleepByGasEffect(1)
            };
            Assert.True(Player.ApplyEffect(block, null, Zone));
            block.JustApplied = false;
            Assert.True(Player.GetPart<StatusEffectsPart>().IsActionBlocked());
            MessageLog.Clear();
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual(0, probe.Attempts);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(1, response.Turns, "The existing blocked turn still advances.");
            Assert.False(MessageLog.GetRecent(12).Any(s => s.Contains("adjacent foe")));
        }

