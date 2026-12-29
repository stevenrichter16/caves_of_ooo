        [TestCase(false)]
        [TestCase(true)]
        public void PartialPickupExposesALegalSmallerTakeWhenTheWholeStackIsTooHeavy(bool fromContainer)
        {
            var food = factory.CreateEntity("DriedMeat");
            food.GetPart<StackerPart>().StackCount = 2;
            int weight = InventoryPart.GetItemWeight(food);
            Assert.AreEqual(4, weight);
            Pack.MaxWeight = Pack.GetCarriedWeight() + 3;
            var chest = fromContainer ? factory.CreateEntity("Crate") : null;
            if (fromContainer)
            {
                Assert.True(zone.AddEntity(chest, 11, 10));
                Assert.True(chest.GetPart<ContainerPart>().AddItem(food));
            }
            else Assert.True(zone.AddEntity(food, 10, 10));

            var host = new GameObject("Partial pickup test");
            try
            {
                var picker = host.AddComponent<PickupUI>();
                picker.PlayerEntity = actor;
                picker.CurrentZone = zone;
                typeof(PickupUI).GetField("UseLedgerView", Private).SetValue(picker, true);
                picker.Open(new List<Entity> { food }, chest);
                string words = string.Join("\n", picker.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Where(label => label.isActiveAndEnabled).Select(label => label.text));
                StringAssert.Contains("1 lb over", words);
                Assert.That(words.ToLowerInvariant(), Does.Match(@"take (one|1|some)|choose (amount|quantity)"),
                    "The traveler needs an explicit partial pickup action for this source.");
                Assert.AreEqual(2, food.GetPart<StackerPart>().StackCount);
            }
            finally { Object.DestroyImmediate(host); }
        }

