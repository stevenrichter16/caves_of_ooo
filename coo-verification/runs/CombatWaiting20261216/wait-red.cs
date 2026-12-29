        Entity WaitThreat()
        {
            var enemy = Creature("unpublished identity", true);
            enemy.GetPart<BrainPart>().SetPersonallyHostile(player);
            Assert.True(zone.AddEntity(enemy, 12, 10));
            return enemy;
        }

        void SelectWait(int row)
        {
            State(new GamepadState { leftTrigger = 1 }.WithButton(GamepadButton.East));
            Assert.AreEqual("ControllerMenu", Mode);
            State(new GamepadState());
            for (int i = 0; i < row; i++)
            {
                State(new GamepadState().WithButton(GamepadButton.DpadDown));
                State(new GamepadState());
            }
        }

        [TestCase(1)] [TestCase(2)]
        public void BothLongWaitsWarnBeforeConfirmationAndRefuseForFree(int row)
        {
            WaitThreat();
            int tick = turns.TickCount, energy = turns.GetEnergy(player);
            SelectWait(row);
            string preview = input.WorldActionMenuUI.HighlightedAction.Display;
            State(new GamepadState().WithButton(GamepadButton.South));
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(energy, turns.GetEnergy(player));
            StringAssert.Contains("enemy in sight", preview);
            StringAssert.DoesNotContain("unpublished", preview);
            Assert.AreEqual("Enemy in sight. Wait one turn at a time.", MessageLog.GetLast());
        }

        [TestCase(true)] [TestCase(false)]
        public void SingleWaitUnderThreatIsStillDeliberate(bool confirm)
        {
            WaitThreat();
            int tick = turns.TickCount;
            SelectWait(0);
            Assert.AreEqual("Wait one turn", input.WorldActionMenuUI.HighlightedAction.Display);
            State(new GamepadState().WithButton(confirm ? GamepadButton.South : GamepadButton.East));
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual(confirm, turns.TickCount > tick);
        }

        [TestCase(true)] [TestCase(false)]
        public void ThreatChangedWhileChoosingIsRechecked(bool appeared)
        {
            var enemy = WaitThreat();
            enemy.GetPart<RenderPart>().Visible = !appeared;
            int tick = turns.TickCount;
            SelectWait(1);
            string preview = input.WorldActionMenuUI.HighlightedAction.Display;
            enemy.GetPart<RenderPart>().Visible = appeared;
            State(new GamepadState().WithButton(GamepadButton.South));
            Invoke("StepControllerTravel");
            Assert.AreEqual(!appeared, turns.TickCount > tick);
            StringAssert.Contains(appeared ? "stops for danger" : "enemy in sight", preview);
            if (appeared) Assert.AreEqual("Enemy in sight. Wait one turn at a time.", MessageLog.GetLast());
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void InvisibleDeadAndPassiveContactsDoNotBlockWait(int kind)
        {
            var enemy = WaitThreat();
            if (kind == 0) zone.GetCell(12, 10).IsVisible = false;
            if (kind == 1) enemy.GetPart<RenderPart>().Visible = false;
            if (kind == 2) enemy.GetStat("Hitpoints").BaseValue = 0;
            if (kind == 3) { var brain = enemy.GetPart<BrainPart>(); brain.PersonalEnemies.Clear(); brain.Passive = true; }
            SelectWait(2);
            StringAssert.Contains("stops for danger", input.WorldActionMenuUI.HighlightedAction.Display);
        }

        [Test] public void UnsafeFootingDoesNotIdentifyAnythingUnseen()
        {
            var risk = new Entity { BlueprintName = "private source" };
            risk.AddPart(new SpikeTrapTriggerPart());
            Assert.True(zone.AddEntity(risk, 10, 10));
            int tick = turns.TickCount;
            SelectWait(1);
            string preview = input.WorldActionMenuUI.HighlightedAction.Display;
            State(new GamepadState().WithButton(GamepadButton.South));
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual("Wait 10 turns (unsafe here)", preview);
            Assert.AreEqual("Unsafe here. Wait one turn at a time.", MessageLog.GetLast());
        }

        [TestCase("OpenControllerPoints")] [TestCase("Explore")] [TestCase("Edge")] [TestCase("Point")]
        public void AutomaticDestinationsExplainAnEnemyInsteadOfClaimingNoRoute(string command)
        {
            WaitThreat();
            int tick = turns.TickCount;
            if (command == "OpenControllerPoints") Invoke(command);
            else
            {
                var mode = typeof(InputHandler).GetNestedType("ControllerTravelMode", BindingFlags.NonPublic);
                Invoke("BeginControllerTravel", Enum.Parse(mode, command), 1, 0);
            }
            Assert.AreEqual("Enemy in sight. Move one step at a time.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
        }

        [TestCase(true)] [TestCase(false)]
        public void InterruptedWaitStopsBeforeOneMoreTurn(bool injury)
        {
            var hp = player.GetStat("Hitpoints");
            hp.BaseValue = 10;
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            Invoke("StepControllerTravel");
            hp.BaseValue = 16;
            Invoke("StepControllerTravel");
            int tick = turns.TickCount;
            if (injury) hp.BaseValue = 14;
            else WaitThreat();
            Invoke("StepControllerTravel");
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(injury ? "You stop after losing health." : "Enemy in sight. Wait one turn at a time.", MessageLog.GetLast());
            if (injury) hp.BaseValue = 16;
            Invoke("StepControllerTravel");
            Assert.AreEqual(tick, turns.TickCount);
        }

        [Test] public void FinishingTenTurnsDiffersFromCancelling()
        {
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            for (int i = 0; i < 10; i++)
            {
                int before = turns.TickCount;
                Invoke("StepControllerTravel");
                Assert.Greater(turns.TickCount, before);
            }
            int tick = turns.TickCount;
            Invoke("StepControllerTravel");
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual("You finish waiting.", MessageLog.GetLast());
        }

