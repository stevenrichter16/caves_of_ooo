        private static System.Collections.Generic.IEnumerable<TestCaseData> ExitMessages()
        {
            // Both branches call the same removal hook, including its stat and item cleanup.
            foreach (var factory in new Func<Effect>[]
            {
FACTORIES
            })
                yield return new TestCaseData(factory).SetName("DeathCleanup_" + factory().GetType().Name);
        }

        [TestCaseSource(nameof(ExitMessages))]
        public void OwnerDeath_IsNotRecovery(Func<Effect> factory)
        {
            foreach (var cause in new[] { Effect.CAUSE_EXTERNAL, Effect.CAUSE_OWNER_DIED })
            {
                var target = MakeEntity();
                target.Tags["Player"] = "";
                target.Statistics["Strength"] = new Stat { Name = "Strength", Owner = target, BaseValue = 14 };
                Effect status = factory();
                status.Owner = target;
                status.LastRemovalCause = cause;
                MessageLog.Clear();
                status.Remove(target);
                Assert.AreEqual(cause == Effect.CAUSE_OWNER_DIED ? 0 : 1, MessageLog.GetMessages().Count, cause);
            }
        }

        [Test]
        public void DeathCleanup_ReversesStatsAndStillDispatchesEveryRemoval()
        {
            var victim = MakeEntity();
            victim.Tags["Player"] = "";
            var probe = new RemovalCauseProbe();
            victim.AddPart(probe);
            var dv = victim.GetStat("DV");
            int before = dv.Penalty;
            Assert.True(victim.ApplyEffect(new HobbledEffect()));
            Assert.True(victim.ApplyEffect(new RootedEffect()));
            Assert.AreNotEqual(before, dv.Penalty);
            MessageLog.Clear();
            CombatSystem.HandleDeath(victim, null, null);
            Assert.AreEqual(before, dv.Penalty);
            Assert.AreEqual(2, probe.RemovalEventCount);
            Assert.AreEqual(Effect.CAUSE_OWNER_DIED, probe.LastCapturedCause);
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("can move again") || m.Contains("recovers")));
        }

