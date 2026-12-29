from pathlib import Path
def insert(name,body):
 p=Path('Assets/Tests/EditMode/Gameplay/'+name+'Tests.cs');s=p.read_text();i=s.rindex('\n    }');assert 'LightPreview' not in s;p.write_text(s[:i]+'\n'+body+s[i:])
insert('Items/MachineTorchReadout',r'''
        [TestCase("Torch", .57f, true)]
        [TestCase("Torch", .35f, false)]
        [TestCase("Torch", .27f, false)]
        [TestCase("WickrushCandle", .57f, true)]
        [TestCase("WickrushCandle", .35f, false)]
        [TestCase("WickrushCandle", .27f, false)]
        public void LightPreviewMatchesBothPortableLights(string blueprint, float moisture, bool blocked)
        {
            var target = factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(target, 11, 10));
            var fire = factory.CreateEntity("Campfire");
            Assert.True(zone.AddEntity(fire, 9, 10));
            foreach (var cell in new[] { zone.GetEntityCell(target), zone.GetEntityCell(fire) })
                cell.IsVisible = cell.Explored = true;
            target.GetPart<LightSourcePart>().Enabled = false;
            target.GetPart<ThermalPart>().Temperature = 25f;
            Assert.True(target.ApplyEffect(new WetEffect(moisture)));
            var wet = target.GetEffect<WetEffect>();
            wet.Moisture = moisture;
            var row = WorldInteractionSystem.GatherActions(target, actor).Single(a => a.Name == "Light");
            Assert.AreEqual(blocked, row.IsDisabled);
            Assert.That(EffectDescriber.Describe(wet), Does.Contain(blocked ? "35%" : "Dry enough"));
            if (blocked) Assert.That(row.DisabledReason, Does.Contain("35%"));
            Assert.AreEqual(blocked, !InventorySystem.PerformAction(actor, target, "LightTorch", zone));
            Assert.AreEqual(!blocked, target.GetPart<TorchLightPart>().ControlledFlameActive);
        }

        [TestCase(.01f, false, false)]
        [TestCase(.20f, false, false)]
        [TestCase(.2001f, true, false)]
        [TestCase(.27f, true, false)]
        [TestCase(.35f, true, false)]
        [TestCase(.3501f, true, true)]
        [TestCase(.57f, true, true)]
        public void LightPreviewSeparatesHeatAndIncomingShockOnOrdinaryWetObjects(float moisture, bool shock, bool suppress)
        {
            var wet = new WetEffect(moisture);
            var text = EffectDescriber.Describe(wet);
            Assert.That(text, Does.Not.Contain("douses flame").And.Not.Contain("Dry enough"));
            Assert.AreEqual(shock, text.ToLowerInvariant().Contains("shock"), text);
            Assert.AreEqual(suppress, text.Contains("ignition"), text);
        }

        [TestCase("Torch")]
        [TestCase("WickrushCandle")]
        public void LightPreviewFromPackExplainsWhereToHoldAnUnlitItem(string blueprint)
        {
            var item = factory.CreateEntity(blueprint);
            item.GetPart<LightSourcePart>().Enabled = false;
            Assert.True(pack.AddObject(item));
            var row = InventorySystem.GetActions(actor, item).Single(a => a.Name == "Light");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain("Hold").And.Contain("ground"));
            Assert.False(InventorySystem.PerformAction(actor, item, "LightTorch", zone));
        }
''')
insert('Items/DensityTorchLight',r'''
        [TestCase("unseen")]
        [TestCase("distant")]
        [TestCase("cold")]
        [TestCase("empty")]
        [TestCase("frozen")]
        public void LightPreviewGivesTheImmediateReasonAndCanRecover(string why)
        {
            Hold();
            Assert.True(Act("ExtinguishTorch"));
            var fire = Fire(why == "distant" ? 12 : 11);
            var cell = zone.GetEntityCell(fire);
            if (why == "unseen") cell.IsVisible = false;
            if (why == "cold") fire.GetPart<ThermalPart>().Temperature = 25;
            if (why == "empty") torch.GetPart<FuelPart>().FuelMass = 0;
            if (why == "frozen") Assert.True(torch.ApplyEffect(new FrozenEffect()));
            var row = InventorySystem.GetActions(actor, torch).Single(a => a.Name == "Light");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain(why == "empty" ? "fuel" : why == "frozen" ? "thaw" : "fire").IgnoreCase);
            Assert.False(Act(row.Command));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
            zone.RemoveEntity(fire);
            Fire();
            torch.GetPart<FuelPart>().FuelMass = 5;
            if (why == "frozen") torch.RemoveEffect<FrozenEffect>();
            var available = InventorySystem.GetActions(actor, torch).Single(a => a.Name == "Light");
            Assert.False(available.IsDisabled);
            Assert.True(Act(available.Command));
        }
''')
