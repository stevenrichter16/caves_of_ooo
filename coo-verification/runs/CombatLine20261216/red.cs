        private static ActivatedAbility LearnLine(Entity caster, System.Type type)
        {
            var skill = (BaseSkillPart)System.Activator.CreateInstance(type);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(skill));
            return caster.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
        }

        [TestCase(typeof(Hydromancy_Undertow), false)]
        [TestCase(typeof(Galvanism_RailSpike), false)]
        [TestCase(typeof(Galvanism_GroundSurge), true)]
        [TestCase(typeof(Pyromancy_Oilmark), true)]
        public void WholeLine_ShowsTheSecondPersonAndTheActualEmptyGroundCost(System.Type type, bool spends)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var near = MarlbackScrabbler(z, 11, 10);
            near.AddPart(new RenderPart { DisplayName = "snake" });
            var far = MarlbackScrabbler(z, 10 + spell.Range, 10);
            far.AddPart(new RenderPart { DisplayName = "Dovrin" });
            var beyond = MarlbackScrabbler(z, 11 + spell.Range, 10);
            beyond.AddPart(new RenderPart { DisplayName = "outside" });
            string preview = ReadAim(caster, z, spell);
            StringAssert.Contains("Visible targets by line", preview);
            StringAssert.Contains("E 1  snake", preview);
            StringAssert.Contains("E " + spell.Range + "  Dovrin", preview);
            StringAssert.DoesNotContain("outside", preview);
            StringAssert.DoesNotContain("First visible", preview);
            Assert.AreEqual(spends, preview.Contains("Open ground costs a turn"));
            Assert.AreEqual(0, spell.CooldownRemaining);
            Assert.AreEqual(spends, Cast(caster, z, spell.Command, -1, -1).handled);
            Assert.AreEqual(spends, spell.CooldownRemaining > 0);
            if (spends) Assert.IsNull(Forecast(caster, z, spell));
        }

        [TestCase(typeof(Hydromancy_Undertow))]
        [TestCase(typeof(Galvanism_RailSpike))]
        [TestCase(typeof(Galvanism_GroundSurge))]
        [TestCase(typeof(Pyromancy_Oilmark))]
        public void WholeLine_OnlyVisibleContactsBeforeAGapAndNoEffectsFromAiming(System.Type type)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var visitor = MarlbackScrabbler(z, 8, 8);
            visitor.AddPart(new RenderPart { DisplayName = "visitor" });
            string before = ReadAim(caster, z, spell);
            StringAssert.Contains("SE 3  visitor", before);
            var prop = ThermalProp(z, 7, 7);
            var appearance = new RenderPart { DisplayName = "branch", Visible = false };
            prop.AddPart(appearance);
            prop.Tags["Solid"] = "";
            Assert.AreEqual(before, ReadAim(caster, z, spell));
            appearance.Visible = true;
            string stopped = ReadAim(caster, z, spell);
            StringAssert.Contains("SE 2  branch", stopped);
            StringAssert.DoesNotContain("visitor", stopped);
            z.GetCell(6, 6).Explored = false;
            string dark = ReadAim(caster, z, spell);
            StringAssert.DoesNotContain("branch", dark);
            StringAssert.DoesNotContain("visitor", dark);
            z.GetCell(6, 6).Explored = true;
            z.GetCell(6, 6).IsVisible = false;
            Assert.AreEqual(dark, ReadAim(caster, z, spell));
            z.GetCell(6, 6).IsVisible = true;
            z.RemoveEntity(prop);
            Assert.True(z.MoveEntity(visitor, 7, 5));
            SpellFxBus.Clear();
            using (var fx = new SpellFxCapture("test", z, caster))
            {
                string moved = ReadAim(caster, z, spell);
                StringAssert.Contains("E 2  visitor", moved);
                StringAssert.DoesNotContain("SE 3", moved);
                fx.Commit();
            }
            var records = SpellFxBus.Drain();
            Assert.AreEqual(1, records.Count);
            Assert.IsEmpty(records[0].Path);
            Assert.AreEqual(20, visitor.GetStatValue("Hitpoints"));
            Assert.Zero(spell.CooldownRemaining);
        }

        [TestCase(typeof(Hydromancy_Undertow), true)]
        [TestCase(typeof(Galvanism_RailSpike), true)]
        [TestCase(typeof(Galvanism_GroundSurge), true)]
        [TestCase(typeof(Pyromancy_Oilmark), false)]
        public void WholeLine_AnAdjacentSolidTargetLeavesNoOpenGround(System.Type type, bool canCast)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var obstacle = Crate(z, 5, 4, "Wood");
            obstacle.AddPart(new RenderPart { DisplayName = "crate" });
            obstacle.Tags["Solid"] = "";
            string text = ReadAim(caster, z, spell);
            StringAssert.Contains(canCast ? "N 1  crate" : "N 1  blocked", text);
            Assert.AreEqual(canCast, Cast(caster, z, spell.Command, 0, -1).handled);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void WholeLine_UndertowStillSoaksAndCostsATurnBesideYou(int distance)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, typeof(Hydromancy_Undertow));
            Reveal(z);
            var snake = MarlbackScrabbler(z, 10 + distance, 10);
            snake.AddPart(new RenderPart { DisplayName = "sari-snake" });
            string preview = ReadAim(caster, z, spell);
            StringAssert.Contains("Pulls 1 if clear", preview);
            Assert.AreEqual(distance == 1, preview.Contains("(no pull)"));
            Assert.True(Cast(caster, z, spell.Command, 1, 0).handled);
            Assert.AreEqual(11, z.GetEntityPosition(snake).x);
            Assert.NotNull(snake.GetEffect<WetEffect>());
            Assert.AreEqual(18, snake.GetStatValue("Hitpoints"));
            Assert.Greater(spell.CooldownRemaining, 0);
        }

        [Test]
        public void WholeLine_WideBodiesCountOnceAndRespectTheVisibleEdge()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, typeof(Hydromancy_Undertow));
            Reveal(z);
            var wide = new Entity { ID = "wide" };
            wide.Tags["Creature"] = "";
            wide.AddPart(new PhysicsPart());
            wide.AddPart(new RenderPart { DisplayName = "giant" });
            wide.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,1;1,1" });
            Assert.True(z.AddEntity(wide, 6, 4));
            z.GetCell(6, 4).IsVisible = false;
            string preview = ReadAim(caster, z, spell);
            StringAssert.Contains("E 1  giant", preview);
            Assert.AreEqual(preview.IndexOf("giant"), preview.LastIndexOf("giant"));
            StringAssert.DoesNotContain("NE 1", preview);
            z.GetCell(6, 5).IsVisible = false;
            StringAssert.DoesNotContain("giant", ReadAim(caster, z, spell));
        }

        [Test]
        public void WholeLine_CrowdsRetainEveryDirectionAndCountVisibleOverflow()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, typeof(Galvanism_RailSpike));
            Reveal(z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        for (int i = 1; i <= 3; i++)
                            MarlbackScrabbler(z, 10 + dx * i, 10 + dy * i).AddPart(
                                new RenderPart { DisplayName = "long name for a visible visitor", Visible = i != 3 });
            var preview = ReadAim(caster, z, spell);
            foreach (var side in new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" })
                StringAssert.Contains("\n" + side + " 1  ", preview);
            Assert.AreEqual(8, preview.Split(new[] { "+1 more" }, System.StringSplitOptions.None).Length - 1);
        }

