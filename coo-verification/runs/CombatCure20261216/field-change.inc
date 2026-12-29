        [TestCase(true)]
        [TestCase(false)]
        public void FieldHealingUsesThePatientsNameAndBottleOnlyWhenVisible(bool visible)
        {
            var actor = f.Actor();
            var target = f.Threat(actor);
            f.Zone.GetEntityCell(actor).IsVisible = visible;
            f.Supply(actor);
            MessageLog.Clear();
            Assert.True(f.Use(actor, target));
            Assert.AreEqual(15, actor.GetStatValue("Hitpoints"));
            Assert.AreEqual("TonicFlask", actor.GetPart<InventoryPart>().Objects.Single().BlueprintName);
            var lines = MessageLog.GetRecent(10);
            Assert.AreEqual(visible ? 2 : 0, lines.Count, string.Join(" | ", lines));
            if (visible)
            {
                StringAssert.Contains("test patchbearer heals 8 HP", lines[0]);
                StringAssert.Contains("test patchbearer drinks healing tonic", lines[1]);
            }
        }

