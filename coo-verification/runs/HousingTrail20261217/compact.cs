        [TestCase("CampAwning", "CampBox")] [TestCase("CampAwning", "BaseChest")]
        [TestCase("CampBench", "CampBox")] [TestCase("CampBench", "BaseChest")]
        public void HousingTrailWorkBesideLoadedStorageInEitherOrder(string work, string storage)
        {
            RevealPanelSite();
            var kit = Standing(work, "east");
            var box = Standing(storage, "southeast");
            var goods = box.GetPart<ContainerPart>();
            var food = Factory.CreateEntity("LakePerch");
            Assert.True(goods.AddItem(food));
            goods.MaxItems = 1;
            Assert.True(Act(kit, World(kit).Single(a => a.Name == "TakeUpFixture").Command));
            var command = SetDownRows(kit).FirstOrDefault(a => a.Display == "set down east");
            Assert.NotNull(command, "I should not have to lift a loaded box to put this back.");
            Assert.True(Act(kit, command.Command));
            Assert.False(MovementSystem.TryMove(Actor, Zone, 1, 1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.False(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.True(Act(kit, HeldFixtureActions.MoveCommand(Zone, kit, AX - 1, AY)));
            Assert.True(Act(kit, HeldFixtureActions.MoveCommand(Zone, kit, AX + 1, AY)));
            Assert.AreSame(food, goods.Contents.Single());
        }

        [TestCase("dark")] [TestCase("reserved")] [TestCase("changed hands")]
        [TestCase("locked")] [TestCase("hot")] [TestCase("second obstacle")]
        [TestCase("blind approaches")] [TestCase("occupied")]
        public void HousingTrailWithdrawsAnOldOfferWhenTheWorkAreaChanges(string condition)
        {
            RevealPanelSite();
            var box = Standing("CampBox", "southeast");
            var kit = Carry("CampAwning");
            var row = SetDownRows(kit).FirstOrDefault(a => a.Display == "set down east");
            Assert.NotNull(row);
            switch (condition)
            {
                case "dark": Zone.GetEntityCell(box).IsVisible = false; break;
                case "reserved": box.AddPart(new LocalPorterReservationPart()); break;
                case "changed hands": box.GetPart<InstallationMarkerPart>().Origin = "Generated"; break;
                case "locked": box.GetPart<ContainerPart>().Locked = true; break;
                case "hot": box.GetPart<ThermalPart>().Temperature = 1000; break;
                case "second obstacle": Place("StoneWall", AX + 1, AY + 1); break;
                case "occupied": Place("Dagger", AX + 1, AY); break;
                case "blind approaches":
                    Zone.GetCell(AX, AY).IsVisible = Zone.GetCell(AX + 2, AY).IsVisible
                        = Zone.GetCell(AX + 1, AY - 1).IsVisible = false;
                    break;
            }
            Assert.False(Act(kit, row.Command));
            Assert.True(Pack.Contains(kit));
            Assert.AreSame(Zone.GetCell(AX + 1, AY + 1), Zone.GetEntityCell(box));
        }

        [TestCase("CampBox")] [TestCase("BaseChest")] [TestCase("CampHearth")] [TestCase("CampTrough")]
        public void HousingTrailDoesNotMakeAllKitsFitAroundABox(string other)
        {
            RevealPanelSite();
            Standing("CampBox", "southeast");
            Assert.False(SetDownRows(Carry(other)).Any(a => a.Display == "set down east"));
        }

