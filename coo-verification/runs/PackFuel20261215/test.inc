        const string PackPrefix = "FuelFromPack|";
        InventoryAction[] PackOffers(Entity item) => Actions(item).Where(row => row.Command.StartsWith(PackPrefix, StringComparison.Ordinal)).ToArray();

        [TestCase("SalvagedTimber", 10)] [TestCase("LampOil", 15)] [TestCase("PitchpodResin", 5)]
        [TestCase("DryKnotflaxChaff", 5)] [TestCase("DriedPeatBrick", 10)] [TestCase("BlastcapSpore", 0)]
        public void PackHearthFuelMatchesSinglePieceAtFire(string blueprint, int gain)
        {
            var hearth = Hearth(1, 450);
            var item = Carry(blueprint);
            if (gain == 0) { Assert.IsEmpty(PackOffers(item)); return; }
            var row = PackOffers(item).Single();
            StringAssert.Contains("east", row.Display);
            StringAssert.Contains("+" + gain + " fuel", row.Display);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            var world = Actions(hearth).Single(a => a.Command == "FeedCookingFire" || a.Command.StartsWith("FeedReagentFuel|"));
            Assert.AreEqual(world.Hint, row.Hint);
            Assert.False(CellMenu(11,10).Any(a => a.Command.StartsWith(PackPrefix)));
            Assert.True(Act(item, row.Command));
            Assert.False(Pack.Objects.Contains(item));
            Assert.AreEqual(1 + gain, Fuel(hearth).FuelMass);
            Assert.False(Act(item, row.Command));
        }

        [TestCase("SalvagedTimber")] [TestCase("PitchpodResin")] [TestCase("LiquidFlask")]
        public void PackHearthFuelUsesOnlySecondSourceAtSecondVisibleFire(string blueprint)
        {
            var east = Hearth();
            var west = Place("FieldCampfire", 9, 10);
            Fuel(west).FuelMass = Fuel(west).MaxFuel - 2;
            bool oil = blueprint == "LiquidFlask";
            var first = oil ? Flask(4, "oil") : Carry(blueprint);
            var second = Factory.CreateEntity(blueprint);
            Pack.Objects.Add(second);
            second.GetPart<PhysicsPart>().InInventory = Actor;
            if (oil) { Vessel(second).LiquidId = "oil"; Vessel(second).Volume = 3; }
            else second.GetPart<StackerPart>().StackCount = 3;
            var rows = PackOffers(second);
            Assert.AreEqual(2, rows.Length);
            var row = rows.Single(r => r.Display.Contains("west"));
            StringAssert.Contains("+2 fuel", row.Display);
            if (!oil) StringAssert.Contains("lost", row.Hint);
            Assert.True(Act(second, row.Command));
            Assert.Contains(first, Pack.Objects);
            Assert.AreEqual(oil ? 4 : 1, oil ? Units(first) : first.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(oil ? 1 : 2, oil ? Units(second) : second.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(4, Fuel(east).FuelMass);
            Assert.AreEqual(Fuel(west).MaxFuel, Fuel(west).FuelMass);
            Assert.AreEqual(1, PackOffers(second).Length);
        }

        [TestCase("SalvagedTimber")] [TestCase("LampOil")] [TestCase("LiquidFlask")]
        public void PackHearthFuelRechecksVisibilityAndFuelAndRollsBackOnlyOwnEffects(string blueprint)
        {
            var h = Hearth();
            var item = blueprint == "LiquidFlask" ? Flask(5, "oil") : Carry(blueprint);
            var cmd = PackOffers(item).Single().Command;
            Fuel(h).FuelMass += 1;
            Assert.False(Act(item, cmd));
            cmd = PackOffers(item).Single().Command;
            Zone.GetCell(11, 10).IsVisible = false;
            Assert.False(Act(item, cmd));
            Assert.IsEmpty(PackOffers(item));
            Zone.GetCell(11, 10).IsVisible = true;
            cmd = PackOffers(item).Single().Command;
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () => Fuel(h).FuelMass += 2 });
            Assert.False(Act(item, cmd));
            Assert.AreEqual(7, Fuel(h).FuelMass);
            Assert.Contains(item, Pack.Objects);
            if (blueprint == "LiquidFlask") Assert.AreEqual(5, Units(item));
        }

        [Test] public void PackHearthFuelRejectsWaterAndDisclosedButBrokenOrFoldedFires()
        {
            var h = Hearth();
            Assert.IsEmpty(PackOffers(Flask(5, "water")));
            var timber = Carry("SalvagedTimber");
            var oil = Carry("LampOil");
            h.GetPart<InstallablePart>().State = InstallablePart.Loose;
            Assert.IsEmpty(PackOffers(timber));
            Assert.IsEmpty(PackOffers(oil));
            h.GetPart<InstallablePart>().State = InstallablePart.Installed;
            h.ApplyEffect(new BrokenEffect());
            Assert.IsEmpty(PackOffers(timber));
            Assert.IsEmpty(PackOffers(oil));
        }

