        static Effect MatchingAilment(string target) => target switch
        {
            nameof(BleedingEffect) => new BleedingEffect(),
            nameof(PoisonedEffect) => new PoisonedEffect(),
            nameof(BurningEffect) => new BurningEffect(),
            nameof(ConfusedEffect) => new ConfusedEffect(),
            nameof(FungalInfectionEffect) => new FungalInfectionEffect(),
            "All" => new CharredEffect(), // No usual removal message.
            _ => throw new ArgumentException("Add a recovery case for " + target)
        };

        [TestCase("KnotflaxBandage")]
        [TestCase("ClaspbeanPulp")]
        [TestCase("MargincressRibbon")]
        [TestCase("Antidote")]
        [TestCase("SumpsievePad")]
        [TestCase("BurnSalve")]
        [TestCase("SootrootPulp")]
        [TestCase("AbsentmintLeaf")]
        [TestCase("BrinebuttonPaste")]
        [TestCase("Panacea")]
        public void OneRecoveryPerCuredConditionThenOnlyAnItemUseIfAlreadyClear(string id)
        {
            var zone = new Zone();
            var actor = Actor(zone);
            actor.GetPart<RenderPart>().DisplayName = "you";
            var item = Carry(actor, id);
            var cure = item.GetPart<CureTonicPart>().CureEffect;
            var condition = MatchingAilment(cure);
            var thermal = new ThermalPart();
            actor.AddPart(thermal);
            Assert.True(actor.ApplyEffect(condition, null, zone));
            var part = item.GetPart<TonicPart>();
            var use = "You " + (part.Drink ? "drink " : "apply ") + item.GetPart<RenderPart>().DisplayName + ".";
            MessageLog.Clear();
            Assert.True(part.ApplyTo(actor, actor, zone));
            Assert.False(actor.GetPart<StatusEffectsPart>().GetAllEffects().Contains(condition));
            var lines = MessageLog.GetRecent(10);
            Assert.AreEqual(2, lines.Count, string.Join(" | ", lines));
            Assert.AreEqual(use, lines.Last());
            StringAssert.DoesNotContain("Effect", lines[0]);
            if (condition is BurningEffect) Assert.LessOrEqual(thermal.Temperature, thermal.AmbientTemperature);
            MessageLog.Clear();
            Assert.True(part.ApplyTo(actor, actor, zone));
            CollectionAssert.AreEqual(new[] { use }, MessageLog.GetRecent(10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EachShippedCureRespectsWhoCanSeeThePatient(bool visible)
        {
            var catalog = factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("CureTonic")).ToList();
            Assert.IsNotEmpty(catalog);
            foreach (var bp in catalog)
            {
                var zone = new Zone();
                var patient = F.Owner(creature: true);
                F.Place(zone, patient, 7, 8);
                zone.GetCell(7, 8).IsVisible = visible;
                var item = factory.CreateEntity(bp.Name);
                var effect = MatchingAilment(item.GetPart<CureTonicPart>().CureEffect);
                Assert.True(patient.ApplyEffect(effect, null, zone), bp.Name);
                MessageLog.Clear();
                Assert.True(item.GetPart<TonicPart>().ApplyTo(patient, patient, zone));
                Assert.False(patient.GetPart<StatusEffectsPart>().GetAllEffects().Contains(effect));
                var lines = MessageLog.GetRecent(10);
                Assert.AreEqual(visible ? 2 : 0, lines.Count, bp.Name + " " + string.Join(" | ", lines));
                if (visible) StringAssert.Contains("probe", lines[0]);
            }
        }

        [TestCase("Antidote")]
        [TestCase("SumpsievePad")]
        [TestCase("Panacea")]
        public void MixedPoisonsGiveDistinctRecoveriesAndPreserveBoon(string id)
        {
            var zone = new Zone();
            var actor = Actor(zone);
            var item = Carry(actor, id);
            var boon = new StoneskinEffect();
            Assert.True(actor.ApplyEffect(boon));
            Assert.True(actor.ApplyEffect(new PoisonedEffect()));
            Assert.True(actor.ApplyEffect(new PoisonedByGasEffect { Duration = 5 }));
            MessageLog.Clear();
            Assert.True(item.GetPart<TonicPart>().ApplyTo(actor, actor, zone, showUseMessage: false));
            CollectionAssert.AreEqual(new Effect[] { boon }, actor.GetPart<StatusEffectsPart>().GetAllEffects());
            var lines = MessageLog.GetRecent(10);
            Assert.AreEqual(2, lines.Count, string.Join(" | ", lines));
            StringAssert.Contains("poison", lines[0]);
            StringAssert.DoesNotContain("gas", lines[0]);
            StringAssert.Contains("gas", lines[1]);
        }

        [TestCase("Antidote")]
        [TestCase("Panacea")]
        public void ReexposureFollowsOneRecoveryWithNoLaterAllClear(string id)
        {
            var zone = new Zone();
            var actor = Actor(zone);
            actor.GetPart<RenderPart>().DisplayName = "you";
            Assert.True(actor.ApplyEffect(new PoisonedEffect()));
            actor.AddPart(new ReexposeOnCure());
            var item = Carry(actor, id, 2);
            MessageLog.Clear();
            Assert.True(InventorySystem.PerformAction(actor, item, "ApplyTonic", zone));
            Assert.True(actor.HasEffect<PoisonedEffect>());
            Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
            var lines = MessageLog.GetRecent(10);
            Assert.AreEqual(3, lines.Count, string.Join(" | ", lines));
            StringAssert.Contains("no longer poisoned", lines[0]);
            Assert.AreEqual("You are poisoned!", lines[1]);
            Assert.AreEqual("You drink " + item.GetPart<RenderPart>().DisplayName + ".", lines[2]);
        }

