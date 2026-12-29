using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The scraper (Docs/MACHINE-INVENTED-USES.md 3u): one level-one reagent at once from a source's own shared stock, loudly. It is the settling tray's quick cousin and the way cold is carried out of the deep (the frost
    /// vents and ice sheets are underground, where a camp kit cannot be set). It spends only time and noise, shares the source's finite supply with every tray, and what it takes cannot be sold.
    /// </summary>
    public sealed class ScraperTests : FiftyWorldFixture
    {
        [SetUp] public void SetupScraper() { ProofingRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear(); Pack.MaxWeight = 1000; Actor.IntProperties.Remove(Noise.Property); }
        [TearDown] public void TearScraper() { ProofingRegistry.ResetForTests(); }

        Entity Source(string blueprint = "SteamVent", int x = 12, int y = 10)
        {
            var source = Place(blueprint, x, y);
            Reveal(Zone.GetEntityCell(source));
            source.GetPart<RenderPart>().Visible = true;
            return source;
        }

        static void Reveal(Cell cell) => cell.IsVisible = cell.Explored = true;
        InventoryAction[] Rows(Entity scraper) => Actions(scraper).Where(a => a.Name == "ScrapeSource").ToArray();
        int Got(string blueprint) => Pack.Objects.Where(o => o.BlueprintName == blueprint).Sum(o => o.GetPart<StackerPart>()?.StackCount ?? 1);
        SourceStockPart Stock(Entity source) => source.GetPart<SourceStockPart>();
        bool Heard() => Noise.Recent(Actor, 1);

        [TestCase("SteamVent", "VentScale")] [TestCase("AshBed", "VentScale")] [TestCase("FrostVent", "RimeFlake")] [TestCase("IceSheet", "RimeFlake")]
        [TestCase("BrinePool", "BrineCrust")] [TestCase("AcidPool", "AcidCrust")] [TestCase("MirePool", "AcidCrust")]
        public void EachSourceGivesItsElementsReagentAtOnce_AndItIsFreeUnsellableAndLoud(string blueprint, string reagent)
        {
            var source = Source(blueprint); var scraper = Carry("Scraper"); var rows = Rows(scraper); Assert.AreEqual(1, rows.Length, string.Join(" / ", Actions(scraper).Select(a => a.Display)));
            StringAssert.Contains("scrape", rows[0].Display); StringAssert.Contains(reagent == "VentScale" ? "vent scale" : reagent == "RimeFlake" ? "rime flake" : reagent == "BrineCrust" ? "brine crust" : "acid crust", rows[0].Display);
            StringAssert.Contains("rings", rows[0].Hint);
            Assert.True(Act(scraper, rows[0].Command), string.Join("|", MessageLog.GetRecent(3)));
            Assert.AreEqual(1, Got(reagent)); var made = Pack.Objects.First(o => o.BlueprintName == reagent); Assert.True(made.HasTag("NoTrade")); Assert.False(TradeSystem.CanBeTraded(made, Actor, Actor, "Sell"));
            Assert.AreEqual(Stock(source).Capacity - 1, Stock(source).Available, "one drawn from the source's stock"); Assert.True(Heard(), "the scrape rang through the stone");
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "furniture", Kind = "SourceScraped", Limit = 5 }).Records.Count); Assert.True(Pack.Objects.Contains(scraper), "the scraper itself is not spent");
        }

        [Test] public void NothingToScrapeHereMeansNoRow_AndThreeCellsOutIsOutOfReach_Counter()
        {
            var scraper = Carry("Scraper"); Assert.IsEmpty(Rows(scraper)); Source("SteamVent", 13, 10); Assert.IsEmpty(Rows(scraper), "three cells away is out of reach"); Source("SteamVent", 12, 10); Assert.AreEqual(1, Rows(scraper).Length);
        }

        [TestCase("SteamVent", "VentScale")] [TestCase("AshBed", "VentScale")]
        [TestCase("FrostVent", "RimeFlake")] [TestCase("IceSheet", "RimeFlake")]
        [TestCase("BrinePool", "BrineCrust")] [TestCase("AcidPool", "AcidCrust")] [TestCase("MirePool", "AcidCrust")]
        public void ScraperChoiceSpentNeighbourCannotHideAnIndependentDeposit(string blueprint, string reagent)
        {
            var spent = Source("SteamVent", 11, 10);
            var stock = SourceStockPart.For(Zone, spent, WorldClock.CurrentTick);
            stock.Available = 0;
            var available = Source(blueprint, 8, 10);
            var scraper = Carry("Scraper");

            var choices = Rows(scraper);
            Assert.AreEqual(2, choices.Length);
            var live = choices.Single(row => !row.IsDisabled);
            var blocked = choices.Single(row => row.IsDisabled);
            Assert.AreEqual("spent", blocked.DisabledCode);
            Assert.AreEqual('s', live.Key);
            Assert.AreEqual('\0', blocked.Key);
            StringAssert.Contains("2W", live.Display);
            StringAssert.Contains(Id(available), live.Command);
            Assert.IsNull(Stock(available));
            Assert.AreSame(spent, ProofingSources.Find(Zone, Zone.GetEntityCell(Actor), out _));
            Assert.IsEmpty(ScrapeRows(Menu(available, 8, 10)), "C is still adjacent only.");
            Assert.True(Act(scraper, live.Command));
            Assert.AreEqual(1, Got(reagent));
            Assert.AreEqual(0, stock.Available);
            Assert.AreEqual(Stock(available).Capacity - 1, Stock(available).Available);
            Assert.True(Heard());
        }

        [Test] public void ScraperChoiceTwoLiveSourcesPermitAnExplicitNonDefaultSelection()
        {
            var vent = Source("SteamVent", 11, 11);
            var ash = Source("AshBed", 11, 9);
            var scraper = Carry("Scraper");
            var choices = Rows(scraper);
            Assert.AreEqual(2, choices.Length);
            Assert.AreEqual(1, choices.Count(row => row.Key == 's'));
            var north = choices.Single(row => row.Display.Contains("NE"));
            var south = choices.Single(row => row.Display.Contains("SE"));
            StringAssert.Contains(Id(ash), north.Command);
            StringAssert.Contains(Id(vent), south.Command);
            Assert.True(Act(scraper, north.Command));
            Assert.AreEqual(1, Got("VentScale"));
            Assert.AreEqual(Stock(ash).Capacity - 1, Stock(ash).Available);
            Assert.IsNull(Stock(vent));
        }

        [TestCase("AcidPool", "MirePool")] [TestCase("AshBed", "SteamVent")]
        [TestCase("FrostVent", "IceSheet")] [TestCase("BrinePool", "BrinePool")]
        public void ScraperChoiceOneSharedSupplyUsesOnlyItsNearestVisibleFace(string anchorType, string faceType)
        {
            var hidden = Source(anchorType, 12, 8);
            Zone.GetEntityCell(hidden).IsVisible = false;
            var farther = Source(faceType, 12, 9);
            var face = Source(faceType, 11, 10);
            var scraper = Carry("Scraper");
            for (int read = 0; read < 2; ++read)
            {
                var row = Rows(scraper).Single();
                StringAssert.Contains("ScrapePack|" + Id(face) + "|", row.Command);
                StringAssert.Contains(face.GetDisplayName(), row.Display);
                if (anchorType != faceType) StringAssert.DoesNotContain(hidden.GetDisplayName(), row.Display);
                Assert.IsNull(Stock(hidden));
                Assert.IsNull(Stock(farther));
                Assert.IsNull(Stock(face));
            }
            Assert.True(Act(scraper, Rows(scraper).Single().Command));
            var shared = Stock(hidden);
            Assert.AreEqual(shared.Capacity - 1, shared.Available);
            Assert.IsNull(Stock(face));
            shared.Available = 0;
            Assert.True(Rows(scraper).Single().IsDisabled);
        }

        [Test] public void ScraperChoiceDepletedSelectionNeverSwitchesToTheOtherLiveDeposit()
        {
            var first = Source("BrinePool", 9, 10);
            var second = Source("BrinePool", 11, 10);
            var scraper = Carry("Scraper");
            var rows = Rows(scraper);
            Assert.AreEqual(2, rows.Length);
            Assert.AreNotEqual(rows[0].Display, rows[1].Display);
            var chosen = rows.Single(row => row.Command.StartsWith("ScrapePack|" + Id(second) + "|"));
            SourceStockPart.For(Zone, second, WorldClock.CurrentTick).Available = 0;
            Assert.False(Act(scraper, chosen.Command));
            Assert.False(Heard());
            Assert.IsNull(Stock(first));
            Assert.AreEqual(0, Got("BrineCrust"));
            SourceStockPart.For(Zone, first, WorldClock.CurrentTick).Available = 0;
            var spent = Rows(scraper);
            Assert.AreEqual(2, spent.Length);
            Assert.True(spent.All(row => row.IsDisabled && row.Key == '\0'));
        }

        [TestCase("fog")]
        [TestCase("unexplored")]
        [TestCase("hidden-render")]
        public void PackScrapeSkipsAnUndisclosedNearerSource(string concealment)
        {
            var hidden = Source("SteamVent", 11, 10);
            var visible = Source("FrostVent", 10, 12);
            var hiddenCell = Zone.GetEntityCell(hidden);
            if (concealment == "fog") hiddenCell.IsVisible = false;
            else if (concealment == "unexplored") hiddenCell.Explored = false;
            else hidden.GetPart<RenderPart>().Visible = false;
            var scraper = Carry("Scraper");

            var quote = Rows(scraper).Single();
            StringAssert.Contains(visible.GetDisplayName(), quote.Display);
            StringAssert.Contains(Id(visible), quote.Command);
            StringAssert.Contains(Zone.ZoneID, quote.Command);
            Assert.AreEqual(ActionTime.OneAction, quote.Time);
            Assert.IsNull(Stock(visible), "Looking at the quote creates no stock.");
            Assert.True(Act(scraper, quote.Command));
            Assert.True(Act(scraper, "ScrapeSource"), "The legacy command uses the same visibility rule.");

            Assert.AreEqual(2, Got("RimeFlake"));
            Assert.AreEqual(Stock(visible).Capacity - 2, Stock(visible).Available);
            Assert.AreEqual(0, Got("VentScale"));
            Assert.IsNull(Stock(hidden));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PackScrapeRefusesWhenTheOnlySourceIsFoggedOrBehindAWall(bool walled)
        {
            var source = Source();
            if (walled) Place("StoneWall", 11, 10);
            else Zone.GetEntityCell(source).IsVisible = false;
            var scraper = Carry("Scraper");

            Assert.IsEmpty(Rows(scraper));
            Assert.False(Act(scraper, "ScrapeSource"));
            Assert.IsNull(Stock(source));
            Assert.AreEqual(0, Got("VentScale"));
            Assert.False(Heard());
        }

        [TestCase("moved")]
        [TestCase("hidden")]
        [TestCase("removed")]
        [TestCase("blocked")]
        public void PackQuoteRefusesAChangedSourceWithoutUsingAnother(string change)
        {
            var source = Source();
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            var before = (stock.Available, stock.LastTick, stock.Capacity);
            var scraper = Carry("Scraper");
            var quote = Rows(scraper).Single();
            var other = Source("FrostVent", 10, 11);

            switch (change)
            {
                case "moved":
                    Assert.True(Zone.MoveEntity(source, 11, 9));
                    Reveal(Zone.GetEntityCell(source));
                    break;
                case "hidden":
                    Zone.GetEntityCell(source).IsVisible = false;
                    break;
                case "removed":
                    Assert.True(Zone.RemoveEntity(source));
                    break;
                case "blocked":
                    Place("StoneWall", 11, 10);
                    break;
            }

            Assert.False(Act(scraper, quote.Command));
            Assert.AreEqual(before, (stock.Available, stock.LastTick, stock.Capacity));
            Assert.IsNull(Stock(other));
            Assert.AreEqual(0, Got("VentScale"));
            Assert.AreEqual(0, Got("RimeFlake"));
            Assert.False(Heard());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LosingSightDuringScrapeRollsBackWithoutRinging(bool worldMenu)
        {
            var source = Source("SteamVent", 11, 10);
            var cell = Zone.GetEntityCell(source);
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            var before = (stock.Available, stock.LastTick, stock.Capacity);
            var scraper = Carry("Scraper");
            var existingGrain = Carry("VentScale");
            var quote = worldMenu ? ScrapeRows(Menu(source, cell.X, cell.Y)).Single() : Rows(scraper).Single();
            int health = Actor.GetStatValue("Hitpoints");
            bool sawProvisionalDebit = false;
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    sawProvisionalDebit = stock.Available == before.Available - 1 && Got("VentScale") == 2;
                    cell.IsVisible = false;
                    Actor.GetStat("Hitpoints").BaseValue--;
                }
            });

            Assert.False(worldMenu ? Choose(quote, source) : Act(scraper, quote.Command));
            Assert.True(sawProvisionalDebit, "Visibility changed after the provisional scrape.");
            Assert.False(cell.IsVisible);
            Assert.AreEqual(health - 1, Actor.GetStatValue("Hitpoints"), "Rollback preserves the independent injury.");
            Assert.AreSame(stock, Stock(source));
            Assert.AreEqual(before, (stock.Available, stock.LastTick, stock.Capacity));
            Assert.True(Pack.Objects.Contains(existingGrain));
            Assert.AreEqual(1, Got("VentScale"));
            Assert.False(Heard());
            Assert.IsEmpty(DiagQuery.Apply(new DiagQuery.Filter { Category = "furniture", Kind = "SourceScraped", Limit = 5 }).Records);
        }

        [Test] public void APoolYouPouredIsNotASourceForTheScraperEither_Counter()
        {
            var scraper = Carry("Scraper");
            var poured = Pool(8, "brine", 12, 10);
            Reveal(Zone.GetEntityCell(poured));
            Assert.IsEmpty(Rows(scraper));
        }

        [Test] public void ItMustBeCarriedAndAGroundScraperOffersNothing_Counter()
        {
            Source(); var lying = Factory.CreateEntity("Scraper"); Assert.True(Zone.AddEntity(lying, 11, 10)); Assert.IsEmpty(Rows(lying));
        }

        [Test] public void ASourceGivesAsMuchAsItsCapacityThenIsSpent_AndANewDayBringsOneBack()
        {
            var source = Source(); var scraper = Carry("Scraper"); int capacity = SourceStockPart.CapacityFor(Zone, source);
            for (int i = 0; i < capacity; i++) Assert.True(Act(scraper, Rows(scraper).Single().Command), "scrape " + i);
            var row = Rows(scraper).Single(); Assert.True(row.IsDisabled); Assert.AreEqual("spent", row.DisabledCode); StringAssert.Contains("a little more each day", row.DisabledReason);
            Assert.False(Act(scraper, "ScrapeSource"), "a refused scrape"); Assert.AreEqual(capacity, Got("VentScale"));
            Clock.AdvanceClock(WorldClock.DayLengthTicks + 1); Assert.False(Rows(scraper).Single().IsDisabled, "a day later there is one more"); Assert.True(Act(scraper, "ScrapeSource")); Assert.AreEqual(capacity + 1, Got("VentScale"));
        }

        [Test] public void AScrapeIsHeardAndARefusedOneIsNot()
        {
            var source = Source(); var scraper = Carry("Scraper"); var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick); stock.Available = 0; stock.LastTick = WorldClock.CurrentTick;
            Actor.IntProperties.Remove(Noise.Property); Assert.False(Act(scraper, "ScrapeSource")); Assert.False(Heard(), "nothing was struck, nothing rang");
            stock.Available = 1; Assert.True(Act(scraper, "ScrapeSource")); Assert.True(Heard());
        }

        [Test] public void AnInterruptedScrapeTakesNothingFromTheSourceGivesNothingAndMakesNoNoise()
        {
            var source = Source(); var scraper = Carry("Scraper"); var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick); int before = stock.Available; FailAfter();
            Assert.False(Act(scraper, "ScrapeSource")); Assert.AreEqual(before, stock.Available); Assert.AreEqual(0, Got("VentScale")); Assert.False(Heard());
        }

        void EnterWildSurface()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            string id = Enumerable.Range(0, WorldMap.Width * WorldMap.Height)
                .Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(zoneId => HeldPlaceZones.Classify(manager, zoneId) == HeldPlaceZoneClass.WildSurface);
            Zone.RemoveEntity(Actor);
            Zone = new Zone(id);
            for (int x = 8; x <= 17; x++)
                for (int y = 8; y <= 12; y++)
                    Place("Grass", x, y);
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { id, Zone } }, id, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
        }

        [Test] public void InterruptedTrayPickupBlocksASharedScrapeAndPreservesAnIndependentScrape()
        {
            EnterWildSurface();
            var shared = Source("SteamVent", 13, 10);
            var independent = Source("FrostVent", 15, 10);
            var sharedStock = SourceStockPart.For(Zone, shared, WorldClock.CurrentTick);
            var independentStock = SourceStockPart.For(Zone, independent, WorldClock.CurrentTick);
            var tray = Carry("CampSettlingTray");
            var setDown = Actions(tray).Single(row => row.Name == "SetDownFixture" && !row.IsDisabled && row.Display.StartsWith("set down east"));
            Assert.True(Act(tray, setDown.Command));
            var trayCell = Zone.GetEntityCell(tray);
            var collector = tray.GetPart<SettlingTrayPart>();
            Clock.AdvanceClock(WorldClock.DayLengthTicks * 3 / 5);
            int now = WorldClock.CurrentTick;
            Assert.AreEqual(1, collector.HeldNow(Zone, now));
            Assert.Greater(sharedStock.AvailableAt(now), 1);
            var originalStock = (sharedStock.Available, sharedStock.LastTick, sharedStock.Capacity);
            var originalTray = (collector.Held, collector.Progress, collector.LastTick, collector.Element);
            int remainingIndependent = independentStock.AvailableAt(now) - 1;

            var rival = Factory.CreateEntity("Player");
            Assert.True(Zone.AddEntity(rival, 14, 10));
            var rivalPack = rival.GetPart<InventoryPart>();
            rivalPack.MaxWeight = 400;
            var scraper = Factory.CreateEntity("Scraper");
            Assert.True(rivalPack.AddObject(scraper));
            InventoryAction Quote(Entity site) => ScrapeRows(WorldInteractionSystem.GatherCellActions(site, Zone.GetEntityCell(site), rival)).Single();
            var sharedRow = Quote(shared);
            var independentRow = Quote(independent);
            Assert.False(sharedRow.IsDisabled || independentRow.IsDisabled);
            Assert.AreSame(scraper, sharedRow.Via);
            Assert.AreSame(scraper, independentRow.Via);

            bool staged = false, sharedSucceeded = false, independentSucceeded = false;
            Actor.AddPart(new LateFixturePickupProbe
            {
                Fixture = tray,
                Observe = () =>
                {
                    staged = Zone.GetEntityCell(tray) == null && Pack.Objects.Contains(tray);
                    sharedSucceeded = InventorySystem.PerformAction(rival, scraper, sharedRow.Command, Zone);
                    independentSucceeded = InventorySystem.PerformAction(rival, scraper, independentRow.Command, Zone);
                }
            });
            string pickup = WorldInteractionSystem.GatherActions(tray, Actor).Single(row => row.Name == "TakeUpFixture").Command;

            Assert.False(Act(tray, pickup));
            Assert.True(staged);
            Assert.False(sharedSucceeded);
            Assert.True(independentSucceeded, "a different finite source is outside the pending tray receipt");
            Assert.AreSame(trayCell, Zone.GetEntityCell(tray));
            Assert.True(HeldFixtureActions.IsPlayerHeld(tray));
            Assert.False(Pack.Objects.Contains(tray));
            Assert.AreEqual(originalTray, (collector.Held, collector.Progress, collector.LastTick, collector.Element));
            Assert.AreSame(sharedStock, Stock(shared));
            Assert.AreEqual(originalStock, (sharedStock.Available, sharedStock.LastTick, sharedStock.Capacity));
            Assert.AreSame(independentStock, Stock(independent));
            Assert.AreEqual(remainingIndependent, independentStock.Available);
            Assert.AreEqual(1, rivalPack.Objects.Where(item => item.BlueprintName == "RimeFlake").Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1));
            Assert.False(rivalPack.Objects.Any(item => item.BlueprintName == "VentScale"));
        }

        [Test] public void AFullPackRefusesWithoutDrawingOnTheSource_Counter()
        {
            var source = Source(); var scraper = Carry("Scraper"); var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick); int before = stock.Available; Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.False(Act(scraper, "ScrapeSource")); Assert.AreEqual(before, stock.Available); Assert.AreEqual(0, Got("VentScale"));
        }

        [Test] public void AMultiCellPoolIsOneSourceWhereverYouStand_Counter()
        {
            var pool = new Entity[2, 2]; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) pool[i, j] = Source("BrinePool", 12 + i, 9 + j);
            var scraper = Carry("Scraper"); Assert.True(Act(scraper, "ScrapeSource")); var holders = pool.Cast<Entity>().Where(e => Stock(e) != null).ToList();
            Assert.AreEqual(1, holders.Count, "one stock for the whole pool"); Assert.AreSame(pool[0, 0], holders[0]);
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 18, 10)); Assert.IsEmpty(Rows(scraper), "fixture: out of reach from there");
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 14, 11)); Assert.True(Act(scraper, "ScrapeSource")); Assert.AreEqual(1, pool.Cast<Entity>().Count(e => Stock(e) != null), "from the far side it is still the same one stock");
            Assert.AreEqual(Stock(pool[0, 0]).Capacity - 2, Stock(pool[0, 0]).Available);
        }

        // ───────── the source's own interact (C) menu: the scrape row needs no trip through the pack ─────────

        /// <summary>What the player is shown when they press C and a direction: the menu of the cell's target, built the one way the input handler builds it.</summary>
        List<InventoryAction> Menu(Entity target, int x, int y) => WorldInteractionSystem.GatherCellActions(target, Zone.GetCell(x, y), Actor);
        InventoryAction[] ScrapeRows(IEnumerable<InventoryAction> rows) => rows.Where(a => a.Name == "ScrapeSource").ToArray();
        /// <summary>Choosing the row, exactly as the world menu runs it: the row's own tool does the work, else the menu's target.</summary>
        bool Choose(InventoryAction row, Entity target) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via ?? target, row.Command), Actor, Zone).Success;
        string Noun(string reagent) => reagent == "VentScale" ? "vent scale" : reagent == "RimeFlake" ? "rime flake" : reagent == "BrineCrust" ? "brine crust" : "acid crust";
        InventoryAction[] SkimRows(int x = 11, int y = 10)
        {
            Reveal(Zone.GetCell(x, y));
            return CellMenu(x, y).Where(row => row.Name == "SkimSource").ToArray();
        }

        InventoryAction[] ShaveRows(int x = 11, int y = 10) => CellMenu(x, y)
            .Where(row => row.Name == "ShaveRime").ToArray();

        [TestCase("MirePool", "AcidCrust", false)]
        [TestCase("AcidPool", "AcidCrust", true)]
        [TestCase("BrinePool", "BrineCrust", false)]
        [TestCase("IceSheet", "RimeFlake", true)]
        [TestCase("FrostVent", "RimeFlake", false)]
        public void WorkTheExactVisibleSourceUnderfoot(string blueprint, string reagent, bool equipped)
        {
            var source = Source(blueprint, 10, 10);
            var other = Source("SteamVent", 11, 10);
            var pool = source.GetPart<LiquidPoolPart>();
            var volume = pool?.Volume;
            var tool = Carry("Dagger");
            if (equipped) Assert.True(InventorySystem.Equip(Actor, tool));
            string work = pool == null ? "ShaveRime" : "SkimSource";
            var options = CellMenu(10, 10).Where(row => row.Name == work).ToList();
            Assert.AreEqual(1, options.Count, blueprint);
            var row = options.Single();
            Assert.AreSame(tool, row.Via);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.IsNull(Stock(source));
            Assert.True(ChooseRow(row, 10, 10));
            Assert.AreEqual(1, Got(reagent));
            Assert.AreEqual(Stock(source).Capacity - 1, Stock(source).Available);
            Assert.IsNull(Stock(other));
            Assert.AreEqual(volume, pool?.Volume);
            Assert.AreEqual(equipped, InventorySystem.IsEquipped(Actor, tool));
            Assert.True(Heard());
        }

        [TestCase("MirePool", "SkimSource")]
        [TestCase("IceSheet", "ShaveRime")]
        public void AHiddenOrMovedSourceUnderfootCannotBeWorked(string blueprint, string work)
        {
            var source = Source(blueprint, 10, 10);
            Carry("Dagger");
            var row = CellMenu(10, 10).Single(action => action.Name == work);
            var cell = Zone.GetCell(10, 10);
            cell.IsVisible = false;
            Assert.False(CellMenu(10, 10).Any(action => action.Name == work));
            Assert.False(ChooseRow(row, 10, 10));
            Reveal(cell);
            source.GetPart<RenderPart>().Visible = false;
            Assert.False(CellMenu(10, 10).Any(action => action.Name == work));
            Assert.False(ChooseRow(row, 10, 10));
            source.GetPart<RenderPart>().Visible = true;
            Reveal(Zone.GetCell(11, 10));
            Assert.True(Zone.MoveEntity(source, 11, 10));
            Assert.False(ChooseRow(row, 10, 10));
            Assert.IsNull(Stock(source));
            Assert.False(Heard());
        }

        [TestCase("FrostVent", "Dagger", false)]
        [TestCase("IceSheet", "ShortSword", true)]
        public void AFieldBladeTakesOneRimeFromTheSameFiniteStockAsAScraper(string blueprint, string tool, bool equipped)
        {
            var source = Source(blueprint, 11, 10);
            var blade = Carry(tool);
            if (equipped) Assert.True(InventorySystem.Equip(Actor, blade));
            var scraper = Carry("Scraper");
            var row = ShaveRows().Single();
            Assert.That(row.Via, Is.SameAs(blade));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(row.Hint, Does.Contain("makes noise"));
            Assert.That(Stock(source), Is.Null);
            Assert.That(ChooseRow(row, 11, 10), Is.True);
            var stock = Stock(source);
            Assert.That(stock.Available, Is.EqualTo(stock.Capacity - 1));
            Assert.That(Act(scraper, Rows(scraper).Single().Command), Is.True);
            Assert.That(Stock(source), Is.SameAs(stock));
            Assert.That(stock.Available, Is.EqualTo(stock.Capacity - 2));
            Assert.That(Got("RimeFlake"), Is.EqualTo(2));
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == "RimeFlake").HasTag("NoTrade"), Is.True);
            Assert.That(InventorySystem.IsEquipped(Actor, blade), Is.EqualTo(equipped));
            Assert.That(Heard(), Is.True);
        }

        [Test]
        public void RimeShavingRefusesHotTerrainTransientColdAndAColdSourceTwoStepsAway()
        {
            Carry("Dagger");
            var hot = Source("SteamVent", 11, 10);
            var far = Source("FrostVent", 10, 12);
            Reveal(Zone.GetCell(9, 10));
            Zone.TileState.AddCold(9, 10, 3);
            Assert.That(ShaveRows(11, 10), Is.Empty);
            Assert.That(ShaveRows(9, 10), Is.Empty);
            Assert.That(ShaveRows(10, 12), Is.Empty);
            Assert.That(Stock(far), Is.Null);
            Assert.That(Stock(hot), Is.Null);
            Assert.That(Got("RimeFlake"), Is.Zero);
        }

        [TestCase("FrostVent", true)]
        [TestCase("IceSheet", false)]
        public void VisibleNaturalColdReaderExplainsRimeWithoutInventingRadiatingCold(string blueprint, bool radiates)
        {
            var source = Source(blueprint, 11, 10);
            var cell = Zone.GetEntityCell(source);
            var part = source.GetPart<TileStateSourcePart>();
            var context = new DescribeContext { Owner = source, Zone = Zone, Cell = cell, Viewer = Actor };
            var line = part.DescribeState(context);
            Assert.That(line, Does.Contain("sound blade can shave a rime flake"));
            Assert.That(line.Contains("freezes beneath you"), Is.EqualTo(radiates));
            cell.IsVisible = false;
            Assert.That(part.DescribeState(context) ?? "", Does.Not.Contain("shave"));
            Assert.That(Stock(source), Is.Null);
        }

        [Test]
        public void BrokenBladeOrInterruptedRimeShavingLeavesTheOriginalStockAndStack()
        {
            var source = Source("FrostVent", 11, 10);
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            var before = (stock.Available, stock.LastTick);
            var blade = Carry("Dagger");
            var flake = Carry("RimeFlake");
            var quoted = ShaveRows().Single();
            Assert.True(blade.ApplyEffect(new BrokenEffect()));
            Assert.False(ChooseRow(quoted, 11, 10));
            Assert.That(ShaveRows(), Is.Empty);
            Carry("ShortSword");
            var alternate = ShaveRows().Single();
            FailAfter();
            Assert.False(ChooseRow(alternate, 11, 10));
            Assert.That(Stock(source), Is.SameAs(stock));
            Assert.That((stock.Available, stock.LastTick), Is.EqualTo(before));
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == "RimeFlake"), Is.SameAs(flake));
            Assert.That(Got("RimeFlake"), Is.EqualTo(1));
            Assert.That(Heard(), Is.False);
        }

        [Test]
        public void LastFlakeTakenWithAScraperInvalidatesTheBladeQuote()
        {
            var source = Source("FrostVent", 11, 10);
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            stock.Available = 1;
            Carry("Dagger");
            var quoted = ShaveRows().Single();
            var scraper = Carry("Scraper");
            Assert.True(Act(scraper, Rows(scraper).Single().Command));
            Assert.That(ShaveRows().Single().IsDisabled, Is.True);
            Assert.False(ChooseRow(quoted, 11, 10));
            Assert.That(stock.Available, Is.Zero);
            Assert.That(Got("RimeFlake"), Is.EqualTo(1));
        }

        [TestCase("BrinePool", "BrineCrust", "Dagger", false)]
        [TestCase("AcidPool", "AcidCrust", "ShortSword", true)]
        [TestCase("MirePool", "AcidCrust", "Dagger", true)]
        public void FieldSkimUsesTheSelectedPoolAndExactCuttingEdge(string blueprint, string reagent, string tool, bool equipped)
        {
            var nearer = Source("SteamVent", 10, 10);
            var source = Source(blueprint, 11, 10);
            var edge = Carry(tool);
            if (equipped) Assert.True(InventorySystem.Equip(Actor, edge));
            var pool = source.GetPart<LiquidPoolPart>();
            int volume = pool.Volume;
            Assert.That(volume, Is.Positive);

            var row = SkimRows().Single();
            Assert.False(row.IsDisabled);
            Assert.That(row.Via, Is.SameAs(edge));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            StringAssert.StartsWith("SkimSource|", row.Command);
            StringAssert.Contains(Noun(reagent), row.Display);
            Assert.False(Actions(edge).Any(action => action.Name == "SkimSource"));
            Assert.IsNull(Stock(source), "Looking at the menu does not create stock.");

            Assert.True(ChooseRow(row, 11, 10), string.Join(" | ", MessageLog.GetRecent(3)));
            Assert.That(Got(reagent), Is.EqualTo(1));
            Assert.True(Pack.Objects.Single(item => item.BlueprintName == reagent).HasTag("NoTrade"));
            Assert.That(Got("VentScale"), Is.Zero);
            Assert.That(Stock(source).Available, Is.EqualTo(Stock(source).Capacity - 1));
            Assert.That(pool.Volume, Is.EqualTo(volume));
            Assert.IsNull(Stock(nearer));
            Assert.That(InventorySystem.IsEquipped(Actor, edge), Is.EqualTo(equipped));
            Assert.That(Pack.Objects.Contains(edge), Is.EqualTo(!equipped));
        }

        [Test]
        public void FieldSkimSharesThePoolStockWithTheScraperAndTray()
        {
            EnterWildSurface();
            var source = Source("BrinePool", 13, 10);
            var pool = source.GetPart<LiquidPoolPart>();
            int volume = pool.Volume;
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            stock.Available = 3;
            var tray = Carry("CampSettlingTray");
            var setDown = Actions(tray).Single(row => row.Name == "SetDownFixture" && !row.IsDisabled && row.Display.StartsWith("set down east"));
            Assert.True(Act(tray, setDown.Command));
            Carry("Dagger");
            var scraper = Carry("Scraper");

            Assert.True(Zone.MoveEntity(Actor, 12, 10));
            Assert.True(ChooseRow(SkimRows(13, 10).Single(), 13, 10));
            Assert.That(stock.Available, Is.EqualTo(2));
            Assert.True(Act(scraper, Rows(scraper).Single().Command));
            Assert.That(stock.Available, Is.EqualTo(1));
            var quotedSkim = SkimRows(13, 10).Single();
            var quotedPack = Rows(scraper).Single();
            Assert.False(quotedSkim.IsDisabled || quotedPack.IsDisabled);

            Clock.AdvanceClock(SettlingTrayPart.CatchTicks + 1);
            var gather = WorldInteractionSystem.GatherActions(tray, Actor).Single(row => row.Name == "GatherTray");
            Assert.False(gather.IsDisabled);
            Assert.True(Choose(gather, tray));
            Assert.That(Got("BrineCrust"), Is.EqualTo(3));
            Assert.That(Stock(source), Is.SameAs(stock));
            Assert.That(stock.Available, Is.Zero);
            Assert.That(pool.Volume, Is.EqualTo(volume));
            AssertSharedCatchRefusal(source, "BrineCrust", stock,
                (quotedSkim, SkimRows(13, 10).Single(), source),
                (quotedPack, Rows(scraper).Single(), scraper));
        }

        [Test]
        public void FieldSkimRefusesThermalSourcesPouredPoolsDryPoolsAndPoolsTwoStepsAway()
        {
            var edge = Carry("Dagger");
            var dry = Source("BrinePool", 10, 9);
            dry.GetPart<LiquidPoolPart>().Volume = 0;
            var excluded = new[] { Source("SteamVent", 11, 10), Source("FrostVent", 10, 11), Pool(8, "brine", 9, 10), dry, Source("AcidPool", 12, 10) };
            foreach (var source in excluded)
            {
                var cell = Zone.GetEntityCell(source);
                Assert.That(SkimRows(cell.X, cell.Y), Is.Empty, source.BlueprintName);
                Assert.False(Act(edge, "SkimSource|" + Id(source)), source.BlueprintName);
                Assert.IsNull(Stock(source));
            }
            Assert.That(SkimRows(9, 9), Is.Empty);
            Source("MirePool", 9, 9);
            Assert.False(SkimRows(9, 9).Single().IsDisabled);
        }

        [Test]
        public void AFieldSkimQuoteCannotSwitchEdgesOrSkimFromAStaleCell()
        {
            var source = Source("BrinePool", 11, 10);
            Carry("Hatchet");
            Assert.That(SkimRows(), Is.Empty, "A wood-stock tool does not provide the flexible-stock edge.");
            var edge = Carry("Dagger");
            var row = SkimRows().Single();
            var stack = edge.GetPart<StackerPart>();
            stack.StackCount = 2;
            Assert.That(SkimRows(), Is.Empty);
            Assert.False(ChooseRow(row, 11, 10));
            stack.StackCount = 1;

            Assert.True(edge.ApplyEffect(new BrokenEffect()));
            var other = Carry("ShortSword");
            var usableRow = SkimRows().Single();
            Assert.That(usableRow.Via, Is.SameAs(other));
            Assert.False(ChooseRow(row, 11, 10), "The other edge does not take over the original choice.");

            Assert.True(Zone.MoveEntity(source, 11, 9));
            Assert.That(SkimRows(11, 9), Has.Length.EqualTo(1));
            Assert.False(ChooseRow(usableRow, 11, 10), "The same pool moving within reach also invalidates the old choice.");
            Assert.True(Zone.RemoveEntity(source));
            var replacement = Source("BrinePool", 11, 10);
            Assert.False(ChooseRow(usableRow, 11, 10), "A new pool does not take over the original choice.");
            Assert.IsNull(Stock(source));
            Assert.IsNull(Stock(replacement));
            Assert.That(Got("BrineCrust"), Is.Zero);
        }

        [Test]
        public void InterruptedFieldSkimRestoresTheStockAndExistingReagentStack()
        {
            var source = Source("BrinePool", 11, 10);
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            var before = (stock.Available, stock.LastTick, stock.Capacity);
            var pool = source.GetPart<LiquidPoolPart>();
            int volume = pool.Volume;
            var edge = Carry("Dagger");
            var crust = Carry("BrineCrust");
            var row = SkimRows().Single();
            FailAfter();

            Assert.False(ChooseRow(row, 11, 10));
            Assert.That(Stock(source), Is.SameAs(stock));
            Assert.That((stock.Available, stock.LastTick, stock.Capacity), Is.EqualTo(before));
            Assert.That(pool.Volume, Is.EqualTo(volume));
            Assert.That(Got("BrineCrust"), Is.EqualTo(1));
            Assert.True(Pack.Objects.Contains(crust));
            Assert.True(Pack.Objects.Contains(edge));
            Assert.False(Heard());
        }

        [TestCase("SteamVent", "VentScale")] [TestCase("AshBed", "VentScale")] [TestCase("FrostVent", "RimeFlake")] [TestCase("IceSheet", "RimeFlake")]
        [TestCase("BrinePool", "BrineCrust")] [TestCase("AcidPool", "AcidCrust")] [TestCase("MirePool", "AcidCrust")]
        public void TheSourcesOwnMenuOffersToScrapeWithTheScraperYouCarry_SoThePackIsNeverOpened(string blueprint, string reagent)
        {
            var source = Source(blueprint, 11, 10); var scraper = Carry("Scraper"); var rows = ScrapeRows(Menu(source, 11, 10));
            Assert.AreEqual(1, rows.Length, string.Join(" / ", Menu(source, 11, 10).Select(a => a.Display))); var row = rows[0];
            StringAssert.Contains("scrape", row.Display); StringAssert.Contains(Noun(reagent), row.Display); StringAssert.Contains(source.GetDisplayName(), row.Display);
            Assert.AreSame(scraper, row.Via, "the carried scraper does it: nothing is picked from the pack"); Assert.AreEqual(ActionTime.OneAction, row.Time, "it costs one action, like the pack row"); Assert.False(row.IsDisabled);
            StringAssert.Contains("rings", row.Hint, "the row says it is loud before you choose it");
            Assert.True(Choose(row, source), string.Join("|", MessageLog.GetRecent(3)));
            Assert.AreEqual(1, Got(reagent)); Assert.True(Pack.Objects.First(o => o.BlueprintName == reagent).HasTag("NoTrade"));
            Assert.AreEqual(Stock(source).Capacity - 1, Stock(source).Available); Assert.True(Heard(), "it rings just as the pack row's does"); Assert.True(Pack.Objects.Contains(scraper), "the scraper is not spent");
            var record = DiagQuery.Apply(new DiagQuery.Filter { Category = "furniture", Kind = "SourceScraped", Limit = 5 }).Records; Assert.AreEqual(1, record.Count);
        }

        [Test] public void NoScraperNoRow_AndNoRowForASourceTwoCellsOff_OrANonSource_Counter()
        {
            var vent = Source("SteamVent", 11, 10); Assert.IsEmpty(ScrapeRows(Menu(vent, 11, 10)), "nothing carried");
            var onGround = Factory.CreateEntity("Scraper"); Assert.True(Zone.AddEntity(onGround, 9, 10)); Assert.IsEmpty(ScrapeRows(Menu(vent, 11, 10)), "a scraper lying on the ground does nothing");
            Carry("Scraper"); Assert.AreEqual(1, ScrapeRows(Menu(vent, 11, 10)).Length, "carried, beside the vent: the row");
            var far = Source("SteamVent", 12, 10); Assert.IsEmpty(ScrapeRows(Menu(far, 12, 10)), "a vent two cells off is not beside you; the look cursor can point there but the row does not follow");
            var chest = Place("Chest", 10, 11); Reveal(Zone.GetEntityCell(chest)); Assert.IsEmpty(ScrapeRows(Menu(chest, 10, 11)), "an ordinary object offers nothing to scrape");
            Reveal(Zone.GetCell(9, 9));
            Assert.IsEmpty(ScrapeRows(Menu(null, 9, 9)), "an empty cell");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheSourcesOwnMenuAndOldSelectionRequireVisibility(bool hideRender)
        {
            var source = Source("SteamVent", 11, 10);
            var other = Source("FrostVent", 10, 11);
            var cell = Zone.GetEntityCell(source);
            var scraper = Carry("Scraper");
            var oldQuote = ScrapeRows(Menu(source, cell.X, cell.Y)).Single();
            if (hideRender) source.GetPart<RenderPart>().Visible = false;
            else cell.IsVisible = false;

            Assert.IsEmpty(ScrapeRows(Menu(source, cell.X, cell.Y)));
            Assert.False(Choose(oldQuote, source));
            Assert.IsNull(Stock(source));
            Assert.IsNull(Stock(other));
            Assert.AreEqual(0, Got("VentScale"));
            Assert.AreEqual(0, Got("RimeFlake"));
            Assert.False(Heard());

            source.GetPart<RenderPart>().Visible = cell.IsVisible = true;
            var visibleQuote = ScrapeRows(Menu(source, cell.X, cell.Y)).Single();
            Assert.AreSame(scraper, visibleQuote.Via);
            Assert.True(Choose(visibleQuote, source));
            Assert.AreEqual(Stock(source).Capacity - 1, Stock(source).Available);
            Assert.AreEqual(1, Got("VentScale"));
            Assert.IsNull(Stock(other));
            Assert.True(Heard());
        }

        [Test] public void ThePoolYouPouredOffersNothing_Counter()
        {
            Carry("Scraper");
            var poured = Pool(8, "brine", 11, 10);
            Reveal(Zone.GetEntityCell(poured));
            Assert.IsEmpty(ScrapeRows(Menu(poured, 11, 10)), "a flask-made pool is not a source");
        }

        [Test] public void TheRowIsForTheCellYouOpened_NotForWhicheverSourceIsNearest_Counter()
        {
            var steam = Source("SteamVent", 11, 10); var frost = Source("FrostVent", 10, 11); var scraper = Carry("Scraper");
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 10, 10)); var nearest = ProofingSources.Find(Zone, Zone.GetEntityCell(Actor), out _);
            var chosen = nearest == steam ? frost : steam; var cell = Zone.GetEntityCell(chosen); var rows = ScrapeRows(Menu(chosen, cell.X, cell.Y)); Assert.AreEqual(1, rows.Length);
            Assert.True(Choose(rows[0], chosen)); Assert.AreEqual(chosen == steam ? "VentScale" : "RimeFlake", Pack.Objects.Single(o => o.BlueprintName == "VentScale" || o.BlueprintName == "RimeFlake").BlueprintName, "the reagent of the vent you chose");
            Assert.AreEqual(1, Stock(chosen).Capacity - Stock(chosen).Available, "drawn from the chosen vent"); Assert.IsNull(Stock(nearest), "the nearer one was never touched");
        }

        [Test] public void ALootItemLyingOnTheSourceDoesNotHideTheRow()
        {
            var vent = Source("SteamVent", 11, 10); var item = Place("Scraper", 11, 10); Carry("Scraper");
            Assert.AreEqual(1, ScrapeRows(Menu(item, 11, 10)).Length, "the menu of the item on the vent still offers to scrape the vent"); Assert.AreEqual(1, ScrapeRows(Menu(vent, 11, 10)).Length);
        }

        [Test] public void AMultiCellPoolIsOneStockWhicheverCellYouOpen()
        {
            var pool = new Entity[2, 2]; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) pool[i, j] = Source("BrinePool", 11 + i, 9 + j); var scraper = Carry("Scraper");
            var near = ScrapeRows(Menu(pool[0, 1], 11, 10)); Assert.AreEqual(1, near.Length); Assert.IsEmpty(ScrapeRows(Menu(pool[1, 1], 12, 10)), "two cells from you");
            Assert.True(Choose(near[0], pool[0, 1])); var holders = pool.Cast<Entity>().Where(e => Stock(e) != null).ToList(); Assert.AreEqual(1, holders.Count); Assert.AreSame(pool[0, 0], holders[0], "the shared stock lives on the pool's anchor cell");
            var other = ScrapeRows(Menu(pool[0, 0], 11, 9)); Assert.True(Choose(other[0], pool[0, 0])); Assert.AreEqual(Stock(pool[0, 0]).Capacity - 2, Stock(pool[0, 0]).Available);
        }

        [Test] public void ASpentSourceListsADisabledRow_AndAnotherDayBringsTheRowBack()
        {
            var source = Source("SteamVent", 11, 10); var scraper = Carry("Scraper"); int capacity = SourceStockPart.CapacityFor(Zone, source);
            for (int i = 0; i < capacity; i++) { var row = ScrapeRows(Menu(source, 11, 10)).Single(); Assert.False(row.IsDisabled, "scrape " + i); Assert.True(Choose(row, source)); }
            var spent = ScrapeRows(Menu(source, 11, 10)).Single(); Assert.True(spent.IsDisabled); Assert.AreEqual("spent", spent.DisabledCode); StringAssert.Contains("a little more each day", spent.DisabledReason); Assert.AreEqual(capacity, Got("VentScale"));
            Clock.AdvanceClock(WorldClock.DayLengthTicks + 1); var back = ScrapeRows(Menu(source, 11, 10)).Single(); Assert.False(back.IsDisabled); Assert.True(Choose(back, source)); Assert.AreEqual(capacity + 1, Got("VentScale"));
        }

        [TestCase("SteamVent", "VentScale", null, false)]
        [TestCase("AshBed", "VentScale", null, false)]
        [TestCase("FrostVent", "RimeFlake", null, false)]
        [TestCase("IceSheet", "RimeFlake", null, false)]
        [TestCase("BrinePool", "BrineCrust", "Dagger", false)]
        [TestCase("AcidPool", "AcidCrust", "ShortSword", true)]
        [TestCase("MirePool", "AcidCrust", "Dagger", true)]
        public void SpentSourceUsesTheSameRefusalForFreshAndStaleToolChoices(string blueprint, string reagent,
            string bladeBlueprint, bool equipped)
        {
            var source = Source(blueprint, 11, 10);
            var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick);
            stock.Available = 1;
            var scraper = Carry("Scraper");
            var blade = bladeBlueprint == null ? null : Carry(bladeBlueprint);
            if (equipped) Assert.True(InventorySystem.Equip(Actor, blade));
            InventoryAction FromPack() => Rows(scraper).Single();
            InventoryAction FromCell() => ScrapeRows(Menu(source, 11, 10)).Single();
            InventoryAction Skim() => SkimRows().Single();
            var packQuote = FromPack();
            var cellQuote = FromCell();
            var skimQuote = blade == null ? null : Skim();
            Assert.False(packQuote.IsDisabled || cellQuote.IsDisabled || skimQuote?.IsDisabled == true);

            Assert.True(Choose(skimQuote ?? cellQuote, source));
            Assert.Zero(stock.Available);
            Assert.AreEqual(1, Got(reagent));
            var choices = new List<(InventoryAction quoted, InventoryAction fresh, Entity target)> {
                (packQuote, FromPack(), scraper), (cellQuote, FromCell(), source)
            };
            if (skimQuote != null) choices.Add((skimQuote, Skim(), source));

            AssertSharedCatchRefusal(source, reagent, stock, choices.ToArray());
            Clock.AdvanceClock(SourceStockPart.RegenTicks);
            Assert.False(FromPack().IsDisabled || FromCell().IsDisabled);
            if (blade != null) Assert.False(Skim().IsDisabled);
        }

        void AssertSharedCatchRefusal(Entity source, string reagent, SourceStockPart stock,
            params (InventoryAction quoted, InventoryAction fresh, Entity target)[] choices)
        {
            string expected = "The shared catch at the " + source.GetDisplayName() + " is spent for now. It gives a little more each day.";
            var beforeStock = (stock.Available, stock.LastTick, stock.Capacity);
            int amount = Got(reagent), tick = Clock.TickCount;
            int? volume = source.GetPart<LiquidPoolPart>()?.Volume;
            var pack = Pack.Objects.ToArray();
            var refusals = new List<string[]>();
            Actor.IntProperties.Remove(Noise.Property);
            foreach (var (quoted, _, target) in choices)
            {
                MessageLog.Clear();
                Assert.False(Choose(quoted, target));
                refusals.Add(MessageLog.GetRecent(4).ToArray());
            }

            Assert.AreSame(stock, Stock(source));
            Assert.AreEqual(beforeStock, (stock.Available, stock.LastTick, stock.Capacity));
            Assert.AreEqual(amount, Got(reagent));
            Assert.AreEqual(volume, source.GetPart<LiquidPoolPart>()?.Volume);
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.False(Heard());
            CollectionAssert.AreEqual(pack, Pack.Objects);
            foreach (var (_, fresh, _) in choices)
            {
                Assert.True(fresh.IsDisabled);
                Assert.AreEqual("spent", fresh.DisabledCode);
                Assert.AreEqual(expected, fresh.DisabledReason);
            }
            foreach (var messages in refusals) CollectionAssert.Contains(messages, expected);
        }

        [Test] public void ARowGoneStaleIsRefusedAndChangesNothing_TheSourceWalkedFromOrRemoved()
        {
            var source = Source("SteamVent", 11, 10); var scraper = Carry("Scraper"); var stock = SourceStockPart.For(Zone, source, WorldClock.CurrentTick); int before = stock.Available;
            var row = ScrapeRows(Menu(source, 11, 10)).Single(); Actor.IntProperties.Remove(Noise.Property);
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 18, 10)); Assert.False(Choose(row, source), "you have walked away since the menu was drawn"); Assert.AreEqual(before, stock.Available); Assert.AreEqual(0, Got("VentScale")); Assert.False(Heard());
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 10, 10)); Zone.RemoveEntity(source); Assert.False(Choose(row, source), "the source is gone"); Assert.AreEqual(0, Got("VentScale")); Assert.False(Heard());
        }

        [Test]
        public void AnExactWorldQuoteRefusesWhenTheSourceMovesWithinReach()
        {
            var source = Source("SteamVent", 11, 10);
            var scraper = Carry("Scraper");
            var oldQuote = ScrapeRows(Menu(source, 11, 10)).Single();
            Assert.True(Zone.MoveEntity(source, 11, 9));
            Reveal(Zone.GetEntityCell(source));
            var replacement = Source("FrostVent", 11, 10);

            Assert.False(Choose(oldQuote, source));
            Assert.IsNull(Stock(source));
            Assert.IsNull(Stock(replacement));
            Assert.AreEqual(0, Got("VentScale"));
            Assert.AreEqual(0, Got("RimeFlake"));
            Assert.False(Heard());

            var newQuote = ScrapeRows(Menu(source, 11, 9)).Single();
            Assert.True(Choose(newQuote, source));
            Assert.AreEqual(1, Got("VentScale"));
            Assert.AreEqual(Stock(source).Capacity - 1, Stock(source).Available);
            Assert.IsNull(Stock(replacement));

            Assert.True(Act(scraper, "ScrapeSource|" + Id(replacement)), "A legacy ID command still uses its visible adjacent source.");
            Assert.AreEqual(1, Got("RimeFlake"));
            Assert.AreEqual(Stock(replacement).Capacity - 1, Stock(replacement).Available);
        }

        [Test] public void ACommandNamingSomethingThatIsNotASourceOrIsMalformedIsRefused_Counter()
        {
            Source("SteamVent", 11, 10); var scraper = Carry("Scraper"); var chest = Place("Chest", 10, 11); var stock0 = Zone.GetReadOnlyEntities().Count(e => e.GetPart<SourceStockPart>() != null);
            foreach (string command in new[] { "ScrapeSource|" + System.Uri.EscapeDataString(chest.ID), "ScrapeSource|" + System.Uri.EscapeDataString(Actor.ID), "ScrapeSource|", "ScrapeSource|%zz", "ScrapeSource|no-such-id", "ScrapeSource|" + System.Uri.EscapeDataString(scraper.ID) })
            {
                int before = Diag.Snapshot(500).Count(r => r.Kind == "ScraperRefused");
                Assert.False(Act(scraper, command), command);
                var refusals = Diag.Snapshot(500).Where(r => r.Kind == "ScraperRefused").ToList();
                Assert.AreEqual(before + 1, refusals.Count, "a refusal is recorded for " + command + " (a crash further on records nothing)");
                Assert.True(refusals.All(r => r.PayloadJson.Contains("no-source")), "refused for the intended reason: " + command);
            }
            Assert.AreEqual(0, Got("VentScale")); Assert.False(Heard()); Assert.AreEqual(stock0, Zone.GetReadOnlyEntities().Count(e => e.GetPart<SourceStockPart>() != null), "no stock was made for a thing that is not a source");
        }

        [Test] public void AStunnedPlayerIsOfferedNoRowAndAnInterruptedCellScrapeChangesNothing()
        {
            var source = Source("SteamVent", 11, 10); var scraper = Carry("Scraper"); var row = ScrapeRows(Menu(source, 11, 10)).Single();
            FailAfter(); Assert.False(Choose(row, source)); Assert.AreEqual(0, Got("VentScale")); Assert.False(Heard()); Assert.AreEqual(0, Stock(source) == null ? 0 : Stock(source).Capacity - Stock(source).Available, "an interrupted scrape draws nothing");
            Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>()); Assert.True(Actor.ApplyEffect(new StunnedEffect(duration: 5)), "fixture: the stun lands"); Assert.True(Actor.GetPart<StatusEffectsPart>().IsActionBlocked(), "fixture: stunned");
            Assert.IsEmpty(ScrapeRows(Menu(source, 11, 10)), "no row while you cannot act");
        }

        [Test] public void TheCompositionKeepsTheUnderfootRowsTheMenuAlwaysHad_AndOnlyAddsTheScrapeRowBeside()
        {
            var rug = Place("Chest", 10, 10); rug.Tags["UnderfootInteractable"] = ""; var other = Place("Scraper", 10, 10);
            var rows = WorldInteractionSystem.GatherCellActions(other, Zone.GetCell(10, 10), Actor); Assert.AreEqual(1, rows.Count(a => a.Name == "Underfoot"), "the underfoot row is still there"); Assert.IsEmpty(ScrapeRows(rows));
            Source("SteamVent", 11, 10); Carry("Scraper"); rows = WorldInteractionSystem.GatherCellActions(other, Zone.GetCell(10, 10), Actor); Assert.IsEmpty(ScrapeRows(rows), "the scrape row belongs to the vent's own cell, not to the cell you stand in");
        }

        [Test] public void TheInputHandlerBuildsTheCMenuThroughTheOneCompositionThatCarriesTheRow()
        {
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Scripts/Presentation/Input/InputHandler.cs"));
            StringAssert.Contains("WorldMenuLayout.Target(", text);
            StringAssert.DoesNotContain("AppendIgnitionActions(", text, "the handler must not hand-compose the rows, or a new row is dropped from the live menu"); StringAssert.DoesNotContain("AppendUnderfootActions(", text, "the details reader once rebuilt the menu by hand and lost the tool rows");
        }

        [Test] public void TheReaderSaysWhatItDoesAndThatItIsLoud()
        {
            var scraper = Carry("Scraper"); var l = new List<string>(); UseGuides.Collect(scraper, null, null, Actor, l); string text = string.Join(" ", l);
            StringAssert.Contains("A settling tray draws on the same supply", text);
            StringAssert.Contains("makes noise that eyeless hunters can hear", text);
            StringAssert.Contains("source's C menu", text);
            var state = new List<string>(); StateReader.Collect(scraper, true, Zone, null, Actor, state); Assert.IsEmpty(state, "the scraper has no state of its own: its how-to is in the use block");
        }

        [Test] public void TheScraperIsRegisteredStockedAndSavedWithoutFields()
        {
            var item = Factory.CreateEntity("Scraper"); Assert.NotNull(item.GetPart<ScraperPart>()); Assert.True(item.GetPart<PhysicsPart>().Takeable);
            Assert.True(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")).Contains("\"Scraper\""));
            Assert.NotNull(PartRoundTripHelper.RoundTripEntityViaTokenGraph(item).GetPart<ScraperPart>());
        }
    }
}
