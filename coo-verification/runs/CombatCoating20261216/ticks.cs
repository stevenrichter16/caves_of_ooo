        private static void TickCoat(LiquidCoveredEffect coat, Entity c, Zone zone)
        {
            var context = GameEvent.New("BeginTakeAction");
            context.SetParameter("Zone", (object)zone);
            MessageLog.Clear();
            try { coat.OnTurnStart(c, context); }
            finally { context.Release(); }
        }

        [TestCase("acid")]
        [TestCase("bog-mire")]
        [TestCase("lava")]
        [TestCase("choir-wort")]
        [TestCase("iron-gall-ink")]
        [TestCase("convalessence")]
        public void CoatingReportsActualChangeOnlyToWitnesses(string id)
        {
            var def = LoadFromFile(id);
            var zone = new Zone("bank");
            var c = MakeCreature();
            c.GetStat("Hitpoints").BaseValue = 300;
            zone.AddEntity(c, 2, 2);
            var coat = new LiquidCoveredEffect(id, 90);
            Assert.True(c.ApplyEffect(coat, null, zone));
            foreach (bool visible in new[] { false, true })
            {
                zone.GetCell(2, 2).IsVisible = visible;
                int before = c.GetStatValue("Hitpoints");
                TickCoat(coat, c, zone);
                int delta = c.GetStatValue("Hitpoints") - before;
                Assert.AreEqual(System.Math.Sign(-def.PerTurnDamage.Amount), System.Math.Sign(delta));
                string line = delta > 0 ? $"c recovers {delta} HP from {def.DisplayName}."
                    : $"c takes {-delta} damage from the {def.DisplayName} coating.";
                Assert.AreEqual(visible ? 1 : 0, MessageLog.GetMessages().FindAll(m => m == line).Count);
                if (!visible) Assert.IsEmpty(MessageLog.GetMessages());
            }
        }

        [Test]
        public void ShippedCoatingCoverageIncludesEveryChangingLiquid()
        {
            var changing = new System.Collections.Generic.List<string>();
            foreach (var path in Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, DefDir), "*.json"))
            {
                var data = UnityEngine.JsonUtility.FromJson<LiquidDefinitionCollection>(File.ReadAllText(path));
                foreach (var def in data.Liquids)
                {
                    if ((def.PerTurnDamage?.Amount ?? 0) != 0) { changing.Add(def.Id); continue; }
                    LiquidRegistry.Initialize(File.ReadAllText(path));
                    var c = MakeCreature();
                    c.Tags["Player"] = "";
                    var coat = new LiquidCoveredEffect(def.Id, 90);
                    TickCoat(coat, c, null);
                    Assert.IsEmpty(MessageLog.GetMessages(), def.Id);
                    Assert.AreEqual(400, c.GetStatValue("Hitpoints"), def.Id);
                }
            }
            CollectionAssert.AreEquivalent(new[] { "acid", "bog-mire", "lava", "choir-wort",
                "iron-gall-ink", "convalessence" }, changing);
        }

        [TestCase(399, 0, 1)]
        [TestCase(397, 2, 1)]
        [TestCase(400, 0, 0)]
        [TestCase(398, 2, 0)]
        public void ConvalessenceReportsOnlyTheVisibleGain(int start, int bonus, int gain)
        {
            LoadFromFile("convalessence");
            var c = MakeCreature();
            c.Tags["Player"] = "";
            c.GetPart<RenderPart>().DisplayName = "you";
            var hp = c.GetStat("Hitpoints");
            hp.BaseValue = start;
            hp.Bonus = bonus;
            var coat = new LiquidCoveredEffect("convalessence", 20);
            Assert.True(c.ApplyEffect(coat));
            TickCoat(coat, c, null);
            Assert.AreEqual(400, hp.Value);
            if (gain == 0) Assert.IsEmpty(MessageLog.GetMessages());
            else CollectionAssert.AreEqual(new[] { "You recover 1 HP from convalessence." }, MessageLog.GetMessages());
            TickCoat(coat, c, null);
            Assert.IsEmpty(MessageLog.GetMessages());
        }

        [TestCase("acid", "AcidResistance")]
        [TestCase("lava", "HeatResistance")]
        public void ResistedCoatingHasNoFalseInjury(string id, string resistance)
        {
            LoadFromFile(id);
            var c = MakeCreature();
            c.Tags["Player"] = "";
            var coat = new LiquidCoveredEffect(id, 20);
            Assert.True(c.ApplyEffect(coat));
            c.Statistics[resistance] = new Stat { Name = resistance, Owner = c, BaseValue = 100, Max = 200 };
            TickCoat(coat, c, null);
            Assert.AreEqual(400, c.GetStatValue("Hitpoints"));
            Assert.IsEmpty(MessageLog.GetMessages());
        }

        private sealed class CoatingDeath : Part
        {
            public override string Name => "CoatingDeath";
            public Entity Killer;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Died") Killer = e.GetParameter<Entity>("Killer");
                return true;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LethalCoatingKeepsCreditWithoutRevealingAnUnseenSource(bool visible)
        {
            LoadFromFile("iron-gall-ink");
            var c = MakeCreature();
            c.GetStat("Hitpoints").BaseValue = 1;
            c.GetStat("Hitpoints").Min = 0;
            var death = new CoatingDeath();
            c.AddPart(death);
            var author = MakeCreature();
            author.ID = "author";
            author.GetPart<RenderPart>().DisplayName = "distant scribe";
            var zone = new Zone("bank");
            zone.AddEntity(c, 2, 2);
            zone.AddEntity(author, 3, 2);
            zone.GetCell(2, 2).IsVisible = visible;
            zone.GetCell(3, 2).IsVisible = false;
            var coat = new LiquidCoveredEffect("iron-gall-ink", 15) { SourceActorId = author.ID };
            Assert.True(c.ApplyEffect(coat, author, zone));
            TickCoat(coat, c, zone);
            Assert.AreSame(author, death.Killer);
            var lines = MessageLog.GetMessages();
            Assert.False(lines.Exists(m => m.Contains("scribe")));
            if (visible)
            {
                int injury = lines.IndexOf("c takes 1 damage from the iron-gall ink coating.");
                Assert.GreaterOrEqual(injury, 0);
                Assert.Greater(lines.FindIndex(m => m.Contains("killed by iron-gall ink!")), injury);
            }
            else Assert.IsEmpty(lines);
        }

