        [TestCase("reserved")] [TestCase("locked")] [TestCase("handed over")] [TestCase("no approach")]
        public void HousingTrailRecheckAccessAtCommit(string change)
        {
            RevealPanelSite();
            var box = Standing("CampBox", "southeast");
            var stock = box.GetPart<ContainerPart>();
            var food = Factory.CreateEntity("LakePerch");
            Assert.True(stock.AddItem(food));
            var kit = Carry("CampAwning");
            var command = SetDownRow(kit, "east");
            int serial = kit.GetPart<PackableFixturePart>().PlacementSerial;
            bool observed = false;
            Actor.AddPart(new AfterFieldPlacement { OnPlaced = () =>
            {
                observed = Zone.GetEntityCell(kit) == Zone.GetCell(AX + 1, AY);
                switch (change)
                {
                    case "reserved": box.AddPart(new LocalPorterReservationPart()); break;
                    case "locked": stock.Locked = true; break;
                    case "handed over": box.GetPart<InstallationMarkerPart>().Origin = "Generated"; break;
                    case "no approach":
                        Zone.GetCell(AX, AY).IsVisible = Zone.GetCell(AX + 2, AY).IsVisible
                            = Zone.GetCell(AX + 1, AY - 1).IsVisible = false;
                        break;
                }
            } });
            Assert.False(Act(kit, command));
            Assert.True(observed);
            Assert.True(Pack.Contains(kit));
            Assert.IsNull(Zone.GetEntityCell(kit));
            Assert.AreEqual(serial, kit.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.AreSame(Zone.GetCell(AX + 1, AY + 1), Zone.GetEntityCell(box));
            Assert.AreSame(food, stock.Contents.Single());
        }

