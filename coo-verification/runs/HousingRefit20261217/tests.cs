        [TestCase("north")] [TestCase("west")] [TestCase("full")] [TestCase("dark")]
        [TestCase("both foreign")] [TestCase("occupied")]
        public void HousingRefitCornerNamesOnlyAPanelYouCanTakeUp(string situation)
        {
            RevealPanelSite();
            var north = Standing("TimberWallPanel", "north");
            var west = Standing("TimberWallPanel", "west");
            var door = Standing("HingedTimberDoor", "northeast");
            Assert.True(Act(door, DoorPart.CloseCommand));
            var run = new HeldFixtureActions.PanelRun(Actor, Carry("TimberWallPanel"));
            var target = Zone.GetCell(AX - 1, AY - 1);
            for (int x = -2; x <= 2; x++)
                Zone.GetCell(AX + x, AY - 2).IsVisible = false;
            if (situation == "full") Pack.MaxWeight = Pack.GetCarriedWeight();
            if (situation == "dark") Zone.GetEntityCell(west).IsVisible = false;
            if (situation == "occupied") Place("StoneWall", target.X, target.Y);
            if (situation is "west" or "both foreign") north.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (situation == "both foreign") west.GetPart<InstallationMarkerPart>().Origin = "Generated";
            Assert.IsNull(run.Quote(target, out string why));
            if (situation is "north" or "west")
            {
                StringAssert.Contains(situation + " panel", why);
                StringAssert.Contains("corner first", why);
            }
            else StringAssert.DoesNotContain("panel", why);
            StringAssert.DoesNotContain("door", why);
            Assert.True(door.GetPart<DoorPart>().IsClosed);
            Assert.AreEqual(1, run.Left);
        }

        [TestCase("ready")] [TestCase("dark")] [TestCase("unknown")] [TestCase("handed over")]
        [TestCase("spiked")] [TestCase("braced")] [TestCase("locked")] [TestCase("busy")]
        [TestCase("absent")] [TestCase("off axis")] [TestCase("open")]
        public void HousingRefitOnlyOffersAnAdjacentUsableDoorBesideTheLastPanel(string state)
        {
            RevealPanelSite();
            var door = state == "absent" ? null : Standing("HingedTimberDoor", state == "off axis" ? "east" : "northeast");
            if (door != null && state != "open") Assert.True(Act(door, DoorPart.CloseCommand));
            var left = Standing("TimberWallPanel", "northwest");
            var target = Zone.GetCell(AX, AY - 1);
            for (int x = -10; x <= 10; x++)
                if (Math.Abs(x) >= 2 || x == 1 && state is "absent" or "off axis")
                    Place("StoneWall", AX + x, AY - 1);
            if (state is "spiked" or "braced")
            {
                var wedge = Carry(state == "spiked" ? "IronSpikeComponent" : "FieldHaftComponent");
                Assert.True(Act(wedge, Choice(wedge, "BraceDoor|")));
            }
            if (state == "locked") door.AddPart(new LockPart());
            if (state == "dark") Zone.GetEntityCell(door).IsVisible = false;
            if (state == "unknown") Zone.GetEntityCell(door).Explored = false;
            if (state == "handed over") door.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (state == "busy") Place("BaseChest", AX + 1, AY - 1);
            var run = new HeldFixtureActions.PanelRun(Actor, Carry("TimberWallPanel"));
            var quote = run.Quote(target, out string why);
            if (state == "open") { Assert.NotNull(quote); return; }
            Assert.IsNull(quote);
            if (state == "ready")
            {
                StringAssert.Contains("northeast door", why);
                Assert.True(door.GetPart<DoorPart>().IsClosed);
                Assert.True(Act(door, DoorPart.OpenCommand));
                Assert.NotNull(run.Quote(target, out _));
            }
            else StringAssert.DoesNotContain("door", why);
            Assert.AreSame(left, Zone.GetEntityCell(left).Occupants.Single(e => e == left));
            Assert.AreEqual(1, run.Left);
        }

