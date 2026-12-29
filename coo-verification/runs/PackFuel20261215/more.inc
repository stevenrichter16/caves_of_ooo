        [TestCase("LiquidFlask")] [TestCase("TonicFlask")] [TestCase("WritingInkVial")]
        [TestCase("ClayFlask")] [TestCase("GreybladderCup")]
        public void PackHearthFuelMeasuresTheSameOilFromEachVessel(string blueprint)
        {
            var h = Hearth(28.25f);
            var input = Carry(blueprint);
            Vessel(input).LiquidId = "oil";
            Vessel(input).Volume = 3;
            var offer = PackOffers(input).Single();
            Assert.AreEqual(Rows(h).Single().Hint, offer.Hint);
            StringAssert.Contains("1 oil, +1 fuel", offer.Display);
            Assert.True(Act(input, offer.Command));
            Assert.AreEqual(2, Units(input));
            Assert.AreEqual(29.25f, Fuel(h).FuelMass);
            Assert.IsEmpty(PackOffers(input));
        }

        [TestCase("Campfire", false)] [TestCase("FieldCampfire", true)] [TestCase("SpreadCookingCoals", true)]
        public void PackHearthFuelOnlyOffersFiniteVisibleFire(string blueprint, bool finite)
        {
            var fire = Place(blueprint);
            Fuel(fire).FuelMass = 5;
            var timber = Carry("SalvagedTimber");
            Assert.AreEqual(finite, Actions(fire).Any(a => a.Command == "FeedCookingFire"));
            Assert.AreEqual(finite, PackOffers(timber).Any());
            if (!finite) return;
            var row = PackOffers(timber).Single();
            fire.GetPart<RenderPart>().Visible = false;
            Assert.IsEmpty(PackOffers(timber));
            Assert.False(Act(timber, row.Command));
            Assert.AreEqual(5, Fuel(fire).FuelMass);
            Assert.Contains(timber, Pack.Objects);
        }

        [TestCase("SalvagedTimber")] [TestCase("PitchpodResin")] [TestCase("LiquidFlask")]
        public void PackHearthFuelCannotRedirectToReplacementItem(string blueprint)
        {
            var h = Hearth();
            Entity Supply() => blueprint == "LiquidFlask" ? Flask(3, "oil") : Carry(blueprint);
            var original = Supply();
            var row = PackOffers(original).Single();
            Pack.RemoveObject(original);
            Assert.True(Zone.AddEntity(original, 10, 10));
            var replacement = Supply();
            Assert.False(Act(original, row.Command));
            Assert.False(Act(replacement, row.Command));
            Assert.AreEqual(4, Fuel(h).FuelMass);
            Assert.Contains(replacement, Pack.Objects);
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(original));
        }

