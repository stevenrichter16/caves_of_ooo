        static string[] Attacks(Entity who, CavesOfOoo.Core.Inventory.Planning.EquipPlan plan, bool preview)
        {
            var method = typeof(CombatSystem).GetMethod(preview ? "PreviewHandAttacks" : "GatherMeleeWeapons",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(method);
            var list = (System.Collections.IEnumerable)method.Invoke(null,
                new object[] { who, preview ? (object)plan : who.GetPart<Body>() });
            return list.Cast<object>().Select(slot =>
            {
                var type = slot.GetType();
                var part = (BodyPart)type.GetField("BodyPart").GetValue(slot);
                var attack = (MeleeWeaponPart)type.GetField("Weapon").GetValue(slot);
                return $"{part.ID} {attack.ParentEntity.GetDisplayName()} {type.GetField("IsPrimary").GetValue(slot)}";
            }).ToArray();
        }

        [Test]
        public void EveryShippedHandPlacementPredictsTheActualNextAttackSet()
        {
            var planner = new CavesOfOoo.Core.Inventory.Planning.EquipPlanner();
            int items = 0, choices = 0;
            foreach (var pair in factory.Blueprints.Where(b => b.Value.Parts.ContainsKey("Equippable")))
            {
                var sample = factory.CreateEntity(pair.Key);
                if (sample?.GetPart<EquippablePart>()?.GetSlotArray().Any(s => s.Trim() == "Hand") != true) continue;
                items++;
                foreach (int index in new[] { 0, 1 })
                {
                    var who = factory.CreateEntity("Player");
                    var item = factory.CreateEntity(pair.Key);
                    Assert.True(who.GetPart<InventoryPart>().AddObject(item), pair.Key);
                    var hands = who.GetPart<Body>().GetPartsByType("Hand");
                    var plan = planner.Build(who, item, hands[index]);
                    Assert.True(plan.IsValid, pair.Key + " " + plan.FailureReason);
                    var expected = Attacks(who, plan, true);
                    Assert.True(hands.All(h => h.Equipped == null), pair.Key);
                    Assert.True(InventorySystem.Equip(who, item, hands[index]), pair.Key);
                    var actual = Attacks(who, null, false);
                    CollectionAssert.AreEqual(actual, expected, pair.Key);
                    CollectionAssert.AreEqual(actual, Attacks(who, null, true), pair.Key);
                    Assert.AreEqual(plan.ClaimedParts.Count(p => p.Type == "Hand") > 1 ? 1 : 2, actual.Length, pair.Key);
                    choices++;
                }
            }
            TestContext.WriteLine($"Checked {items} hand blueprints and {choices} placements.");
            Assert.GreaterOrEqual(items, 45);
        }

        [Test]
        public void DisplacingBothSupportsRestoresTheOtherHandsNaturalAttackInThePreview()
        {
            var hands = body.GetPartsByType("Hand");
            var old = Carry("Greatsword");
            var light = Carry("Torch");
            Assert.True(InventorySystem.Equip(actor, old, hands[1]));
            var plan = new CavesOfOoo.Core.Inventory.Planning.EquipPlanner().Build(actor, light, hands[1]);
            var preview = Attacks(actor, plan, true);
            Assert.AreEqual(2, preview.Length);
            Assert.True(preview.All(s => s.Contains("fist")));
            Assert.True(hands.All(hand => hand.Equipped == old));
            Assert.True(InventorySystem.Equip(actor, light, hands[1]));
            CollectionAssert.AreEqual(Attacks(actor, null, false), preview);
        }

        [Test]
        public void ADetachedPrimaryHandDoesNotLeaveTheRemainingSwingSecondary()
        {
            var hands = body.GetPartsByType("Hand");
            var dagger = Carry("Dagger");
            Assert.True(InventorySystem.Equip(actor, dagger, hands[1]));
            Assert.True(body.Dismember(hands[0]));
            var preview = Attacks(actor, null, true);
            CollectionAssert.AreEqual(Attacks(actor, null, false), preview);
            Assert.AreEqual(1, preview.Length);
            StringAssert.EndsWith("dagger True", preview[0]);
        }

