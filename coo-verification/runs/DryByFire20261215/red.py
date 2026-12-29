from pathlib import Path
def add(name,body):
 p=Path("Assets/Tests/EditMode/Gameplay/World/"+name+"Tests.cs");s=p.read_text();assert 'PackAir' not in s
 i=s.rindex('\n    }');p.write_text(s[:i]+'\n'+body+s[i:])
add('FairWeatherDrying',r'''
        InventoryAction[] PackAir() => InventorySystem.GetActions(actor, striker)
            .Where(row => row.Command.StartsWith("AirOutHere|", StringComparison.Ordinal)).ToArray();

        [Test]
        public void PackAirSharesTheShelfQuoteAndClearsTheLastTrace()
        {
            var world = Choices().Single();
            var row = PackAir().Single();
            Assert.That(row.Display, Does.Contain("drying shelf").And.Contain("50% to 25%"));
            Assert.AreEqual(world.Time, row.Time);
            Assert.IsNull(row.TargetCells, "C should keep only the original shelf action.");
            Assert.True(Act(striker, row.Command));
            Assert.AreSame(wet, striker.GetEffect<WetEffect>());
            Assert.AreEqual(.25f, wet.Moisture);
            Assert.False(Act(shelf, world.Command));
            Assert.False(Act(striker, row.Command));
            Assert.True(Act(striker, PackAir().Single().Command));
            Assert.IsNull(striker.GetEffect<WetEffect>());
            Assert.IsEmpty(PackAir());
        }

        [TestCase("hidden")]
        [TestCase("unseen")]
        [TestCase("rain")]
        [TestCase("changed")]
        [TestCase("soaked floor")]
        public void PackAirRequiresTheOriginalDisclosedDryShelfAndItem(string change)
        {
            var row = PackAir().Single();
            var cell = zone.GetEntityCell(shelf);
            if (change == "hidden") shelf.GetPart<RenderPart>().Visible = false;
            if (change == "unseen") cell.IsVisible = false;
            if (change == "soaked floor") zone.TileState.WriteCoating(cell.X, cell.Y, "water", ZoneTileState.Permanent);
            if (change == "rain") clock.AdvanceClock(Enumerable.Range(1, RegionalWeather.CycleWindows)
                .Select(n => n * RegionalWeather.WindowTicks)
                .First(t => RegionalWeather.Current(zone, t, RegionalWeather.PolicyVersion).Raining));
            if (change == "changed") wet.Moisture = .49f;
            float now = wet.Moisture;
            Assert.False(Act(striker, row.Command));
            Assert.AreEqual(now, wet.Moisture);
            if (change != "changed") Assert.IsEmpty(PackAir());
        }

        [Test]
        public void PackAirRollsBackOnlyItsOwnDrying()
        {
            var row = PackAir().Single();
            actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e => { if (e.ID == "AfterInventoryAction") wet.Moisture += .10f; }
            });
            Assert.False(Act(striker, row.Command));
            Assert.AreEqual(.60f, wet.Moisture, .0001f);
        }
''')
add('ShadeAwning',r'''
        InventoryAction[] PackAir(Entity item) => Actions(item)
            .Where(row => row.Command.StartsWith("AirOutHere|", StringComparison.Ordinal)).ToArray();

        [Test]
        public void PackAirKeepsBothWetItemsAndTheAwningMenuIndependent()
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var first = WetTorch(out var torch);
            var second = WetTorch(out var other);
            var world = DryingRows(awning);
            Assert.AreEqual(2, world.Length);
            var row = PackAir(torch).Single();
            var sibling = PackAir(other).Single();
            Assert.That(row.Display, Does.Contain("awning east").And.Contain("72% to 57%"));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(2, DryingRows(awning).Length);
            Assert.True(Act(torch, row.Command));
            Assert.AreEqual(.57f, first.Moisture, .0001f);
            Assert.AreEqual(.72f, second.Moisture, .0001f);
            Assert.True(Act(awning, world.Single(a => a.Command.Contains(Uri.EscapeDataString(other.ID))).Command));
            Assert.AreEqual(.57f, second.Moisture, .0001f);
            Assert.False(Act(other, sibling.Command));
            Assert.AreSame(Actor, other.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("moved")]
        [TestCase("hidden")]
        [TestCase("puddle")]
        public void PackAirChecksTheSelectedAwningEvenAfterTheAction(string change)
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var wet = WetTorch(out var torch);
            var row = PackAir(torch).Single();
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    if (change == "moved") awning.GetPart<PackableFixturePart>().PlacementSerial++;
                    if (change == "hidden") awning.GetPart<RenderPart>().Visible = false;
                    if (change == "puddle") wild.TileState.WriteCoating(AX, AY, "water", ZoneTileState.Permanent);
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.AreEqual(.72f, wet.Moisture, .0001f);
        }

        [Test]
        public void PackAirIsAbsentInFairWeatherAtAnAwning()
        {
            WaitForWeather(false);
            InstallAwning();
            WetTorch(out var torch);
            Assert.IsEmpty(PackAir(torch));
        }
''')
add('GantryGuestCloth',r'''
        [Test]
        public void PackAirNeedsTheRepairedGuestClothInAShower()
        {
            var pole = EnterPlace();
            SetShower(true);
            var (striker, wet) = DampStriker();
            InventoryAction[] PackAir() => Actions(striker)
                .Where(row => row.Command.StartsWith("AirOutHere|", StringComparison.Ordinal)).ToArray();
            Assert.IsEmpty(PackAir());
            Carry("Cloak");
            Carry("FieldHaftComponent");
            Assert.True(ChoosePole(pole, PoleMenu(pole).Single(row => !row.IsDisabled && row.Command == Mend)));
            var row = PackAir().Single();
            Assert.That(row.Display, Does.Contain("guest-cloth").And.Contain("48% to 33%"));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(striker, row.Command));
            Assert.AreEqual(.33f, wet.Moisture, .0001f);
        }
''')
