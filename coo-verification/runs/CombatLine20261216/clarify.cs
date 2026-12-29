        [TestCase(typeof(Galvanism_ArcBolt), "E 1  Dovrin Ternfold")]
        [TestCase(typeof(Galvanism_RailSpike), "E 1  Dovrin Ternfold")]
        [TestCase(typeof(Hydromancy_Undertow), "E 1  Dovrin T. (no pull)")]
        public void SpellAim_FitsANamedVisitorWithoutHalfAProfession(System.Type type, string expected)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var farmer = MarlbackScrabbler(z, 6, 5);
            farmer.AddPart(new RenderPart { DisplayName = "Dovrin Ternfold, farmer" });
            StringAssert.EndsWith(expected, ReadAim(caster, z, spell));
            Assert.AreEqual("Dovrin Ternfold, farmer", farmer.GetDisplayName());
        }

        [TestCase("you", "You lay a slick of oil across 4 paces.")]
        [TestCase("Dovrin", "Dovrin lays a slick of oil across 4 paces.")]
        public void WholeLine_OilmarkNamesTheCaster(string name, string expected)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            caster.AddPart(new RenderPart { DisplayName = name });
            if (name != "you") caster.Tags.Remove("Player");
            var spell = LearnLine(caster, typeof(Pyromancy_Oilmark));
            Reveal(z);
            Assert.True(Cast(caster, z, spell.Command, 1, 0).handled);
            CollectionAssert.Contains(MessageLog.GetMessages(), expected);
        }

