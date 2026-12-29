        [TestCase(null)]
        [TestCase("Torch")]
        [TestCase("Buckler")]
        public void HandCardsDistinguishAnOpeningFistFromAnExtraSwing(string left)
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                if (left != null) Assert.True(r.Pack.EquipToBodyPart(r.Carry(left), hands[0]));
                var item = r.Carry("Dagger");
                Assert.True(r.Pack.EquipToBodyPart(item, hands[1]));
                r.Open(); RequireView(r);
                StringAssert.Contains("FIST (MAIN SWING)", VisibleText(r));
                StringAssert.Contains("15% TO SWING", VisibleText(r));
                Assert.AreSame(item, hands[1].Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(-30, 0)]
        [TestCase(7, 22)]
        [TestCase(150, 100)]
        public void HandCardsUseTheWearersActualSwingChance(int bonus, int shown)
        {
            using (var r = new Rig())
            {
                r.Player.Statistics["MultiWeaponSkillBonus"] = new Stat { Owner = r.Player,
                    Name = "MultiWeaponSkillBonus", BaseValue = bonus, Min = -200, Max = 200 };
                r.Open(); RequireView(r);
                StringAssert.Contains($"FIST ({shown}% TO SWING)", VisibleText(r));
                Assert.True(r.Player.GetPart<Body>().GetPartsByType("Hand").All(h => h.Equipped == null));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChoosingAHandShowsWhichSwingWillUseTheGearBeforeCommitting(bool flat)
        {
            using (var r = new Rig(flat))
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                var light = r.Carry("Torch");
                Assert.True(r.Pack.EquipToBodyPart(light, hands[0]));
                var item = r.Carry("Dagger");
                r.Open(); RequireView(r);
                Set(r.UI, "_equipmentGearItem", item);
                Call(r.UI, "ActivateEquipmentGear");
                StringAssert.Contains("RIGHT HAND - 15% TO SWING", VisibleText(r));
                StringAssert.Contains("NO EQUIPMENT WILL BE REMOVED", VisibleText(r));
                Call(r.UI, "OpenBodyPartPicker");
                StringAssert.Contains("LEFT HAND - MAIN SWING", VisibleText(r));
                StringAssert.Contains("RIGHT HAND - 15% TO SWING", VisibleText(r));
                Call(r.UI, "ChooseManualEquipmentPlacement", item, hands[0]);
                StringAssert.Contains("LEFT HAND - MAIN SWING", VisibleText(r));
                StringAssert.Contains("WILL UNEQUIP", VisibleText(r));
                Assert.AreSame(light, hands[0].Equipped);
                Assert.IsNull(hands[1].Equipped);
                Assert.True(r.Pack.Objects.Contains(item));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void ASecondHandSupportingTheSameItemGetsNoPhantomSwing(int first)
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                var item = r.Carry("Greatsword");
                Assert.True(InventorySystem.Equip(r.Player, item, hands[first]));
                r.Open(); RequireView(r);
                string text = VisibleText(r);
                StringAssert.Contains("SUPPORT ONLY", text);
                StringAssert.Contains("MAIN SWING", text);
                StringAssert.DoesNotContain("TO SWING", text);
                StringAssert.DoesNotContain("FIST (", text);
                Assert.AreSame(item, hands[1 - first].Equipped);
                Assert.AreSame(item, StartingBuildService.PrimaryHandWeapon(r.Player));
            }
        }

