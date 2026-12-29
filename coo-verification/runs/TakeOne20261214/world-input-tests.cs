        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void SingleStackCanBeTakenDeliberatelyFromTheWorld(bool interact, bool roomForAll)
        {
            var zone = new Zone("Cinderhold ground pickup");
            var player = CreatePlayer();
            player.AddPart(new PhysicsPart());
            var pack = player.GetPart<InventoryPart>();
            pack.MaxWeight = roomForAll ? 4 : 3;
            Assert.True(zone.AddEntity(player, 10, 10));
            var food = CreateLooseItem("two rations");
            food.BlueprintName = "DriedMeat";
            food.AddPart(new StackerPart { StackCount = 2 });
            int x = interact ? 11 : 10;
            Assert.True(zone.AddEntity(food, x, 10));
            var cell = zone.GetCell(x, 10);
            cell.IsVisible = cell.Explored = true;
            if (!interact) food.AddPart(new RenderPart { Visible = true });
            var input = BuildVisibleExamineInput(player, zone);
            input.PickupUI = input.gameObject.AddComponent<PickupUI>();
            int before = input.TurnManager.TickCount;
            if (interact)
            {
                InvokeNonPublic(input, "InteractInDirection", 1, 0);
                var actions = GetMenuActions(input.WorldActionMenuUI);
                Assert.True(actions.Exists(a => a.Command == "Take"));
                var one = actions.Find(a => a.Display.StartsWith("take one", StringComparison.OrdinalIgnoreCase));
                Assert.NotNull(one, "Taking one ration is an explicit choice at the loose stack.");
                ExecuteVisibleCommand(input, one.Command);
                Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
                Assert.AreSame(cell, zone.GetEntityCell(food));
                Assert.AreEqual(2, pack.GetCarriedWeight());
                Assert.Greater(input.TurnManager.TickCount, before);
            }
            else
            {
                InvokeNonPublic(input, "TryPickupItem");
                if (roomForAll)
                {
                    CollectionAssert.Contains(pack.Objects, food);
                    Assert.AreEqual(4, pack.GetCarriedWeight());
                    Assert.False(input.PickupUI.IsOpen);
                    Assert.Greater(input.TurnManager.TickCount, before);
                }
                else
                {
                    Assert.True(input.PickupUI.IsOpen, "Offer the quantity choice when the stack is alone underfoot.");
                    CollectionAssert.Contains(GetPickupItems(input.PickupUI), food);
                    Assert.AreEqual(0, pack.GetCarriedWeight());
                    Assert.AreEqual(before, input.TurnManager.TickCount);
                }
            }
        }

