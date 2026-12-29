        private sealed class DeathWitness : Part
        {
            public override string Name => "CauseWitness";
            public int Deaths;
            public Entity Killer;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Died")
                {
                    Deaths++;
                    Killer = e.GetParameter<Entity>("Killer");
                }
                return true;
            }
        }

        [TestCase("bleed", "blood loss")]
        [TestCase("acid", "acid corrosion")]
        [TestCase("poison", "poison")]
        [TestCase("fire", "fire")]
        [TestCase("gas", "poison gas")]
        [TestCase("shock", "electric shock")]
        [TestCase("fungus", "fungal infection")]
        public void FatalAilment_NamesTheActualHitAmidOtherEffects(string kind, string cause)
        {
            var zone = new Zone("MarshDefeat");
            var actor = MakeOrganicCreature(hp: 1);
            actor.ID = "traveler";
            actor.Tags["Player"] = "";
            actor.GetPart<RenderPart>().DisplayName = "you";
            zone.AddEntity(actor, 2, 2);
            var witness = new DeathWitness();
            actor.AddPart(witness);
            Assert.True(actor.ApplyEffect(new RootedEffect(3)));
            Assert.True(actor.ApplyEffect(kind == "acid" ? (Effect)new BleedingEffect() : new AcidicEffect()));
            Effect fatal;
            switch (kind)
            {
                case "gas": fatal = new PoisonedByGasEffect(); break;
                case "shock": fatal = new ElectrifiedEffect(); break;
                case "fungus": fatal = new FungalInfectionEffect { TurnsInfected = 31 }; break;
                default: fatal = Tick(kind, null); break;
            }
            Assert.True(actor.ApplyEffect(fatal));
            RunTick(fatal, actor, zone);
            Assert.AreEqual(1, witness.Deaths);
            Assert.IsNull(witness.Killer);
            Assert.AreEqual(1, MessageLog.GetMessages().FindAll(m => m.Contains("killed by " + cause + "!")).Count);
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("can move again") || m.Contains("killed by something")));
        }

        [TestCase("near", "observer")]
        [TestCase("hidden", "poison")]
        [TestCase("invisible", "poison")]
        [TestCase("elsewhere", "poison")]
        [TestCase("unseen victim", null)]
        public void FatalAilment_KeepsCreditWithoutGivingAwayTheSource(string placement, string expected)
        {
            var zone = new Zone("Death");
            var other = placement == "elsewhere" ? new Zone("Elsewhere") : zone;
            var victim = MakeOrganicCreature(hp: 1);
            var author = MakeCreature();
            victim.ID = "victim";
            author.ID = "author";
            author.GetPart<RenderPart>().DisplayName = "observer";
            author.GetPart<RenderPart>().Visible = placement != "invisible";
            zone.AddEntity(victim, 2, 2);
            other.AddEntity(author, 2, 3);
            zone.GetCell(2, 2).IsVisible = placement != "unseen victim";
            other.GetCell(2, 3).IsVisible = placement != "hidden";
            var witness = new DeathWitness();
            victim.AddPart(witness);
            var fatal = Tick("poison", author);
            Assert.True(victim.ApplyEffect(fatal, author, zone));
            RunTick(fatal, victim, zone);
            Assert.AreSame(author, witness.Killer);
            Assert.AreEqual(1, witness.Deaths);
            var deaths = MessageLog.GetMessages().FindAll(m => m.Contains("killed by "));
            Assert.AreEqual(expected == null ? 0 : 1, deaths.Count);
            if (expected != null) StringAssert.EndsWith("by " + expected + "!", deaths[0]);
            if (placement != "near") Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("observer")));
        }

        [Test]
        public void UnrelatedFatalDamage_NeverGuessesFromActiveConditions()
        {
            var victim = MakeOrganicCreature(hp: 1);
            victim.Tags["Player"] = "";
            Assert.True(victim.ApplyEffect(new AcidicEffect()));
            Assert.True(victim.ApplyEffect(new BleedingEffect()));
            CombatSystem.ApplyDamage(victim, 1, null, null);
            Assert.True(MessageLog.GetMessages().Exists(m => m.Contains("killed by something!")));
        }

        [Test]
        public void NestedLethalReaction_DoesNotInheritTheOuterPoison()
        {
            var victim = MakeOrganicCreature(hp: 6);
            victim.Tags["Player"] = "";
            var source = MakeCreature();
            source.AddPart(new TickProbe { ExtraDamage = true });
            var witness = new DeathWitness();
            victim.AddPart(witness);
            var poison = Tick("poison", source);
            Assert.True(victim.ApplyEffect(poison, source));
            RunTick(poison, victim, null);
            Assert.AreEqual(1, witness.Deaths);
            Assert.IsNull(witness.Killer);
            var lines = MessageLog.GetMessages().FindAll(m => m.Contains("killed by "));
            Assert.AreEqual(1, lines.Count);
            StringAssert.EndsWith("by something!", lines[0]);
        }

