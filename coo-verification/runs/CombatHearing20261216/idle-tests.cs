        [TestCase("PaleStalker")]
        [TestCase("PaleMatriarch")]
        public void HeardStep_SteppingOffFeltReopensAnIdleSearch(string name)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener(name, 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            clock.Set(traveler, 0, listener);
            var brain = listener.GetPart<BrainPart>();
            Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 15, 10));
            Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
            Assert.IsNull(brain.Target);
            Assert.IsInstanceOf<WaitGoal>(brain.PeekGoal());
            Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
            Assert.AreSame(traveler, brain.Target, "Stepping off the strip is audible.");
            Assert.AreEqual(16, brain.FindGoal<KillGoal>().LastSeenX);
            Assert.AreEqual(517, clock.Turns.TickCount);
        }

        [TestCase(1, false)]
        [TestCase(3, true)]
        public void HeardStep_DoesNotCancelAnOrderedWait(int duration, bool child)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            var brain = listener.GetPart<BrainPart>();
            var wait = new WaitGoal(duration);
            if (child)
            {
                var parent = new BoredGoal();
                brain.PushGoal(parent);
                parent.PushChildGoal(wait);
            }
            else brain.PushGoal(wait);
            Noise.Mark(traveler);
            Assert.False(wait.Finished());
        }

