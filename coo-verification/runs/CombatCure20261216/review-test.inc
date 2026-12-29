        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        public void AnActualDrinkReportsOnlyObservedChangesAndNeverReturnsAnNpcBottleToThePlayer(int stacks, bool visible)
        {
            var zone = new Zone();
            var patient = F.Owner(creature: true);
            patient.AddPart(new InventoryPart { MaxWeight = 1000 });
            F.Place(zone, patient, 9, 9);
            zone.GetCell(9, 9).IsVisible = visible;
            var item = Carry(patient, "Antidote");
            Assert.True(patient.ApplyEffect(new PoisonedEffect()));
            Assert.True(patient.ApplyEffect(new ParchedEffect { Stacks = stacks }));
            var again = new ReexposeOnCure();
            patient.AddPart(again);
            MessageLog.Clear();
            Assert.True(item.GetPart<TonicPart>().ApplyTo(patient, patient, zone, consumeItem: true));
            Assert.AreEqual(1, again.Calls);
            Assert.True(patient.HasEffect<PoisonedEffect>());
            Assert.AreEqual(stacks - 1, patient.GetEffect<ParchedEffect>()?.Stacks ?? 0);
            Assert.AreEqual("TonicFlask", patient.GetPart<InventoryPart>().Objects.Single().BlueprintName);
            var lines = MessageLog.GetRecent(10);
            Assert.AreEqual(visible ? 4 : 0, lines.Count, string.Join(" | ", lines));
            if (visible)
            {
                StringAssert.Contains("no longer poisoned", lines[0]);
                StringAssert.Contains("is poisoned", lines[1]);
                StringAssert.Contains("parch", lines[2]);
                StringAssert.Contains("drinks", lines[3]);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnUnseenBleedOrPoisonStillStartsAndEndsWithoutDisclosingThePatient(bool poison)
        {
            var zone = new Zone();
            var patient = F.Owner(creature: true);
            F.Place(zone, patient, 9, 9);
            zone.GetCell(9, 9).IsVisible = false;
            Effect effect = poison ? (Effect)new PoisonedEffect() : new BleedingEffect();
            MessageLog.Clear();
            Assert.True(patient.ApplyEffect(effect));
            Assert.True(patient.GetPart<StatusEffectsPart>().RemoveEffect(effect));
            Assert.IsEmpty(MessageLog.GetRecent(10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WaterUnderfootReportsOneVisibleRecovery(bool visible)
        {
            var zone = new Zone();
            var patient = F.Owner(creature: true);
            F.Place(zone, patient, 9, 9);
            zone.GetCell(9, 9).IsVisible = visible;
            Assert.True(patient.ApplyEffect(new ParchedEffect(), null, zone));
            zone.TileState.WriteCoating(9, 9, "water", 6);
            MessageLog.Clear();
            for (int i = 0; i < 2 && patient.HasEffect<ParchedEffect>(); i++)
            {
                var turn = GameEvent.New("EndTurn");
                turn.SetParameter("Zone", (object)zone);
                patient.FireEventAndRelease(turn);
            }
            Assert.False(patient.HasEffect<ParchedEffect>());
            var lines = MessageLog.GetRecent(10);
            Assert.AreEqual(visible ? 1 : 0, lines.Count, string.Join(" | ", lines));
            if (visible) StringAssert.Contains("water", lines.Single().ToLowerInvariant());
        }

