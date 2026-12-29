        public static IEnumerable ObserverCases()
        {
            foreach (string result in new[] { "miss", "blocked", "zero", "hit", "critical", "lethal" })
            foreach (string sight in new[] { "both", "source", "target", "neither", "no viewer" })
                yield return new TestCaseData(result, sight);
        }

        [TestCaseSource(nameof(ObserverCases))]
        public void Bystander_ReportsOnlyWhatTheTravelerSaw(string outcome, string sight)
        {
            var zone = new Zone();
            var attacker = Fighter("scrabbler");
            var defender = Fighter("Copperstripe");
            var traveler = Fighter("you");
            if (sight != "no viewer") Assert.True(zone.AddEntity(traveler, 3, 5));
            // A traveler can be tagged after placement. An absent one sees nothing here.
            traveler.SetTag("Player");
            Assert.True(zone.AddEntity(attacker, 5, 5));
            Assert.True(zone.AddEntity(defender, 6, 5));
            zone.GetCell(5,5).IsVisible = sight == "both" || sight == "source";
            zone.GetCell(6,5).IsVisible = true;
            defender.GetPart<RenderPart>().Visible = sight == "both" || sight == "target";
            defender.SetStatValue("DV", outcome == "miss" ? 99 : 0);
            defender.GetPart<ArmorPart>().AV = outcome == "blocked" ? 99 : 0;
            if (outcome == "lethal") defender.SetStatValue("Hitpoints", 1);
            var strike = new MeleeWeaponPart { BaseDamage = outcome == "zero" ? "1d1-1" : "1d1" };
            attacker.AddPart(strike);
            CombatSystem.PerformSingleAttack(attacker, defender, strike, true, zone,
                new BranchRandom(outcome == "critical" ? 20 : 10), "[left hand: rake]");
            bool loss = outcome == "lethal" || outcome == "hit" || outcome == "critical";
            Assert.AreEqual(loss, defender.GetStatValue("Hitpoints") < 999);
            Assert.AreEqual(outcome == "lethal", CombatSystem.IsDeathHandled(defender));
            string log = string.Join("\n", MessageLog.GetMessages());
            if (sight == "neither") { Assert.IsEmpty(log); return; }
            if (sight == "source")
            {
                Assert.AreEqual("scrabbler [left hand: rake] attacks something.", log);
                return;
            }
            StringAssert.Contains("Copperstripe", log);
            Assert.AreEqual(sight != "target", log.Contains("scrabbler"), log);
            Assert.AreEqual(sight != "target", log.Contains("rake"), log);
            if (outcome == "hit" || outcome == "critical") StringAssert.Contains("HP remaining", log);
            if (outcome == "lethal") StringAssert.Contains("is killed", log);
        }

        [Test]
        public void Bystander_VisibleFootprintEdgeCountsEvenWhenAnchorIsHidden()
        {
            var zone = new Zone();
            var actor = Fighter("scrabbler");
            var other = Fighter("giant");
            var traveler = Fighter("you");
            traveler.SetTag("Player");
            other.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(zone.AddEntity(traveler, 3, 5));
            Assert.True(zone.AddEntity(actor, 5, 5));
            Assert.True(zone.AddEntity(other, 7, 5));
            zone.GetCell(5,5).IsVisible = zone.GetCell(6,5).IsVisible = true;
            zone.GetCell(7,5).IsVisible = false;
            CombatSystem.PerformSingleAttack(actor, other, null, true, zone, new BranchRandom(10));
            StringAssert.Contains("giant", MessageLog.GetLast());
        }

