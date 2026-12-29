        static string LoadoutCommandRow(Rig r, int slot)
        {
            var bounds = Bounds(r.FindHit("PopupRow", slot + 1));
            return r.Labels().Single(t => bounds.Contains(r.BoundsOf(t).center)
                && r.BoundsOf(t).x >= bounds.x && r.BoundsOf(t).x < bounds.x + 25).Content;
        }

        [TestCase(0)] [TestCase(1)]
        public void PreparedChoice_ShowsEachNameAndCostEvenWithTheOtherOutfitSelected(int paid)
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                var boots = r.Carry("LeatherBoots");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Market", out _, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, boots));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Marsh", out _, out reason), reason);
                if (paid == 1) Assert.True(InventorySystem.UnequipItem(r.Player, boots));
                r.Open(); r.Tab(5);
                r.ActivatePainted(r.FindHit("LoadoutRow", 1 - paid));
                Call(r.UI, "OpenLedgerCommands");
                var change = LoadoutCommandRow(r, paid);
                var worn = LoadoutCommandRow(r, 1 - paid);
                StringAssert.Contains(paid == 0 ? "Market" : "Marsh", change);
                StringAssert.Contains("1 turn", change);
                StringAssert.Contains(paid == 0 ? "Marsh" : "Market", worn);
                StringAssert.Contains("already equipped", worn.ToLowerInvariant());
                StringAssert.DoesNotContain("1 turn", worn);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                r.ActivatePainted(r.FindHit("PopupRow", 2 - paid));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Call(r.UI, "OpenLedgerCommands");
                r.ActivatePainted(r.FindHit("PopupRow", 1 + paid));
                Assert.False(r.UI.IsOpen);
                Assert.True(r.UI.ConsumePendingEverydayTurn());
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(paid == 1, InventorySystem.IsEquipped(r.Player, boots));
                Assert.True(InventorySystem.IsEquipped(r.Player, cap));
            }
        }

        [Test]
        public void PreparedChoice_EmptySlotsNeverPromiseAnActionOrCreateARecord()
        {
            using (var r = new Rig())
            {
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                for (int i = 0; i < 2; ++i)
                {
                    var text = LoadoutCommandRow(r, i);
                    StringAssert.Contains(i == 0 ? "A" : "B", text);
                    StringAssert.Contains("not prepared", text.ToLowerInvariant());
                    StringAssert.DoesNotContain("1 turn", text);
                }
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsNull(PlayerLoadoutService.GetPrepared(r.Player, 0));
            }
        }

        [TestCase("LeatherArmor")] [TestCase("LeatherCap")] [TestCase("Cloak")]
        [TestCase("LeatherBoots")] [TestCase("QuarryToothTrinket")] [TestCase("RainwardBead")]
        public void PreparedChoice_MissingOriginalExplainedBeforeConfirmEvenWhenACopyIsCarried(string blueprint)
        {
            using (var r = new Rig())
            {
                var original = r.Carry(blueprint, "camp kit");
                Assert.True(InventorySystem.Equip(r.Player, original));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Camp", out _, out string reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, original));
                Assert.True(InventorySystem.Drop(r.Player, original, r.UI.CurrentZone));
                var copy = r.Carry(blueprint, "camp kit");
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                Call(r.UI, "MoveLedgerSelection", 1);
                Call(r.UI, "Render");
                var row = LoadoutCommandRow(r, 0);
                StringAssert.Contains("unavailable", row.ToLowerInvariant());
                StringAssert.DoesNotContain("1 turn", row);
                StringAssert.Contains("Missing item: camp kit", (string)Get(r.Rows("_ledgerCommands")[1], "Hint"));
                Assert.True(r.Labels().Any(t => t.Content.Contains("Carry the original item")));
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, copy));
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void PreparedChoice_AFreeOptionCannotBecomeAPaidSwitchBehindThePopup(bool commands)
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Town", out _, out string reason), reason);
                r.Open(); r.Tab(5);
                if (commands) Call(r.UI, "OpenLedgerCommands");
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                r.ActivatePainted(r.FindHit(commands ? "PopupRow" : "LoadoutAction", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, cap));
                Assert.IsNotEmpty((string)Get(r.UI, "_actionStatus"));
                r.ActivatePainted(r.FindHit("LoadoutAction", 1));
                Assert.True(InventorySystem.IsEquipped(r.Player, cap));
                Assert.True(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void PreparedChoice_ChangedSlotCannotSelectADifferentOutfitWithTheSameNameAndCost()
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                var boots = r.Carry("LeatherBoots");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Work", out var first, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, boots));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Work", out var second, out reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                Assert.True(InventorySystem.UnequipItem(r.Player, boots));
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                var state = PlayerLoadoutService.GetState(r.Player);
                state.PreparedA = second.ID;
                state.PreparedB = first.ID;
                Call(r.UI, "Render");
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsEmpty(r.Pack.GetAllEquipped());
            }
        }

