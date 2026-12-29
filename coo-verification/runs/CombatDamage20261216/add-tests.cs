        private sealed class TickProbe : Part
        {
            public override string Name => "PeriodicHitProbe";
            public bool Block, Heal, ExtraDamage;
            public int Before, Taken, Dealt;
            public Entity Source;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeTakeDamage")
                {
                    Before++;
                    Source = e.GetParameter<Entity>("Source");
                    return !Block;
                }
                if (e.ID == "TakeDamage") Taken++;
                if (e.ID == "DamageDealt")
                {
                    Dealt++;
                    var patient = e.GetParameter<Entity>("Defender");
                    if (Heal) patient.GetStat("Hitpoints").BaseValue += 2;
                    if (ExtraDamage) CombatSystem.ApplyDamage(patient, 2, null, patient.SpatialZone);
                }
                return true;
            }
        }

        private static Effect Tick(string kind, Entity source)
        {
            switch (kind)
            {
                case "poison": return new PoisonedEffect(damageDice: "5") { DamageSource = source };
                case "bleed": return new BleedingEffect(damageDice: "5") { DamageSource = source };
                case "fire": return new BurningEffect(5f, source, new Random(17));
                case "acid": return new AcidicEffect();
                default: throw new ArgumentException(kind);
            }
        }

        private static void RunTick(Effect effect, Entity target, Zone zone)
        {
            var context = GameEvent.New("BeginTakeAction");
            context.SetParameter("Zone", (object)zone);
            MessageLog.Clear();
            try { effect.OnTurnStart(target, context); }
            finally { context.Release(); }
        }

        private static void ExpectTick(string kind, int? lost)
        {
            int lines = 0;
            foreach (string line in MessageLog.GetMessages())
            {
                if (!line.EndsWith(" " + kind + " damage.", StringComparison.Ordinal)) continue;
                lines++;
                Assert.IsTrue(lost.HasValue, "Hidden or inactive target was named: " + line);
                StringAssert.EndsWith(" " + lost + " " + kind + " damage.", line);
            }
            Assert.AreEqual(lost.HasValue ? 1 : 0, lines);
        }

        [Test, Combinatorial]
        public void PeriodicDamage_ReportsOneObservedDebit(
            [Values("bleed", "poison", "acid", "fire")] string kind,
            [Values("normal", "last hp", "protected", "blocked", "absorbed", "hidden", "invisible", "player")] string scenario)
        {
            var zone = new Zone("MonthlyMarsh");
            var patient = MakeOrganicCreature(hp: scenario == "last hp" ? 1 : 100);
            patient.ID = "patient";
            patient.AddPart(new PhysicsPart());
            patient.GetPart<RenderPart>().Visible = scenario != "invisible";
            if (scenario == "player") patient.Tags["Player"] = "";
            zone.AddEntity(patient, 12, 9);
            zone.GetCell(12, 9).IsVisible = scenario != "hidden" && scenario != "player";
            var source = MakeCreature();
            source.ID = "source";
            var taken = new TickProbe { Block = scenario == "blocked" };
            var dealt = new TickProbe();
            patient.AddPart(taken);
            source.AddPart(dealt);
            if (scenario == "protected" || scenario == "absorbed")
                Assert.True(patient.ApplyEffect(new StoneskinEffect(scenario == "protected" ? 2 : 50)));
            Effect effect = Tick(kind, source);
            Assert.True(patient.ApplyEffect(effect, source, zone));
            var hp = patient.GetStat("Hitpoints");
            int before = hp.BaseValue;
            RunTick(effect, patient, zone);
            int roll = kind == "fire" ? new Random(17).Next(5, 13) : 5;
            int expected = scenario == "last hp" ? 1 : scenario == "blocked" || scenario == "absorbed"
                ? 0 : scenario == "protected" ? roll - 2 : roll;
            Assert.AreEqual(expected, before - hp.BaseValue);
            Assert.AreEqual(1, taken.Before);
            Assert.AreEqual(expected > 0 ? 1 : 0, taken.Taken);
            Assert.AreSame(kind == "acid" ? null : source, taken.Source);
            Assert.AreEqual(expected > 0 && kind != "acid" ? 1 : 0, dealt.Dealt);
            ExpectTick(kind, scenario == "hidden" || scenario == "invisible" ? (int?)null : expected);
        }

        [Test, Combinatorial]
        public void PeriodicDamage_KeepsTheOriginalDebitAcrossSourceReactions(
            [Values("bleed", "poison", "fire")] string kind, [Values(false, true)] bool heal)
        {
            var target = MakeOrganicCreature();
            target.Tags["Player"] = "";
            var source = MakeCreature();
            var probe = new TickProbe { Heal = heal, ExtraDamage = !heal };
            source.AddPart(probe);
            Effect effect = Tick(kind, source);
            Assert.True(target.ApplyEffect(effect, source));
            int roll = kind == "fire" ? new Random(17).Next(5, 13) : 5;
            RunTick(effect, target, null);
            Assert.AreEqual(1, probe.Dealt);
            Assert.AreEqual(100 - roll + (heal ? 2 : -2), target.GetStatValue("Hitpoints"));
            ExpectTick(kind, roll);
        }

        [TestCase(1, 0, true)]
        [TestCase(30, 2, true)]
        [TestCase(30, 2, false)]
        public void PeriodicFire_RespectsStructuralHealthAndHardness(int hp, int hardness, bool visible)
        {
            var zone = new Zone("Hedge");
            var hedge = new Entity { ID = "hedge", BlueprintName = "Hedge" };
            var part = new DestructiblePart { HP = hp, MaxHP = hp, Hardness = hardness };
            hedge.AddPart(part);
            hedge.AddPart(new PhysicsPart());
            hedge.AddPart(new RenderPart { DisplayName = "hedge", Visible = true });
            zone.AddEntity(hedge, 13, 9);
            zone.GetCell(13, 9).IsVisible = visible;
            RunTick(Tick("fire", null), hedge, zone);
            int lost = Math.Min(hp, new Random(17).Next(5, 13) - hardness);
            Assert.AreEqual(hp - lost, Math.Max(0, part.HP));
            ExpectTick("fire", visible ? lost : (int?)null);
        }

