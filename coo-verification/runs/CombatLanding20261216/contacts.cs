        private Entity SnakeAt(int x, int y)
        {
            var snake = Factory.CreateEntity("SariSnake");
            Assert.True(Zone.AddEntity(snake, x, y));
            return snake;
        }

        [TestCase("FireMoss", "fire moss", false)]
        [TestCase("FireMoss", "fire moss", true)]
        [TestCase("FrostLichen", "frost lichen", false)]
        [TestCase("FrostLichen", "frost lichen", true)]
        [TestCase("SparkRoot", "spark root", false)]
        [TestCase("SparkRoot", "spark root", true)]
        public void LandingIdentifiesTheLoadAndTheVisibleEntrantBeforeReactions(string cartridge, string load, bool pull)
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var device = LayEast(LoadedKit(cartridge));
            var snake = SnakeAt(12, 10);
            SnakeAt(10, 9);
            Zone.TileState.WriteCoating(11, 10, cartridge == "FireMoss" ? "oil" : "water", 50);
            MessageLog.Clear();
            if (pull) Assert.True(Skills.SkillCombatHelpers.TryPull(Actor, snake, Zone));
            else Assert.True(MovementSystem.TryMove(snake, Zone, -1, 0));
            var log = MessageLog.GetMessages();
            StringAssert.Contains("The " + load + " trap springs under sari-snake (east).", log.First(), string.Join("|", log));
            Assert.AreEqual(1, log.Count(line => line.Contains("trap springs")));
            Assert.IsNull(Zone.GetEntityCell(device));
            if (cartridge == "FrostLichen")
            {
                Assert.True(Zone.TileState.HasCoating(11, 10, "ice"));
                Assert.True(snake.HasEffect<FrozenEffect>());
            }
        }

        [TestCase("visible", "The fire moss trap springs under sari-snake.")]
        [TestCase("hidden entrant", "The fire moss trap springs.")]
        [TestCase("hidden duplicate", "The fire moss trap springs under sari-snake.")]
        [TestCase("hidden device", null)]
        [TestCase("dark", null)]
        [TestCase("unexplored", null)]
        public void EmptyGroundSpendsTheTrapWithoutLeakingContacts(string scenario, string expected)
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var device = LayEast(LoadedKit("FireMoss"));
            var snake = SnakeAt(12, 10);
            if (scenario == "hidden duplicate") SnakeAt(10, 9).GetPart<RenderPart>().Visible = false;
            if (scenario == "hidden entrant") snake.GetPart<RenderPart>().Visible = false;
            if (scenario == "hidden device") device.GetPart<RenderPart>().Visible = false;
            if (scenario == "dark") Zone.GetCell(11, 10).IsVisible = false;
            if (scenario == "unexplored") Zone.GetCell(11, 10).Explored = false;
            int hp = snake.GetStatValue("Hitpoints");
            MessageLog.Clear();
            Assert.True(MovementSystem.ForceMoveTo(snake, Zone, 11, 10));
            Assert.True(MovementSystem.ForceMoveTo(snake, Zone, 12, 10));
            Assert.True(MovementSystem.ForceMoveTo(snake, Zone, 11, 10));
            var log = MessageLog.GetMessages().Where(s => s.Contains("trap")).ToArray();
            CollectionAssert.AreEqual(expected == null ? new string[0] : new[] { expected }, log);
            Assert.IsNull(Zone.GetEntityCell(device));
            Assert.AreEqual(hp, snake.GetStatValue("Hitpoints"));
        }

        [Test] public void BlockedPullLeavesTheTrapForTheNextRealStep()
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var trap = LayEast(LoadedKit("FrostLichen"));
            var snake = SnakeAt(12, 10);
            var blocker = SnakeAt(11, 10);
            MessageLog.Clear();
            Assert.False(Skills.SkillCombatHelpers.TryPull(Actor, snake, Zone));
            Assert.True(trap.GetPart<SpringTrapPart>().Armed);
            Assert.IsEmpty(MessageLog.GetMessages());
            Zone.RemoveEntity(blocker);
            Step();
            CollectionAssert.Contains(MessageLog.GetMessages(), "The frost lichen trap springs under you.");
        }

        [Test] public void LandingAtTheEdgeOfALargeBodyUsesTheFootThatTouchedTheTrap()
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var trap = LayEast(LoadedKit("SparkRoot"));
            var snake = Factory.CreateEntity("SariSnake");
            snake.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(Zone.AddEntity(snake, 13, 10));
            SnakeAt(10, 9);
            MessageLog.Clear();
            Assert.True(MovementSystem.ForceMoveTo(snake, Zone, 12, 10));
            CollectionAssert.Contains(MessageLog.GetMessages(), "The spark root trap springs under sari-snake (east).");
            Assert.IsNull(Zone.GetEntityCell(trap));
        }

        [Test] public void LandingReporterSeesASpentTrapAndCannotDoubleFireOrChangeTheLoad()
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var device = LayEast(LoadedKit("FrostLichen"));
            var trap = device.GetPart<SpringTrapPart>();
            Zone.TileState.WriteCoating(11, 10, "water", 50);
            int calls = 0;
            var before = MessageLog.OnMessage;
            try
            {
                MessageLog.OnMessage = line =>
                {
                    if (!line.Contains("trap springs")) return;
                    Assert.AreEqual(1, ++calls);
                    Assert.False(trap.Armed);
                    Assert.False(Zone.TileState.HasCoating(11, 10, "ice"));
                    trap.Kind = "heat";
                    var e = GameEvent.New("EntityEnteredCell");
                    e.SetParameter("Actor", (object)Actor);
                    e.SetParameter("Cell", (object)Zone.GetCell(11, 10));
                    device.FireEventAndRelease(e);
                };
                Step();
            }
            finally { MessageLog.OnMessage = before; }
            Assert.AreEqual(1, calls);
            Assert.True(Zone.TileState.HasCoating(11, 10, "ice"));
            Assert.IsNull(Zone.GetEntityCell(device));
        }
