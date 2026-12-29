import sys
from pathlib import Path
p=Path(sys.argv[1]);s=p.read_text()
needle='        [TestCase("LiquidFlask", 1)]'
part='''        const string Drawing = "TrailHutPlan";

        Entity BuyDrawing(Entity e)
        {
            Start(e);
            Assert.AreEqual(1, Units(e, Drawing), "A provisioner needs a plan on the real shelf.");
            var plan = TradeSystem.GetTraderStock(e).Single(i => i.BlueprintName == Drawing);
            int price = TradeSystem.GetBuyPrice(plan, TradeSystem.GetTradePerformance(Actor), e);
            int before = TradeSystem.GetDrams(Actor);
            Assert.Greater(price, 0);
            Assert.True(TradeSystem.BuyFromTrader(Actor, e, plan));
            Assert.AreEqual(before - price, TradeSystem.GetDrams(Actor));
            Assert.AreSame(Actor, plan.GetPart<PhysicsPart>().InInventory);
            return plan;
        }

        string ReadPlan(Entity plan)
            => string.Join("\\n", ExamineDocumentBuilder.BuildInventory(plan, Actor).Sections.Select(x => x.Text));

        [Test] public void HousingPlanOneSheetForSaleAndNoFreeMaterials()
        {
            var e = Keeper();
            int count = Pack.Objects.Count;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var plan = BuyDrawing(e);
            Assert.AreEqual(ItemCategory.Documents, ItemCategory.GetCategory(plan));
            Assert.AreEqual(0, InventoryPart.GetItemWeight(plan));
            var text = ReadPlan(plan);
            StringAssert.Contains("4 by 4", text);
            StringAssert.Contains("north", text);
            StringAssert.Contains("east", text);
            StringAssert.Contains("back row", text);
            StringAssert.Contains("41 lb", text);
            StringAssert.Contains("wall panels", text);
            Assert.AreEqual(text, ReadPlan(plan));
            Assert.AreEqual(count + 1, Pack.Objects.Count);
            Assert.False(TradeSystem.BuyFromTrader(Actor, e, plan));
            Assert.AreEqual(0, Units(e, Drawing));
            MerchantStockService.Reconcile(e, Zone, 310);
            Assert.AreEqual(0, Units(e, Drawing));
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            Assert.AreEqual(1, Units(e, Drawing));
            Assert.AreNotSame(plan, e.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == Drawing));
        }

        [TestCase(0, 13)] [TestCase(1, 12)] [TestCase(10, 3)] [TestCase(11, 2)] [TestCase(12, 2)]
        public void HousingPlanCountOnlyRemainingPiecesWhenBringingFurniture(int panels, int pounds)
        {
            var e = Keeper();
            var plan = BuyDrawing(e);
            var box = Carry("CampBox");
            var fish = Factory.CreateEntity("LakePerch");
            Assert.True(box.GetPart<ContainerPart>().AddItem(fish));
            Carry("CampAwning");
            for (int n = 0; n < panels; n++) Carry("TimberWallPanel");
            var before = Pack.Objects.ToArray();
            Pack.MaxWeight = Pack.GetCarriedWeight() + pounds - 1;
            int tick = Clock.TickCount;
            string text = ReadPlan(plan);
            StringAssert.Contains($"Still needed  {pounds} lb", text);
            StringAssert.Contains("1 lb short", text);
            Assert.AreSame(fish, box.GetPart<ContainerPart>().Contents.Single());
            CollectionAssert.AreEqual(before, Pack.Objects);
            Assert.AreEqual(tick, Clock.TickCount);
            Pack.MaxWeight++;
            StringAssert.DoesNotContain("short", ReadPlan(plan));
        }

        [Test] public void HousingPlanShopPreviewCountsTheBuyerAndOnlyLooseParts()
        {
            var e = Keeper(); Start(e);
            var plan = e.GetPart<InventoryPart>().Objects.SingleOrDefault(i => i.BlueprintName == Drawing);
            Assert.NotNull(plan);
            Assert.True(e.GetPart<InventoryPart>().AddObject(Factory.CreateEntity("CampBox")));
            Carry("CampAwning");
            var door = Carry("HingedTimberDoor");
            door.AddPart(new LocalPorterReservationPart());
            string text = CavesOfOoo.Rendering.InventoryDecisionDetails.Trade(Actor, e, plan, true);
            StringAssert.Contains("Still needed  25 lb", text);
            StringAssert.Contains("Plan only", text);
            Assert.AreSame(e, plan.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void HousingPlanAlreadyCarryingAllPieces()
        {
            var plan = BuyDrawing(Keeper());
            for (int i = 0; i < 11; i++) Carry("TimberWallPanel");
            Carry("HingedTimberDoor"); Carry("CampBox"); Carry("CampAwning");
            StringAssert.Contains("All parts in your pack", ReadPlan(plan));
        }

        [TestCase("value")] [TestCase("weight")] [TestCase("payload")]
        public void HousingPlanRejectDamagedConsignment(string fault)
        {
            Assert.True(Factory.Blueprints.ContainsKey(Drawing));
            var e = Keeper(); var pack = e.GetPart<InventoryPart>(); var previous = pack.Objects.ToArray();
            Probe(Drawing, item =>
            {
                if (fault == "value") item.GetPart<CommercePart>().Value = 1;
                if (fault == "weight") item.GetPart<PhysicsPart>().Weight = 1;
                if (fault == "payload") item.RemovePart(item.Parts.Single(p => p.Name == "ShelterPlan"));
            });
            Assert.False(MerchantStockService.Reconcile(e, Zone, 10));
            CollectionAssert.AreEqual(previous, pack.Objects);
        }

'''
assert s.count(needle)==1
p.write_text(s.replace(needle,part+needle))
