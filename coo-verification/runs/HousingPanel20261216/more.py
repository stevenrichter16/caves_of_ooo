import sys,pathlib
h=pathlib.Path(__file__).parent
test,pl,fx,pk,pp,obj,data,reader,effects,grey,art=[pathlib.Path(f) for f in (h/'owned').read_text().splitlines()]
s=pl.read_text().replace('CampKinds.Box or CampKinds.Bench or CampKinds.Awning','CampKinds.Box or CampKinds.Chest or CampKinds.Bench or CampKinds.Awning')
s=s.replace('if (other.HasPart<PackableFixturePart>() && IsHeld(other)','if (other.HasPart<PackableFixturePart>() && other.GetPart<InstallablePart>()?.IsLoose == false')
s=s.replace('''            foreach (var (dx,dy) in Cardinal)
            {
                var cell = zone.GetCell(target.X + dx, target.Y + dy);
                if (Open(cell)) neighbours.Add(cell);
            }
''','')
pl.write_text(s)
s=reader.read_text().replace('            if (!standing) return "Can be set down','''            if (def.Structure)
                return installable?.State == InstallablePart.Installed
                    ? "Standing wall. Blocks movement and sight. Pack up camp leaves it here."
                    : "Loose wall panel. Set it down to block movement and sight.";
            if (!standing) return "Can be set down''')
reader.write_text(s)
s=test.read_text()
i=s.index('        void RevealPanelSite()')
s=s[:i]+'''        [Test] public void HousingPanelFromOldTimberStopsARealTraceThenMovesIntact()
        {
            RevealPanelSite();
            var wood = Carry("SalvagedTimber");
            wood.GetPart<StackerPart>().StackCount = 3;
            wood.GetPart<PreparationRecipePart>().RecipeIds = "shape_haft";
            var recipe = Actions(wood).Single(a => a.Command == "PrepareRecipe|make_timber_wall");
            int weight = Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.True(Act(wood, recipe.Command));
            Assert.AreEqual(2, wood.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(weight, Pack.GetCarriedWeight());
            var wall = Pack.Objects.Single(e => e.BlueprintName == "TimberWallPanel");
            bool See() => AIHelpers.HasLineOfSight(Zone, AX, AY, AX + 3, AY);
            LineTraceResult Shot() => LineTargeting.TraceFirstImpact(Zone, Actor, AX, AY, 1, 0, 3);
            Assert.True(See());
            Assert.False(Shot().BlockedBySolid);
            Assert.True(Act(wall, SetDownRow(wall, "east")));
            Assert.False(See());
            Assert.True(Shot().BlockedBySolid);
            Assert.AreSame(Zone.GetCell(AX + 1, AY), Shot().ImpactCell);
            Assert.False(World(wall).Any(a => a.Name == "HandOverFixture"));
            var step = HeldFixtureActions.MoveCommand(Zone, wall, AX, AY - 1);
            Assert.True(Act(wall, step));
            Assert.True(See());
            Assert.False(Shot().BlockedBySolid);
            Assert.True(Zone.GetCell(AX, AY - 1).IsWall());
            Assert.True(Act(wall, World(wall).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.AreSame(wall, Pack.Objects.Single(e => e.BlueprintName == "TimberWallPanel"));
        }

        [TestCase("CampBox", false)] [TestCase("CampBox", true)]
        [TestCase("BaseChest", false)] [TestCase("BaseChest", true)]
        public void HousingPanelStorageOnEitherSideOfBuildOrder(string storage, bool wallFirst)
        {
            RevealPanelSite();
            if (wallFirst) Standing("TimberWallPanel", "north");
            Standing(storage, "northeast");
            if (!wallFirst) Standing("TimberWallPanel", "north");
            Assert.True(Zone.GetCell(AX, AY - 1).IsWall());
            Assert.AreEqual(1, PlacementCheck.CountInZone(Zone));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingPanelLastServiceSideStaysOpenAfterHandover(bool handOver)
        {
            RevealPanelSite();
            var box = Standing("CampBox", "east");
            if (handOver) Assert.True(Act(box, World(box).Single(a => a.Name == "HandOverFixture").Command));
            Place("StoneWall", AX + 1, AY - 1);
            Place("StoneWall", AX + 1, AY + 1);
            Place("StoneWall", AX + 2, AY);
            var wall = Carry("TimberWallPanel");
            var spec = PackableFixtureRegistry.Get(CampKinds.Wall).Spec;
            var result = PlacementCheck.Evaluate(manager, Zone, AX, AY, spec, wall);
            Assert.That(result.Reasons, Does.Contain(PlacementCheck.Passage));
            Assert.True(Pack.Contains(wall));
        }

        [TestCase("exit")] [TestCase("pickup")] [TestCase("hidden")]
        [TestCase("occupant")] [TestCase("crop")] [TestCase("full")]
        public void HousingPanelRechecksBeforeSpending(string obstruction)
        {
            RevealPanelSite();
            var wall = Carry("TimberWallPanel");
            var east = Zone.GetCell(AX + 1, AY);
            if (obstruction == "pickup") Standing("CampBox", "northeast");
            string command = SetDownRow(wall, "east");
            switch (obstruction)
            {
                case "exit":
                    for (int dy = -9; dy <= 9; dy++) if (dy != 0) Place("StoneWall", AX + 1, AY + dy);
                    break;
                case "pickup":
                    Held().Single().AddPart(new LocalPorterReservationPart());
                    break;
                case "hidden": east.IsVisible = false; break;
                case "occupant": Place("SalvagedTimber", AX + 1, AY); break;
                case "crop": Place("Grass", AX + 1, AY).AddPart(new CropPart()); break;
                case "full":
                    Assert.True(Act(wall, command));
                    Pack.MaxWeight = Pack.GetCarriedWeight();
                    Assert.False(Act(wall, World(wall).Single(a => a.Name == "TakeUpFixture").Command));
                    Assert.True(east.IsWall());
                    Assert.False(Pack.Contains(wall));
                    return;
            }
            Assert.False(Act(wall, command));
            Assert.True(Pack.Contains(wall));
            Assert.False(east.IsWall());
            Assert.False(wall.HasTag("Solid"));
        }

'''+s[i:]
test.write_text(s)
