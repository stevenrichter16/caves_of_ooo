        static NoFightGoal Calm(Entity actor)
        {
            var peace = new NoFightGoal(50) { BreakOnDamage = true };
            actor.GetPart<BrainPart>().PushGoal(peace);
            return peace;
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_ObservedQuarryEndsAChaseButDoesNotChangeTheTravelOrder(bool buried)
        {
            var enemy = Threat(15); var brain = follower.GetPart<BrainPart>();
            brain.Target = enemy; brain.PushGoal(new KillGoal(enemy));
            if (buried) brain.PushGoal(new WaitGoal(1));
            var peace = Calm(enemy);
            if (buried) Turn();
            Turn();
            Assert.IsInstanceOf<FollowLeaderGoal>(brain.PeekGoal());
            Assert.Null(brain.Target);
            Assert.True(Has(Stay));
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.True(zone.MoveEntity(leader, 6, 10)); Turn();
            Assert.AreEqual((10, 10), zone.GetEntityPosition(follower));
            Assert.AreSame(peace, enemy.GetPart<BrainPart>().PeekGoal());
        }

        [TestCase("queued")] [TestCase("later bleed")] [TestCase("both")]
        public void Calm_StayIgnoresQueuedAndRecurringDamageFromThePacifiedAttacker(string source)
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            var enemy = Threat(); Assert.True(Command(Stay));
            if (source != "later bleed") CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Calm(enemy);
            if (source != "queued") CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreEqual(0, probe.Attempts);
            Assert.Null(follower.GetEffect<RecruitedEffect>().PendingAttacker);
            Assert.AreEqual(source == "both" ? 18 : 19, follower.GetStatValue("Hitpoints"));
            Assert.True(Has(Follow));
            CombatSystem.ApplyDamage(enemy, 1, leader, zone);
            Turn(); Assert.AreEqual(0, probe.Attempts, "No banked reply");
            CombatSystem.ApplyDamage(follower, 1, enemy, zone); Turn();
            Assert.AreEqual(1, probe.Attempts, "A fresh attack after peace breaks still counts");
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_AnotherEnemyStillGetsTheResponseEvenIfAnOldWoundTicksLast(bool staying)
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            if (staying) Assert.True(Command(Stay));
            var enemy = Threat(); var other = Threat(11, 9);
            Calm(enemy);
            CombatSystem.ApplyDamage(follower, 1, other, zone);
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreEqual(1, probe.Attempts); Assert.AreSame(other, probe.Last);
        }

        [TestCase("ordinary peace")] [TestCase("expired")] [TestCase("not recruited")]
        [TestCase("unseen")] [TestCase("visible again")]
        public void Calm_RecognizingPeaceRequiresAVisibleActiveSpellAndARecruit(string situation)
        {
            var enemy = Threat(15); var brain = follower.GetPart<BrainPart>();
            var hunt = new KillGoal(enemy) { HasLastSeen = true, LastSeenX = 15, LastSeenY = 10, SearchRemaining = 5 };
            if (situation == "not recruited") brain = Creature("neighbor", 11, 9).GetPart<BrainPart>();
            brain.PushGoal(hunt);
            var peace = Calm(enemy);
            if (situation == "ordinary peace") peace.BreakOnDamage = false;
            if (situation == "expired") peace.Age = peace.Duration;
            if (situation == "unseen" || situation == "visible again") brain.SightRadius = 1;
            Assert.False(hunt.Finished());
            if (situation == "visible again") { brain.SightRadius = 10; Assert.True(hunt.Finished()); }
        }

        [Test] public void Calm_MissAndZeroDamagePreservePeaceButDirectHarmRalliesAgain()
        {
            var f = new CompanionCombatTests.Fixture();
            var peace = Calm(f.Enemy);
            Assert.True(f.Attack());
            var zero = new CompanionCombatTests.ZeroDamage(); f.Enemy.AddPart(zero);
            Assert.True(CompanionDirectCombatTests.Cast(f, f.Enemy));
            Assert.AreSame(peace, f.Enemy.GetPart<BrainPart>().PeekGoal());
            Assert.Null(CompanionCombatTests.Fight(f.Follower));
            f.Enemy.RemovePart(zero);
            Assert.True(CompanionDirectCombatTests.Cast(f, f.Enemy));
            Assert.IsFalse(f.Enemy.GetPart<BrainPart>().HasGoal<NoFightGoal>());
            Assert.AreSame(f.Enemy, CompanionCombatTests.Fight(f.Follower)?.Target);
        }

        [Test] public void Calm_AFollowersLeaderAssistCannotRelaunchTheHunt()
        {
            var enemy = Threat(); Calm(enemy);
            var brain = leader.GetPart<BrainPart>();
            brain.Target = enemy; brain.PushGoal(new KillGoal(enemy));
            var probe = new CountSwings(); follower.AddPart(probe);
            Turn();
            Assert.AreEqual(0, probe.Attempts);
            Assert.IsInstanceOf<FollowLeaderGoal>(follower.GetPart<BrainPart>().PeekGoal());
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_VisiblePeaceStopsNewOrPendingCommitmentWithoutGivingAFreeAction(bool pending)
        {
            var enemy = Threat(); var swing = new CommittedMeleePart(); follower.AddPart(swing);
            if (pending) Assert.True(swing.TryBegin(enemy, zone));
            Calm(enemy);
            if (!pending) { Assert.False(swing.TryBegin(enemy, zone)); return; }
            Assert.True(swing.AdvancePendingAction(zone, new Random(1)));
            Assert.True(swing.IsRecovering); Assert.False(swing.RecoveryFresh);
            Assert.AreEqual(20, enemy.GetStatValue("Hitpoints"));
        }

