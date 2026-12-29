        // The player's turn opens at 497 in the yard. Offset 0 gives the
        // listener a turn nine ticks after a step, offset 900 just one.
        sealed class ListenClock : System.IDisposable
        {
            readonly TurnManager prior = TurnManager.Active;
            public readonly TurnManager Turns = new TurnManager();

            public ListenClock(Entity actor, params Entity[] others)
            {
                Set(actor, 1000, others);
            }

            public void Set(Entity actor, int otherEnergy, params Entity[] others)
            {
                var entries = new System.Collections.Generic.List<TurnManager.SavedTurnEntry>
                {
                    new TurnManager.SavedTurnEntry { Entity = actor, Energy = 1000 }
                };
                foreach (var other in others)
                    entries.Add(new TurnManager.SavedTurnEntry { Entity = other, Energy = otherEnergy });
                Turns.RestoreSavedState(497, actor.HasTag("Player"), actor, entries);
            }

            public void Dispose() => typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
        }

        static bool Heard(Entity listener, Entity source, Zone zone)
        {
            Assert.True(listener.GetPart<HuntsBySoundPart>().TryPerceive(source, zone, out bool heard));
            return heard;
        }

        Entity Listener(string name, int x, int y, Entity quarry)
        {
            var listener = Beast(name, x, y);
            var brain = listener.GetPart<BrainPart>();
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(quarry, alertAllies: false);
            brain.Target = null;
            return listener;
        }

        [Test, Combinatorial]
        public void HeardStep_BareFeltAndWaitingAtBothTurnOffsets(
            [Values("PaleStalker", "PaleMatriarch")] string name, [Values(0, 900)] int energy,
            [Values("step", "felt", "wait")] string action)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener(name, 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            clock.Set(traveler, energy, listener);
            if (action == "felt") Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 15, 10));
            if (action != "wait") Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            Assert.AreEqual(action == "step", Noise.Recent(traveler, 1));
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
            Assert.AreEqual(507, clock.Turns.TickCount);
            var brain = listener.GetPart<BrainPart>();
            if (action == "step")
            {
                Assert.AreSame(traveler, brain.Target);
                Assert.AreEqual(15, brain.FindGoal<KillGoal>().LastSeenX);
            }
            else
            {
                Assert.IsNull(brain.Target);
                Assert.AreEqual((10, 10), f.Zone.GetEntityPosition(listener));
            }
            Assert.False(Heard(listener, traveler, f.Zone), "The action has finished.");
        }

        [TestCase("bare")]
        [TestCase("swap")]
        [TestCase("transfer")]
        [TestCase("felt")]
        [TestCase("remove")]
        public void HeardStep_NoTrackingAQuietRelocationOrReturn(string via)
        {
            var walker = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, walker);
            using var clock = new ListenClock(walker, listener);
            Noise.Mark(walker);
            Assert.True(Heard(listener, walker, f.Zone));
            if (via == "swap")
            {
                var second = f.Actor(15, 10);
                Assert.True(f.Zone.TrySwapEntities(walker, second));
            }
            else if (via == "transfer")
            {
                var other = new Zone("elsewhere");
                Assert.True(f.Zone.TryTransferEntityTo(walker, other, 14, 10));
                Assert.True(other.TryTransferEntityTo(walker, f.Zone, 14, 10));
            }
            else if (via == "remove")
            {
                Assert.True(f.Zone.RemoveEntity(walker));
                Assert.True(f.Zone.AddEntity(walker, 14, 10));
            }
            else if (via == "felt")
            {
                Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 15, 10));
                Assert.True(MovementSystem.TryMove(walker, f.Zone, 1, 0));
            }
            else Assert.True(f.Zone.MoveEntity(walker, 15, 10));
            Assert.False(Heard(listener, walker, f.Zone));
            Assert.True(f.Zone.MoveEntity(walker, 14, 10));
            Assert.False(Heard(listener, walker, f.Zone));
            Noise.Mark(walker);
            Assert.True(Heard(listener, walker, f.Zone), "A fresh noise still counts, including on felt.");
        }

        [Test] public void HeardStep_HearersHaveIndependentTurnsAndReadsDoNotSpendANoise()
        {
            var walker = f.Target(14, 10);
            var near = Listener("PaleStalker", 10, 10, walker);
            var far = Listener("PaleMatriarch", 27, 10, walker);
            var late = Listener("PaleStalker", 25, 10, walker);
            using var clock = new ListenClock(walker, near, far, late);
            Noise.Mark(walker);
            Noise.Mark(walker);
            Assert.True(f.Zone.MoveEntity(late, 15, 11));
            Assert.False(Heard(late, walker, f.Zone), "Arriving within range after the sound is too late.");
            clock.Set(near, 0, walker, far, late);
            for (int i = 0; i < 3; i++) Assert.True(Heard(near, walker, f.Zone));
            clock.Turns.EndTurn(near, f.Zone);
            Assert.False(Heard(near, walker, f.Zone));
            clock.Turns.AdvanceClock(8);
            Assert.True(Heard(far, walker, f.Zone));
            clock.Turns.AdvanceClock(1200);
            Assert.False(Heard(far, walker, f.Zone), "No old signal after a day away.");
        }

        sealed class SkipListening : Part
        {
            public override string Name => "SkipListening";
            public Entity NewNoise;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeginTakeAction") return true;
                if (NewNoise != null) Noise.Mark(NewNoise);
                return false;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HeardStep_AStoppedTurnSpendsOldNoiseButKeepsNewNoise(bool newNoise)
        {
            var source = f.Target(14, 10);
            var hunter = Listener("PaleStalker", 10, 10, source);
            hunter.AddPart(new SkipListening { NewNoise = newNoise ? source : null });
            using var clock = new ListenClock(source, hunter);
            clock.Set(source, 0, hunter);
            Noise.Mark(source);
            clock.Turns.EndTurn(source, f.Zone);
            Assert.AreSame(source, clock.Turns.ProcessUntilPlayerTurn());
            Assert.IsNull(hunter.GetPart<BrainPart>().Target);
            Assert.AreEqual(newNoise, Heard(hunter, source, f.Zone));
        }

        [Test] public void HeardStep_PendingSoundSurvivesTheSaveGraphAndKeepsExactIdentity()
        {
            var quarry = f.Target(14, 10);
            var hunter = Listener("PaleStalker", 10, 10, quarry);
            using var clock = new ListenClock(quarry, hunter);
            Noise.Mark(quarry);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(hunter);
            var source = restored.GetPart<BrainPart>().PersonalEnemies.Single();
            var zone = new Zone(f.Zone.ZoneID);
            Assert.True(zone.AddEntity(restored, 10, 10));
            Assert.True(zone.AddEntity(source, 14, 10));
            clock.Set(restored, 0, source);
            clock.Turns.AdvanceClock(8);
            Assert.True(Heard(restored, source, zone));
            Assert.False(Heard(restored, quarry, zone));
            clock.Turns.EndTurn(restored, zone);
            Assert.False(Heard(restored, source, zone));
        }

