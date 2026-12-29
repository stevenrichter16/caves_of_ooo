        [Test]
        public void WholeLine_CrowdedLineKeepsTheVisibleBystanderInView()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, typeof(Galvanism_RailSpike));
            Reveal(z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                    {
                        var snake = MarlbackScrabbler(z, 10 + dx, 10 + dy);
                        snake.AddPart(new RenderPart { DisplayName = "snake" });
                        snake.AddPart(new BrainPart());
                        snake.GetPart<BrainPart>().PersonalEnemies.Add(caster);
                    }
            string before = ReadAim(caster, z, spell);
            var visitor = MarlbackScrabbler(z, 12, 10);
            var appearance = new RenderPart { DisplayName = "Dovrin Ternfold, farmer", Visible = false };
            visitor.AddPart(appearance);
            Assert.AreEqual(before, ReadAim(caster, z, spell));
            appearance.Visible = true;
            string crowded = ReadAim(caster, z, spell);
            StringAssert.Contains("E 2  Dovrin", crowded);
            StringAssert.Contains("+1 more", crowded);
            StringAssert.Contains("NW 1  snake", crowded);
            Assert.True(caster.GetPart<ActivatedAbilitiesPart>().RemoveAbility(spell.ID));
            Assert.IsNull(Forecast(caster, z, spell));
        }

        [TestCase(typeof(Galvanism_GroundSurge))]
        [TestCase(typeof(Pyromancy_Oilmark))]
        public void WholeLine_GroundBeforeAWallCanStillCostATurn(System.Type type)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var barrier = new Entity { ID = "gate" };
            barrier.Tags["Solid"] = "";
            barrier.AddPart(new RenderPart { DisplayName = "barrier" });
            Assert.True(z.AddEntity(barrier, 8, 10));
            StringAssert.Contains("W  1 open tile", ReadAim(caster, z, spell));
            Assert.True(Cast(caster, z, spell.Command, -1, 0).handled);
            Assert.Greater(spell.CooldownRemaining, 0);
        }

