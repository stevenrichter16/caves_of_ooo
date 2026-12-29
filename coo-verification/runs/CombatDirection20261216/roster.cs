        void PointEast(InputHandler input, Gamepad pad, bool attack)
        {
            var state = new GamepadState { leftStick = UnityEngine.Vector2.right };
            if (attack) state = state.WithButton(GamepadButton.LeftShoulder);
            InputSystem.QueueStateEvent(pad, state);
            InputSystem.Update();
            Tick(input);
        }

        [TestCase(true)] [TestCase(false)]
        public void AnEnforcingGuardCanBeSelectedWithoutCreatingPermanentHostility(bool active)
        {
            SetupGuard();
            if (active) Enforce();
            var input = Input();
            Zone.GetCell(11,10).IsVisible = Zone.GetCell(11,10).Explored = true;
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.Update(); Tick(input);
            PointEast(input, pad, false);
            PointEast(input, pad, true);
            Assert.AreEqual(active ? 1 : 0, playerProbe.Strikes);
            Assert.AreEqual(active ? 1 : 0, playerProbe.Ends);
            Assert.False(brain.IsPersonallyHostileTo(Player));
        }

        [Test]
        public void EveryDisclosedLivingCreatureWithAHostileContactCanBeSelected()
        {
            var input = Input();
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.Update(); Tick(input);
            var probe = new TerritoryStrikeProbe(); Player.AddPart(probe);
            var first = Item("SariSnake");
            first.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            Assert.True(Zone.AddEntity(first,10,11));
            foreach (int y in new[] {10,11}) for (int x = 10; x <= 11; x++)
                Zone.GetCell(x,y).IsVisible = Zone.GetCell(x,y).Explored = true;
            int count = 0;
            foreach (var bp in Factory.Blueprints.Values.ToArray())
            {
                if (!bp.Tags.ContainsKey("Creature") || !bp.Parts.ContainsKey("Physics")
                    || !bp.Parts.ContainsKey("Render")) continue;
                var actor = Item(bp.Name);
                if (actor.HasTag("Player") || actor.GetStatValue("Hitpoints", 0) <= 0
                    || actor.GetPart<RenderPart>()?.Visible != true || actor.GetPart<LockPart>()?.IsLocked == true) continue;
                var hostility = actor.GetPart<BrainPart>();
                if (hostility == null) continue;
                hostility.SetPersonallyHostile(Player, false);
                Assert.True(Zone.AddEntity(actor, 11, 10), bp.Name);
                PointEast(input, pad, false);
                PointEast(input, pad, true);
                Assert.AreSame(actor, probe.Defender, bp.Name);
                Assert.AreEqual(++count, probe.Strikes, bp.Name);
                Assert.AreEqual(count, probe.Ends, bp.Name);
                Assert.True(Zone.RemoveEntity(actor));
            }
            Assert.Greater(count, 0);
            TestContext.WriteLine("Disclosed hostile creature variants checked: " + count);
        }

