from pathlib import Path
def add(name,place,part):
 f=Path('Assets/Tests/EditMode/Gameplay/World/'+name+'Tests.cs')
 s=f.read_text();idx=s.index(place);f.write_text(s[:idx]+part+s[idx:])
add('CampFireQol','        // ── feed to full','''        [TestCase(450, 1, 0.25f, "about 40 extra turns")]
        [TestCase(151, 20, 0.25f, "No extra flame time")]
        [TestCase(308.73346f, 20, 0.5f, "No extra flame time")]
        public void FireTimePreviewSeparatesAddedFuelFromThisFlame(float heat, float before, float burn, string expected)
        {
            var h = Hearth(before, heat);
            h.GetPart<FuelPart>().BurnRate = burn;
            Timber(3);
            StringAssert.Contains(expected, Row(h, "FeedCookingFire").Hint);
            Assert.AreEqual(before, Fuel(h));
            Assert.AreEqual(heat, h.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(3, Count("SalvagedTimber"));
            Assert.AreEqual(0, Clock.TickCount);
        }

        [TestCase("cold")] [TestCase("invalid")] [TestCase("capped")] [TestCase("indefinite")]
        public void FireTimePreviewDoesNotGuessAnUnknownOrUnlitHorizon(string state)
        {
            var h = Hearth(5, state == "cold" ? 25 : 450);
            Timber(1);
            if (state == "invalid") h.GetPart<FuelPart>().BurnRate = 0;
            if (state == "capped")
            {
                h.GetPart<FuelPart>().BurnRate = .00001f;
                h.GetPart<ThermalPart>().AmbientDecayRate = .00001f;
            }
            if (state == "indefinite")
            {
                Zone.RemoveEntity(h);
                h = Place("SpreadCookingCoals");
                h.GetPart<FuelPart>().FuelMass = 5;
                h.GetPart<ThermalPart>().AmbientDecayRate = 0;
            }
            var hint = Row(h, "FeedCookingFire").Hint;
            StringAssert.DoesNotContain("extra turn", hint);
            StringAssert.DoesNotContain("No extra flame time", hint);
        }

''')
add('LiquidHearthFuel','        [TestCase(4f, 1,','''        [Test] public void FireTimePreviewOnOilUsesOnlyTheUnitsBeingPoured()
        {
            var h = Hearth(1, 450);
            Flask(7, "oil");
            StringAssert.Contains("about 12 extra turns", Rows(h).Single().Hint);
            Assert.AreEqual(1f, Fuel(h).FuelMass);
        }

''')
add('CampBox','        [TestCase(5f, 15f, false)]','''        [Test] public void FireTimePreviewIncludesBoxedFuel()
        {
            var (h, _, _) = TimberAndHearth(20);
            h.GetPart<ThermalPart>().Temperature = 151;
            StringAssert.Contains("No extra flame time", StoredTimberRows().Single().Hint);
        }

''')
add('ReagentFuel','        [TestCase(1)] [TestCase(3)] public void ResinSpends','''        [TestCase("LampOil", 15)]
        [TestCase("PitchpodResin", 5)]
        [TestCase("DryKnotflaxChaff", 5)]
        [TestCase("DriedPeatBrick", 10)]
        [TestCase("BlastcapSpore", 0)]
        public void FireTimePreviewOfEachCombustibleRespectsItsOtherUses(string blueprint, int expected)
        {
            var h = Fire(1);
            h.GetPart<ThermalPart>().Temperature = 450;
            var item = Carry(blueprint);
            if (expected == 0)
            {
                Assert.IsEmpty(Rows(h));
                Assert.AreEqual(1f, h.GetPart<FuelPart>().FuelMass);
                Assert.Contains(item, Pack.Objects.ToList());
                return;
            }
            var row = Rows(h).Single();
            StringAssert.Contains("+" + expected + " fuel", row.Display);
            StringAssert.Contains("extra turn", row.Hint);
            Assert.True(Act(h, row.Command));
            Assert.AreEqual(1f + expected, h.GetPart<FuelPart>().FuelMass);
        }

        [Test] public void FireTimePreviewKeepsRecipePermissionSeparateFromContent()
        {
            var h = Fire(1);
            var item = Resin();
            item.AddPart(new MaterialProcessInputPart { ProcessIds = "unrelated" });
            var row = Rows(h).Single();
            item.AddPart(new LiquidVesselPart { LiquidId = "water", Volume = 1, Capacity = 3 });
            Assert.False(Act(h, row.Command));
            Assert.IsEmpty(Rows(h));
            Assert.AreEqual(3, Count("PitchpodResin"));
            Assert.AreEqual(1f, h.GetPart<FuelPart>().FuelMass);
        }

''')
