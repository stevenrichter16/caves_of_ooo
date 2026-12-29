        [TestCase(true, true)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void Confusion_DescribesOnlyAvailablePenaltiesAndLeavesMovementAlone(bool agility, bool dodge)
        {
            var zone = new Zone("step");
            var e = MakeCreature(zone, 5, 5);
            if (!agility) e.Statistics.Remove("Agility");
            if (!dodge) e.Statistics.Remove("DV");
            int before = CombatSystem.GetDV(e);
            Assert.True(e.ApplyEffect(new ConfusedEffect(4), null, zone));
            var effect = e.GetEffect<ConfusedEffect>();
            var text = EffectDescriber.Describe(effect);
            StringAssert.Contains("4 turns", text);
            StringAssert.DoesNotContain("stagger", text);
            Assert.AreEqual(agility, text.Contains("Agility"));
            Assert.AreEqual(dodge, text.Contains("dodge"));
            Assert.True(effect.AllowAction(e));
            Assert.True(MovementSystem.TryMoveTo(e, zone, 4, 5));
            Assert.AreSame(zone.GetCell(4, 5), zone.GetEntityCell(e));
            e.GetPart<StatusEffectsPart>().RemoveEffect<ConfusedEffect>();
            Assert.AreEqual(before, CombatSystem.GetDV(e));
        }

        [TestCase(1, 4)]
        [TestCase(4, 4)]
        [TestCase(9, 9)]
        [TestCase(Effect.DURATION_INDEFINITE, Effect.DURATION_INDEFINITE)]
        public void ConfusionGas_BreathingAgainKeepsOnePenaltyWithoutAnnouncingRecovery(int old, int expected)
        {
            var zone = new Zone("vapor");
            var e = MakeCreature(zone, 5, 5);
            e.Tags["Player"] = "";
            var gas = GasFactory.SpawnGas(zone, 5, 5, "confusion-vapor").GetPart<GasConfusionPart>();
            int before = CombatSystem.GetDV(e);
            Assert.True(e.ApplyEffect(new ConfusedEffect(old), null, zone));
            var original = e.GetEffect<ConfusedEffect>();
            int count = MessageLog.Count;
            Assert.True(gas.ApplyGas(e, zone));
            Assert.AreSame(original, e.GetEffect<ConfusedEffect>());
            Assert.AreEqual(expected, original.Duration);
            Assert.AreEqual(count, MessageLog.Count);
            Assert.AreEqual(12, e.GetStatValue("Agility"));
            Assert.AreEqual(4, e.GetStatValue("DV"));
            Assert.AreEqual(before - 3, CombatSystem.GetDV(e));
            e.GetPart<StatusEffectsPart>().RemoveEffect<ConfusedEffect>();
            Assert.AreEqual(before, CombatSystem.GetDV(e));
            Assert.AreEqual(count + 1, MessageLog.Count);
        }

        [TestCase(true, true, 2)]
        [TestCase(false, true, 0)]
        [TestCase(true, false, 0)]
        public void Confusion_OnlyReportsObservedOnsetAndRecovery(bool visible, bool shown, int reports)
        {
            var zone = new Zone("hidden");
            var e = MakeCreature(zone, 5, 5);
            zone.GetCell(5, 5).IsVisible = visible;
            zone.GetCell(5, 5).Explored = true;
            e.GetPart<RenderPart>().Visible = shown;
            Assert.True(e.ApplyEffect(new ConfusedEffect(2), null, zone));
            Assert.False(e.ApplyEffect(new ConfusedEffect(7), null, zone));
            Assert.AreEqual(2, e.GetEffect<ConfusedEffect>().Duration);
            e.GetPart<StatusEffectsPart>().RemoveEffect<ConfusedEffect>();
            Assert.AreEqual(reports, MessageLog.Count);
        }

