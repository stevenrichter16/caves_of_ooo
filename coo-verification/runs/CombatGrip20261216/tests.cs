        [Test, Combinatorial]
        public void LosingContactEndsOnlyTheOriginalGrip(
            [Values("CanopyStrangler", "Riverwarden", "OldRiverwarden")] string name,
            [Values("push", "pull away", "blocked", "diagonal", "other", "root", "stun", "ice", "sleep", "paralysis", "hibernation", "death")] string change)
        {
            var monster = Beast(name, 12, 10);
            var you = f.Target(13, 10);
            var hold = new GrappledEffect(monster, monster.GetPart<GrapplePart>().SqueezeDamage);
            Assert.True(you.ApplyEffect(hold, monster, f.Zone));
            int before = you.GetStatValue("Hitpoints");
            MessageLog.Clear();
            switch (change)
            {
                case "push":
                    Assert.True(SkillCombatHelpers.TryPush(you, monster, f.Zone));
                    Assert.True(MovementSystem.TryMoveTo(monster, f.Zone, 12, 10));
                    break;
                case "pull away":
                    Assert.True(MovementSystem.ForceMoveTo(you, f.Zone, 14, 10));
                    Assert.True(MovementSystem.ForceMoveTo(you, f.Zone, 13, 10));
                    break;
                case "blocked":
                    f.Wall(11, 10);
                    Assert.False(SkillCombatHelpers.TryPush(you, monster, f.Zone));
                    break;
                case "diagonal": Assert.True(MovementSystem.ForceMoveTo(monster, f.Zone, 12, 11)); break;
                case "other": Assert.True(MovementSystem.ForceMoveTo(Beast(name, 14, 10), f.Zone, 15, 10)); break;
                case "root": Assert.True(monster.ApplyEffect(new RootedEffect(), you, f.Zone)); break;
                case "death": CombatSystem.ApplyDamage(monster, 10000, you, f.Zone); break;
                default:
                    Effect skip = change switch
                    {
                        "stun" => new StunnedEffect(1),
                        "ice" => new FrozenEffect(),
                        "sleep" => new AsleepByGasEffect(),
                        "paralysis" => new ParalyzedEffect(),
                        _ => new HibernatingEffect()
                    };
                    Assert.True(monster.ApplyEffect(skip, you, f.Zone));
                    Assert.False(monster.FireEventAndRelease(GameEvent.New("BeginTakeAction")));
                    monster.GetPart<StatusEffectsPart>().RemoveEffect(skip);
                    break;
            }
            bool kept = change == "blocked" || change == "diagonal" || change == "other" || change == "root";
            Assert.AreEqual(kept, you.HasEffect<GrappledEffect>(), "The returning holder cannot recover its previous grip.");
            Assert.AreEqual(!kept, hold.Broken);
            Assert.AreEqual(-1, hold.LastAttemptTick);
            hold.OnTurnStart(you);
            Assert.AreEqual(before - (kept ? hold.SqueezeDamage : 0), you.GetStatValue("Hitpoints"));
            Assert.AreEqual(kept ? 0 : 1, MessageLog.GetMessages().Count(m => m.Contains("free of the grip")));
        }

        [TestCase("CanopyStrangler", 4)]
        [TestCase("Riverwarden", 0)]
        [TestCase("OldRiverwarden", 0)]
        public void ADisabledHolderCannotSqueezeDragOrDemandAnotherEscapeRoll(string name, int squeeze)
        {
            var monster = Beast(name, 12, 10);
            var you = f.Target(13, 10);
            Water(14, 10);
            var hold = new GrappledEffect(monster, squeeze);
            Assert.True(you.ApplyEffect(hold, monster, f.Zone));
            int before = you.GetStatValue("Hitpoints");
            Assert.True(monster.ApplyEffect(new StunnedEffect(), you, f.Zone));
            Assert.False(monster.GetPart<GrapplePart>().TryAct(you, f.Zone, new FixedRandom(), true));
            hold.OnTurnStart(you);
            Assert.AreEqual(before, you.GetStatValue("Hitpoints"));
            Assert.AreSame(f.Zone.GetCell(13, 10), f.Zone.GetEntityCell(you));
            Assert.True(hold.AllowMovement(you));
            Assert.AreEqual(-1, hold.LastAttemptTick);
            Assert.True(hold.Broken);
        }

        [Test, Combinatorial]
        public void HaulPreservesContactAndReportsEachSubmergedInjury(
            [Values("Riverwarden", "OldRiverwarden")] string name, [Values(true, false)] bool backFirst)
        {
            var monster = Beast(name, 12, 10);
            var you = f.Target(13, 10);
            var part = monster.GetPart<GrapplePart>();
            Assert.True(you.ApplyEffect(new GrappledEffect(monster, 0), monster, f.Zone));
            Water(backFirst ? 11 : 14, 10);
            MessageLog.Clear();
            for (int i = 0; i < (backFirst ? 2 : 1); ++i)
            {
                Assert.True(part.TryAct(you, f.Zone, new FixedRandom(), true));
                Assert.True(you.HasEffect<GrappledEffect>());
                Assert.AreEqual(1, SpatialQuery.Distance(f.Zone, you, monster));
            }
            int hp = you.GetStatValue("Hitpoints");
            Assert.False(part.TryAct(you, f.Zone, new FixedRandom(), true));
            Assert.AreEqual(hp - part.DrownDamage, you.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, MessageLog.GetMessages().Count(m => m.Contains(part.DrownDamage + " drowning damage")));
        }

        [TestCase(false, false)] [TestCase(false, true)] [TestCase(true, false)] [TestCase(true, true)]
        public void TheHolderAndTheVictimEachNeedIndependentVisibility(bool seeHolder, bool seeVictim)
        {
            var monster = Beast("CanopyStrangler", 12, 10);
            var other = f.Actor(13, 10, skills: "");
            f.Zone.GetCell(12, 10).IsVisible = seeHolder;
            f.Zone.GetCell(13, 10).IsVisible = seeVictim;
            MessageLog.Clear();
            var hold = new GrappledEffect(monster, 4);
            Assert.True(other.ApplyEffect(hold, monster, f.Zone));
            hold.OnTurnStart(other);
            other.GetPart<StatusEffectsPart>().RemoveEffect(hold);
            Assert.AreEqual(496, other.GetStatValue("Hitpoints"));
            string text = string.Join(" ", MessageLog.GetMessages());
            Assert.AreEqual(seeVictim && seeHolder, text.Contains(monster.GetDisplayName()), text);
            Assert.AreEqual(seeVictim, text.Contains("4 constriction damage"), text);
            Assert.AreEqual(seeVictim, text.Contains("free of the grip"), text);
        }

        [Test]
        public void OneFailedAttemptGivesUsefulAdviceAndOneSuccessGivesOneRelease()
        {
            var monster = Beast("CanopyStrangler", 12, 10);
            var you = f.Target(13, 10);
            var hold = new GrappledEffect(monster, 4);
            f.Zone.GetCell(12, 10).IsVisible = false;
            MessageLog.Clear();
            Assert.True(you.ApplyEffect(hold, monster, f.Zone));
            var rng = GrappledEffect.Rng;
            try
            {
                GrappledEffect.Rng = new LowRoll();
                Assert.False(hold.AllowMovement(you));
                Assert.False(hold.AllowMovement(you));
                Assert.AreEqual(1, MessageLog.GetMessages().Count(m => m.Contains("next turn")));
                hold.LastAttemptTick = -1;
                GrappledEffect.Rng = new FixedRandom();
                Assert.True(hold.AllowMovement(you));
                you.FireEventAndRelease(GameEvent.New("EndTurn"));
                Assert.AreEqual(1, MessageLog.GetMessages().Count(m => m.Contains("free")));
                Assert.False(MessageLog.GetMessages().Any(m => m.Contains(monster.GetDisplayName())));
            }
            finally { GrappledEffect.Rng = rng; }
        }

