from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/FiftyWorldEnvironmentTests.cs')
s=p.read_text()
a=s.index('        [Test] public void EachFireDryingAction')
p.write_text(s[:a]+'''
        Entity VisibleHeat(string kind = "SpreadCookingCoals", int x = 11, int y = 10)
        {
            var hearth = Place(kind == "oven" ? "PhysicalObject" : kind, x, y);
            if (kind == "oven") hearth.AddPart(new CampfirePart());
            hearth.GetPart<PhysicsPart>().Takeable = false;
            if (hearth.GetPart<FuelPart>() is FuelPart fuel) fuel.FuelMass = 9;
            if (hearth.GetPart<ThermalPart>() is ThermalPart heat) heat.Temperature = 450;
            var cell = Zone.GetCell(x, y);
            cell.IsVisible = cell.Explored = true;
            return hearth;
        }

        InventoryAction[] DryFromItem(Entity gear) =>
            Actions(gear).Where(a => a.Display.StartsWith("dry by ")).ToArray();

        [TestCase("SpreadCookingCoals")]
        [TestCase("Campfire")]
        [TestCase("FieldCampfire")]
        [TestCase("CampHearth")]
        [TestCase("oven")]
        public void PackDryHeatMatchesTheHearthAndDoesNotSpendExtraFuel(string kind)
        {
            var fire = VisibleHeat(kind);
            var gear = WetGear();
            var other = WetGear();
            var row = DryFromItem(gear).Single();
            Assert.That(row.Display, Does.Contain("east").And.Contain("50% to 25%"));
            Assert.That(Actions(fire).Single(a => a.WorldMenuInput == gear).Display, Does.Contain("50% to 25%"));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(gear, row.Command));
            Assert.AreEqual(.25f, gear.GetEffect<WetEffect>().Moisture);
            Assert.AreEqual(.50f, other.GetEffect<WetEffect>().Moisture);
            Assert.True(Pack.Contains(gear));
            Assert.False(Act(gear, row.Command), "Spent quote");
            Assert.True(Act(gear, DryFromItem(gear).Single().Command));
            Assert.False(gear.HasEffect<WetEffect>());
            Assert.IsEmpty(DryFromItem(gear));
            if (kind != "oven") Assert.AreEqual(9f, fire.GetPart<FuelPart>().FuelMass);
        }

        [TestCase("cold")] [TestCase("spent")] [TestCase("hidden")] [TestCase("unseen")]
        [TestCase("distant")] [TestCase("takeable")] [TestCase("frozen")] [TestCase("scenery")]
        public void PackDryHeatRequiresUsableGearAndAVisibleHotHearth(string why)
        {
            var gear = WetGear();
            var fire = why == "scenery" ? BurningProp() : VisibleHeat();
            var cell = Zone.GetEntityCell(fire);
            if (why == "scenery") cell.IsVisible = cell.Explored = true;
            if (why == "cold") fire.GetPart<ThermalPart>().Temperature = 25;
            if (why == "spent") fire.GetPart<FuelPart>().FuelMass = 0;
            if (why == "hidden") fire.GetPart<RenderPart>().Visible = false;
            if (why == "unseen") cell.IsVisible = false;
            if (why == "distant") Zone.MoveEntity(fire, 12, 10);
            if (why == "takeable") fire.GetPart<PhysicsPart>().Takeable = true;
            if (why == "frozen")
            {
                gear.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" });
                Assert.True(gear.ApplyEffect(new FrozenEffect(1)));
            }
            Assert.IsEmpty(DryFromItem(gear));
        }

        [Test]
        public void PackDryHeatBindsTheChosenFireAcrossDiagonalAndUnderfootChoices()
        {
            var nw = VisibleHeat("SpreadCookingCoals", 9, 9);
            VisibleHeat("Campfire", 10, 10);
            var gear = WetGear();
            var rows = DryFromItem(gear);
            Assert.AreEqual(2, rows.Length);
            var diagonal = rows.Single(a => a.Display.Contains("northwest"));
            var underfoot = rows.Single(a => a.Display.Contains("here"));
            nw.GetPart<ThermalPart>().Temperature = 25;
            Assert.False(Act(gear, diagonal.Command));
            Assert.AreEqual(.5f, gear.GetEffect<WetEffect>().Moisture);
            Assert.True(Act(gear, underfoot.Command));
        }

        [TestCase(true, "wet")] [TestCase(false, "wet")]
        [TestCase(true, "drop")] [TestCase(false, "drop")]
        [TestCase(true, "cold")] [TestCase(false, "cold")]
        [TestCase(true, "replace")] [TestCase(false, "replace")]
        public void PackDryHeatInterruptedAtEitherEndKeepsTheIndependentChange(bool fromItem, string why)
        {
            var fire = VisibleHeat();
            var gear = WetGear();
            var wet = gear.GetEffect<WetEffect>();
            string command = fromItem ? DryFromItem(gear).Single().Command : Actions(fire).Single(a => a.Name == "DryGear").Command;
            bool changed = false;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID != "AfterInventoryAction" || changed) return;
                changed = true;
                if (why == "wet") wet.Moisture += .125f;
                if (why == "drop") Pack.RemoveObject(gear);
                if (why == "cold") fire.GetPart<ThermalPart>().Temperature = 25;
                if (why == "replace")
                {
                    gear.GetPart<StatusEffectsPart>().RemoveEffect(wet);
                    gear.ApplyEffect(new WetEffect(.1f));
                }
            }});
            Assert.False(Act(fromItem ? gear : fire, command));
            Assert.True(changed);
            Assert.AreEqual(why == "replace" ? .1f : why == "wet" ? .625f : .5f, gear.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(why != "drop", Pack.Contains(gear));
        }

''' +s[a:])
