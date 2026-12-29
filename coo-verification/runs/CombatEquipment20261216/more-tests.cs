        [TestCase(true)] [TestCase(false)]
        public void PreparedChoice_AnUnavailableSlotCannotBecomePaidUntilThePlayerSeesIt(bool originallyEmpty)
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Town", out var town, out string reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                var state = PlayerLoadoutService.GetState(r.Player);
                if (originallyEmpty) state.PreparedA = "";
                else cap.GetPart<StackerPart>().StackCount = 2;
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                state.PreparedA = town.ID;
                cap.GetPart<StackerPart>().StackCount = 1;
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, cap));
            }
        }

        [Test]
        public void PreparedChoice_FullLengthNameKeepsTimeVisibleAndEmptyOutfitWarnsAboutRemoval()
        {
            using (var r = new Rig())
            {
                string name = new string('w', 40);
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, name, out _, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, r.Carry("LeatherCap")));
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                var label = LoadoutCommandRow(r, 0);
                StringAssert.Contains("1 turn", label);
                StringAssert.Contains("wwwww", label);
                StringAssert.Contains("all", (string)Get(r.Rows("_ledgerCommands")[1], "Hint"));
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.ConsumePendingEverydayTurn());
                Assert.IsEmpty(r.Pack.GetAllEquipped());
            }
        }

        [Test]
        public void PreparedChoice_EveryAuthoredSkillGrantSurvivesPreviewAndLeavesWithItsOutfit()
        {
            string[] items;
            using (var catalog = new Rig())
                items = catalog.Factory.Blueprints.Where(pair => pair.Value.Parts.TryGetValue("Equippable", out var part)
                    && part.TryGetValue("EquipSkillBonuses", out var value) && !string.IsNullOrEmpty(value))
                    .Select(pair => pair.Key).ToArray();
            CollectionAssert.Contains(items, "RainwardBeadTrinket");
            foreach (string blueprint in items)
            using (var r = new Rig())
            {
                var item = r.Carry(blueprint);
                var skills = r.Player.GetPart<CavesOfOoo.Skills.SkillsPart>();
                var granted = CavesOfOoo.Skills.SkillModifiers.Parse(item.GetPart<EquippablePart>().EquipSkillBonuses);
                Assert.IsNotEmpty(granted, blueprint);
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Light", out _, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, item), blueprint);
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Travel", out _, out reason), reason);
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                foreach (var rank in granted) Assert.AreEqual(rank.Amount, skills.GetRank(rank.StatName), blueprint);
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.ConsumePendingEverydayTurn(), blueprint);
                foreach (var rank in granted) Assert.AreEqual(0, skills.GetRank(rank.StatName), blueprint);
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                r.ActivatePainted(r.FindHit("PopupRow", 2));
                Assert.True(r.UI.ConsumePendingEverydayTurn(), blueprint);
                Assert.True(InventorySystem.IsEquipped(r.Player, item), blueprint);
                foreach (var rank in granted) Assert.AreEqual(rank.Amount, skills.GetRank(rank.StatName), blueprint);
            }
        }

