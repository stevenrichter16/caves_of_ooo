        sealed class TargetProbe : Part
        {
            public Entity First;
            public int Calls;
            public override string Name => "ControllerTargetProbe";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeMeleeAttack") return true;
                First ??= e.GetParameter<Entity>("Defender");
                Calls++;
                return false;
            }
        }

        Entity Opponent(int x, int y)
        {
            var enemy = Creature("sari-snake", true);
            enemy.ID = Guid.NewGuid().ToString("N");
            enemy.GetPart<BrainPart>().SetPersonallyHostile(player, false);
            Assert.True(zone.AddEntity(enemy, x, y));
            return enemy;
        }

        void PressAttack(int dx, int dy, bool force = false)
        {
            State(new GamepadState {leftStick = new Vector2(dx, -dy).normalized, leftTrigger = force ? 1 : 0}
                .WithButton(GamepadButton.LeftShoulder));
        }

        [TestCase(-1,-1)] [TestCase(0,-1)] [TestCase(1,-1)] [TestCase(-1,0)]
        [TestCase(1,0)] [TestCase(-1,1)] [TestCase(0,1)] [TestCase(1,1)]
        public void HighlightedDirectionWinsOverAnotherAdjacentEnemy(int dx, int dy)
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(10 - dx, 10 - dy);
            var chosen = Opponent(10 + dx, 10 + dy);
            int before = turns.TickCount;
            State(new GamepadState {leftStick = new Vector2(dx, -dy).normalized});
            Assert.AreEqual(before, turns.TickCount);
            PressAttack(dx, dy);
            Assert.AreSame(chosen, probe.First);
            Assert.AreEqual(1, probe.Calls);
            Assert.Greater(turns.TickCount, before, "A committed swing still costs its action, even if vetoed.");
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
            PressAttack(dx, dy);
            Assert.AreEqual(1, probe.Calls, "Holding LB must not swing twice.");
        }

        [TestCase("empty")] [TestCase("neutral")] [TestCase("concealed")] [TestCase("unseen")]
        [TestCase("dead")] [TestCase("handled")] [TestCase("moved")] [TestCase("removed")]
        [TestCase("not-creature")] [TestCase("wall")] [TestCase("locked")] [TestCase("out-of-bounds")]
        public void InvalidSelectionCannotRedirectOrSpendATurn(string kind)
        {
            if (kind == "out-of-bounds") Assert.True(zone.MoveEntity(player, Zone.Width-1, 10));
            var at = zone.GetEntityPosition(player);
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(at.x, 11);
            if (kind == "wall")
            {
                var wall = new Entity { ID = "wall" };
                wall.AddPart(new PhysicsPart { Solid = true });
                Assert.True(zone.AddEntity(wall, 11, 10));
            }
            var other = kind == "out-of-bounds" || kind == "empty" ? null : Opponent(11, 10);
            State(new GamepadState {leftStick=Vector2.right});
            if (kind == "neutral") other.GetPart<BrainPart>().PersonalEnemies.Clear();
            if (kind == "concealed") other.GetPart<RenderPart>().Visible = false;
            if (kind == "unseen") zone.GetCell(11,10).IsVisible = false;
            if (kind == "dead") other.GetStat("Hitpoints").BaseValue = 0;
            if (kind == "handled") other.SetTag("_DeathHandled");
            if (kind == "moved") Assert.True(zone.MoveEntity(other, 12, 10));
            if (kind == "removed") Assert.True(zone.RemoveEntity(other));
            if (kind == "not-creature") other.Tags.Remove("Creature");
            if (kind == "locked") other.AddPart(new LockPart { IsLocked = true });
            int tick = turns.TickCount, energy = turns.GetEnergy(player);
            PressAttack(1, 0);
            Assert.AreEqual(0, probe.Calls);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(energy, turns.GetEnergy(player));
            Assert.AreEqual(at, zone.GetEntityPosition(player));
            Assert.AreEqual("No visible enemy there.", MessageLog.GetLast());
            if (kind == "neutral") Assert.False(other.GetPart<BrainPart>().IsPersonallyHostileTo(player));
        }

        [Test] public void AVisibleFootprintCellCanBeChosenWithoutRevealingItsHiddenAnchor()
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(10,11);
            var big = Creature("wide", true); big.ID = "wide";
            big.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            big.GetPart<BrainPart>().SetPersonallyHostile(player, false);
            Assert.True(zone.AddEntity(big,12,10));
            zone.GetCell(12,10).IsVisible = false;
            PressAttack(1,0);
            Assert.AreSame(big, probe.First);
            Assert.AreEqual(1, probe.Calls);
            Assert.False(zone.GetCell(12,10).IsVisible);
        }

        [Test] public void ReleasingDirectionRestoresTheOrdinaryAdjacentShortcut()
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            var south = Opponent(10,11);
            int tick = turns.TickCount;
            State(new GamepadState {leftStick=Vector2.right});
            State(new GamepadState());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(0, probe.Calls);
            PressAttack(0,0);
            Assert.AreSame(south, probe.First);
            Assert.AreEqual(1, probe.Calls);
        }

        [Test] public void ADeliberateForceChordStillSelectsANeutral()
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(10,11);
            var neighbor = Creature("neighbor", true); neighbor.ID = "neighbor";
            Assert.True(zone.AddEntity(neighbor,11,10));
            PressAttack(1,0,true);
            Assert.AreSame(neighbor, probe.First);
            Assert.True(neighbor.GetPart<BrainPart>().IsPersonallyHostileTo(player));
        }

