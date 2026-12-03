using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabScribeReturnTests : FiftyWorldFixture
    {
        const string Sill = "Overworld.10.10.0";
        const string Promise = "AcceptScribeInk|";
        OverworldZoneManager manager;
        string directory, scribeID, bookID, doseID;
        bool initializedResonance;
        Entity Scribe => Zone.GetReadOnlyEntities().Single(e => e.ID == scribeID);
        Entity Book => Pack.Objects.Single(e => e.ID == bookID);
        GrimoireChargePart Ink => Book.GetPart<GrimoireChargePart>();
        InventoryAction[] Offers => Actions(Scribe).Where(row => !row.IsDisabled && row.Command.StartsWith(Promise, StringComparison.Ordinal)).ToArray();
        static int InkStock(Entity owner) => TradeSystem.GetTraderStock(owner).Where(e => e.BlueprintName == "InkVial").Sum(BarterDeal.Units);
        int Vials => Pack.Objects.Where(e => e.BlueprintName == "InkVial").Sum(BarterDeal.Units);

        [SetUp] public void OpenScratch()
        {
            directory = Path.Combine(Path.GetTempPath(), "coo-scribe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            initializedResonance = !ResonanceSystem.IsInitialized;
            if (initializedResonance)
                ResonanceSystem.Initialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Resonance/Resonance.json")));
        }

        [TearDown] public void CloseScratch()
        {
            if (initializedResonance) ResonanceSystem.ResetForTests();
            Directory.Delete(directory, true);
        }

        [Test]
        public void WoundedTravelersChooseWhoGetsTheDoseAndWhoPaysForTheNextCast()
        {
            string original = WoundedDeparture();
            foreach (string decision in new[] { "save the dose for yourself", "pay from savings", "treat the scribe" })
            {
                Load(original);
                bool give = decision == "treat the scribe";
                bool solvent = decision == "pay from savings";
                int price = OneVialDeal().TakeValue;
                if (solvent) TradeSystem.SetDrams(Actor, price); // Only this arm starts with ample savings.
                var dose = Pack.Objects.Single(e => e.ID == doseID);
                if (give) Treat(dose);
                else { Assert.True(Act(dose, "ApplyTonic")); Pay(); }
                if (give) Assert.AreEqual(24, Actor.GetStatValue("Hitpoints"));
                else Assert.Greater(Actor.GetStatValue("Hitpoints"), 24);
                if (give) Assert.Greater(Scribe.GetStatValue("Hitpoints"), 13);
                else Assert.AreEqual(13, Scribe.GetStatValue("Hitpoints"));
                Assert.False(Pack.Objects.Any(e => e.ID == doseID));
                Assert.That(Offers, Is.Empty, "Reopening the first-visit menu is not a return.");
                LeaveAndUseLastCharge();
                Load(Save("away"));
                ReturnToScribe();
                Assert.Zero(Ink.Charges);
                int until = Clock.TickCount + 400;
                while (Clock.TickCount < until) Pay(); // The actual cooldown must expire before testing the dry book.
                PrepareVeil();
                Assert.False(CastVeil(), "The dry, ready book cannot supply a second veil.");
                var deal = OneVialDeal(); // D on the native trade screen permits a fraction of the shelf stack.
                Assert.AreEqual(price, deal.TakeValue);
                Assert.Greater(price, 5);
                Assert.AreEqual(solvent ? price : 5, TradeSystem.GetDrams(Actor));
                int before = TradeSystem.GetDrams(Scribe), sale = 0;
                if (!solvent) Assert.False(Barter.TryDeal(deal, out _));
                Assert.AreEqual(2, InkStock(Scribe));
                Assert.AreEqual(give ? 1 : 0, Offers.Length, "An actual healer alone has a personal option after returning with the same dry book.");
                if (give)
                {
                    var quote = Offers.Single();
                    Assert.AreEqual(ActionTime.OneAction, quote.Time);
                    Assert.True(Act(Scribe, quote.Command)); Pay();
                    Assert.False(Act(Scribe, quote.Command));
                    Assert.AreEqual(before, TradeSystem.GetDrams(Scribe));
                }
                else
                {
                    if (!solvent)
                    {
                        var armor = Pack.Objects.Single(item => item.BlueprintName == "PlateArmor");
                        Assert.True(deal.SetGive(armor, 1));
                        sale = deal.GiveValue;
                        Assert.GreaterOrEqual(sale + 5, price, "The physical collateral pays for this particular purchase.");
                    }
                    Assert.True(Barter.TryDeal(deal, out string reason), reason);
                    Assert.AreEqual(before + price - sale, TradeSystem.GetDrams(Scribe));
                }
                Assert.AreEqual(give || solvent, Pack.Objects.Any(item => item.BlueprintName == "PlateArmor"));
                Assert.AreEqual(1, InkStock(Scribe));
                Assert.AreEqual(1, Vials);
                Assert.AreEqual(give ? 5 : solvent ? 0 : 5 + sale - price, TradeSystem.GetDrams(Actor));
                var reink = Actions(Book).Single(row => row.Name == "Reink" && !row.IsDisabled);
                Assert.True(Act(Book, reink.Command)); Pay();
                Assert.Zero(Vials);
                Assert.AreEqual(5, Ink.Charges);
                PrepareVeil();
                Assert.True(CastVeil(), MessageLog.GetLast()); Pay();
                Assert.AreEqual(4, Ink.Charges);
                Assert.True(Actor.HasEffect<ScaldingVeilEffect>());
                Load(Save("aftermath"));
                Assert.That(Offers, Is.Empty);
                Assert.AreEqual(1, InkStock(Scribe));
                Assert.AreEqual(4, Ink.Charges);
                TestContext.WriteLine($"{decision}: HP {Actor.GetStatValue("Hitpoints")}/40, scribe {Scribe.GetStatValue("Hitpoints")}/20, " +
                    $"one vial {price}, plate proceeds {sale}, remaining purse {TradeSystem.GetDrams(Actor)}, shop {InkStock(Scribe)}, veil cast with {Ink.Charges}/10 charges left.");
            }
        }

        [Test]
        public void OpeningTheAtlasOverSillDoesNotEarnASecondVisitButAnotherGroundStopDoes()
        {
            WoundedDeparture();
            Treat(Pack.Objects.Single(e => e.ID == doseID));
            Assert.AreEqual(1, Ink.Charges, "The traveler already has a used book on the first visit.");
            var counter = Zone.GetEntityPosition(Actor);
            Enter(WorldMapTraversal.Ascend(Actor, Zone, manager));
            Load(Save("over-sill"));
            Enter(WorldMapTraversal.Descend(Actor, Zone, manager));
            Assert.AreEqual(Sill, Zone.ZoneID);
            Assert.AreEqual(counter, Zone.GetEntityPosition(Actor));
            Assert.AreEqual(2, InkStock(Scribe));
            Assert.Zero(Vials);
            Assert.False(Actions(Scribe).Any(row => row.Name == "AcceptScribeInk"),
                "Checking the map and returning to the same counter must not mature the promise.");
            LeaveAndUseLastCharge();
            Load(Save("at-neighbor"));
            ReturnToScribe();
            Assert.AreEqual(1, Offers.Length, "Travel to another ground location qualifies across a save.");
            TestContext.WriteLine($"Over Sill and back to {counter}: no offer; visited neighboring ground, returned: one offer, stock {InkStock(Scribe)}.");
        }

        [Test]
        public void OneBottleCanStillBeBoughtAtTheCounterWhileTheHealersGiftIsOnHold()
        {
            WoundedDeparture();
            Treat(Pack.Objects.Single(e => e.ID == doseID));
            LeaveAndUseLastCharge(); ReturnToScribe();
            var deal = OneVialDeal();
            int firstPrice = deal.TakeValue;
            int opening = firstPrice * 3;
            TradeSystem.SetDrams(Actor, opening); // Separately funded full-price alternative.
            Assert.True(Barter.TryDeal(deal, out string reason), reason);
            Assert.AreEqual(1, InkStock(Scribe));
            Assert.AreEqual(1, Vials);
            var last = ForSale();
            int lastPrice = TradeSystem.GetBuyPrice(last, TradeSystem.GetTradePerformance(Actor), Scribe);
            var limit = Actions(Scribe).Single(row => row.Name == "AcceptScribeInk" && row.IsDisabled);
            // Record the actual paid sale before evaluating the reader's account of the last bottle.
            Assert.True(TradeSystem.BuyFromTrader(Actor, Scribe, last, out reason), reason);
            Assert.AreEqual(opening - firstPrice - lastPrice, TradeSystem.GetDrams(Actor));
            Assert.Zero(InkStock(Scribe)); Assert.AreEqual(2, Vials);
            Load(Save("paid-for-last-bottle"));
            var purchased = Pack.Objects.Single(item => item.BlueprintName == "InkVial");
            Assert.True(TradeSystem.SellToTrader(Actor, Scribe, purchased));
            Assert.AreEqual(2, InkStock(Scribe)); Assert.Zero(Vials);
            Assert.AreEqual(1, Offers.Length, "Paying the normal retail prices did not consume the personal favor.");
            TestContext.WriteLine($"Each paid vial cost {firstPrice}/{lastPrice}; the last sold at its ordinary quote. Gift refusal: {limit.DisabledReason}");
            StringAssert.Contains("last bottle", limit.DisabledReason);
            StringAssert.Contains("give", limit.DisabledReason);
            StringAssert.Contains("sell", limit.DisabledReason);
        }

        [Test]
        public void ClaimNeedsAReturnARealSpareAndAPresentBookAndCanOnlySettleOnce()
        {
            WoundedDeparture();
            Treat(Pack.Objects.Single(e => e.ID == doseID));
            Load(Save("treated-in-town"));
            Assert.That(Offers, Is.Empty);
            LeaveAndUseLastCharge(); ReturnToScribe();
            var quote = Offers.SingleOrDefault();
            Assert.NotNull(quote, "The earlier treatment must survive save/load and a real return.");
            string returned = Save("unclaimed");
            var deal = OneVialDeal();
            TradeSystem.SetDrams(Actor, deal.TakeValue); // Separately funded trade while a personal quote is open.
            Assert.True(Barter.TryDeal(deal, out string refusal), refusal);
            Assert.AreEqual(1, InkStock(Scribe));
            Assert.False(Act(Scribe, quote.Command), "Stock changed after opening the menu. He retains his last vial.");
            Assert.That(Offers, Is.Empty);
            var limit = Actions(Scribe).Single(row => row.Name == "AcceptScribeInk" && row.IsDisabled);
            StringAssert.Contains("last bottle", limit.DisabledReason);
            Assert.AreEqual(1, Vials);
            Load(returned);
            var newQuote = Offers.Single();
            FailAfter();
            Assert.False(Act(Scribe, newQuote.Command));
            Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>());
            Assert.AreEqual(2, InkStock(Scribe)); Assert.Zero(Vials);
            Assert.True(Act(Scribe, Offers.Single().Command)); Pay();
            Load(Save("claimed"));
            Assert.That(Offers, Is.Empty); Assert.AreEqual(1, Vials); Assert.AreEqual(1, InkStock(Scribe));
            Assert.False(Act(Scribe, newQuote.Command));
        }

        [Test]
        public void OnlyTheHealerWithAUsedBookCanReceiveTheSameMarkedBottleOnce()
        {
            WoundedDeparture();
            Treat(Pack.Objects.Single(e => e.ID == doseID));
            LeaveAndUseLastCharge(); ReturnToScribe();
            string saved = Save("returned-scribe");
            var quoted = Offers.SingleOrDefault();
            Assert.NotNull(quoted, "Treatment and actual departure establish the offer.");
            Ink.Charges = Ink.MaxCharges; // Check a full book without also changing recipient, merchant or stock.
            Assert.That(Offers, Is.Empty);
            Assert.False(Act(Scribe, quoted.Command));
            Load(saved);
            var otherScribe = Zone.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "Scribe" && e.ID != scribeID);
            if (otherScribe == null)
            {
                // The native seed-65 town also has a generic scribe. The portable generator can omit that resident.
                var cell = Neighbors(Scribe).First(c => !c.Occupants.Contains(Actor));
                otherScribe = Place("Scribe", cell.X, cell.Y);
            }
            Approach(otherScribe);
            Assert.False(Actions(otherScribe).Any(row => row.Name == "AcceptScribeInk"));
            Assert.False(Act(otherScribe, quoted.Command), "The named patient alone can settle his own debt.");
            Load(saved);
            var other = Factory.CreateEntity("Player");
            var empty = Neighbors(Scribe).First(cell => !cell.Occupants.Contains(Actor));
            Assert.True(Zone.AddEntity(other, empty.X, empty.Y));
            var spareBook = Factory.CreateEntity("ScaldingVeilGrimoire");
            spareBook.GetPart<GrimoireChargePart>().Charges = 0;
            Assert.True(other.GetPart<InventoryPart>().AddObject(spareBook));
            Assert.False(InventorySystem.GetActions(other, Scribe).Any(row => !row.IsDisabled && row.Command.StartsWith(Promise, StringComparison.Ordinal)));
            Assert.False(InventorySystem.ExecuteCommand(new CavesOfOoo.Core.Inventory.Commands.PerformInventoryActionCommand(Scribe, Offers.Single().Command), other, Zone).Success);
            Load(saved);
            var pack = Scribe.GetPart<InventoryPart>();
            Assert.True(pack.RemoveObject(ForSale()));
            Entity inkToKeep = null, inkToGive = null;
            foreach (string label in new[] { "return bottle", "ledger bottle" })
            {
                var ink = Factory.CreateEntity("InkVial");
                ink.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = label });
                Assert.True(pack.AddObject(ink));
                if (label == "return bottle") inkToGive = ink; else inkToKeep = ink;
            }
            Assert.AreEqual(2, TradeSystem.GetTraderStock(Scribe).Count(e => e.BlueprintName == "InkVial"));
            int purse = TradeSystem.GetDrams(Actor);
            var offer = Offers.Single();
            Assert.True(Act(Scribe, offer.Command)); Pay();
            Assert.True(Pack.Objects.Contains(inkToGive));
            Assert.True(pack.Objects.Contains(inkToKeep));
            Assert.AreEqual(purse, TradeSystem.GetDrams(Actor));
            Assert.True(TradeSystem.SellToTrader(Actor, Scribe, inkToGive)); // He now has two again.
            Assert.AreEqual(2, InkStock(Scribe));
            Scribe.GetStat("Hitpoints").BaseValue = 13; // Re-open ordinary medical need after settlement.
            Treat(Carry("HealingTonic"));
            Enter(WorldMapTraversal.Ascend(Actor, Zone, manager));
            Enter(WorldMapTraversal.Descend(Actor, Zone, manager));
            Load(Save("second-treatment"));
            Assert.That(Offers, Is.Empty);
            Assert.False(Act(Scribe, offer.Command));
            Assert.Zero(Vials); Assert.AreEqual(2, InkStock(Scribe));
        }

        string WoundedDeparture()
        {
            manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(Sill); SetActive(Zone);
            var scribe = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Scribe" && e.HasPart<CivilianAidPart>());
            scribeID = scribe.ID;
            var at = Neighbors(scribe).First();
            Assert.True(Zone.AddEntity(Actor, at.X, at.Y));
            FieldOfView.Compute(Zone, at.X, at.Y, 9);
            Clock.RestoreSavedState(10, true, Actor, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
            // Matched fixture admissions: injured actors, one healing dose, a real book with one remaining cast,
            // exactly two physical saleable vials, and five drams.
            scribe.GetStat("Hitpoints").BaseValue = 13;
            Actor.GetStat("Hitpoints").BaseValue = 24;
            doseID = Carry("HealingTonic").ID;
            Carry("PlateArmor"); // Same physical collateral on both cash-poor arms.
            bookID = Carry("ScaldingVeilGrimoire").ID;
            Ink.Charges = 1;
            Assert.True(Act(Book, "ReadGrimoire"));
            Assert.NotNull(Actor.GetPart<Rites_ScaldingVeil>());
            var stock = TradeSystem.GetTraderStock(scribe).Where(item => item.BlueprintName == "InkVial").ToArray();
            foreach (var item in stock) Assert.True(scribe.GetPart<InventoryPart>().RemoveObject(item));
            var vials = Factory.CreateEntity("InkVial");
            vials.GetPart<StackerPart>().StackCount = 2;
            Assert.True(scribe.GetPart<InventoryPart>().AddObject(vials));
            Assert.AreEqual(2, InkStock(scribe));
            TradeSystem.SetDrams(Scribe, 100); // Enough shop float to pay change on the armor.
            TradeSystem.SetDrams(Actor, 5);
            return Save("wounded");
        }

        Entity ForSale() => TradeSystem.GetTraderStock(Scribe).First(e => e.BlueprintName == "InkVial");
        BarterDeal OneVialDeal()
        {
            var deal = new BarterDeal(Actor, Scribe);
            Assert.True(deal.SetTake(ForSale(), 1));
            return deal;
        }
        void Treat(Entity medicine)
        {
            Assert.True(Act(Scribe, Choice(Scribe, "TreatPatient|", row => row.Command.EndsWith(Id(medicine), StringComparison.Ordinal))));
            Pay();
        }

        void LeaveAndUseLastCharge()
        {
            Enter(WorldMapTraversal.Ascend(Actor, Zone, manager));
            Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved); Pay();
            Enter(WorldMapTraversal.Descend(Actor, Zone, manager));
            Assert.AreEqual("Overworld.11.10.0", Zone.ZoneID);
            PrepareVeil();
            Assert.True(CastVeil(), MessageLog.GetLast()); Pay();
            Assert.Zero(Ink.Charges); Assert.True(Actor.HasEffect<ScaldingVeilEffect>());
        }

        void ReturnToScribe()
        {
            Enter(WorldMapTraversal.Ascend(Actor, Zone, manager));
            Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, -1, 0).Moved); Pay();
            Enter(WorldMapTraversal.Descend(Actor, Zone, manager));
            Assert.AreEqual(Sill, Zone.ZoneID);
            Approach(Scribe);
        }

        void Approach(Entity owner)
        {
            var from = Zone.GetEntityCell(Actor);
            var route = Neighbors(owner).Select(c => FindPath.Search(Zone, from.X, from.Y, c.X, c.Y, actor: Actor))
                .Where(path => path.Usable).OrderBy(path => path.Steps.Count).FirstOrDefault();
            Assert.NotNull(route);
            foreach (var step in route.Steps)
            {
                if (SpatialQuery.Distance(Zone, Actor, owner) <= 1) break;
                Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, step.dx, step.dy).Moved); Pay();
            }
            Assert.LessOrEqual(SpatialQuery.Distance(Zone, Actor, owner), 1);
            var here = Zone.GetEntityCell(Actor); FieldOfView.Compute(Zone, here.X, here.Y, 9);
        }

        IEnumerable<Cell> Neighbors(Entity owner)
        {
            var p = Zone.GetEntityCell(owner);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if ((dx != 0 || dy != 0) && Zone.CanPlaceFootprint(Actor, p.X + dx, p.Y + dy))
                        yield return Zone.GetCell(p.X + dx, p.Y + dy);
        }

        void PrepareVeil()
        {
            if (!Actor.HasEffect<WetEffect>()) Assert.True(Actor.ApplyEffect(new WetEffect(1f), null, Zone)); // Matched rain exposure.
        }
        bool CastVeil()
        {
            var command = GameEvent.New("CommandScaldingVeil");
            try { command.SetParameter("Zone", (object)Zone); command.SetParameter("SourceCell", (object)Zone.GetEntityCell(Actor)); Actor.FireEvent(command); return command.Handled; }
            finally { command.Release(); }
        }
        void Pay() { Clock.EndTurn(Actor, Zone); Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn()); }
        void Enter(ZoneTransitionResult move) { Assert.True(move.Success, move.ErrorReason); SetActive(move.NewZone); Pay(); }
        void SetActive(Zone next) { Zone = next; manager.SetActiveZone(next); SettlementRuntime.ActiveZone = next; }
        string Save(string name)
        {
            string file = Path.Combine(directory, name + ".sav.gz");
            using var output = File.Create(file);
            using var gzip = new GZipStream(output, CompressionMode.Compress);
            GameSessionState.Capture("scribe-return", name, manager, Clock, Actor, world: TurnManager.World).Save(new SaveWriter(gzip));
            return file;
        }
        void Load(string file)
        {
            var state = SaveGameService.LoadState(file, Factory);
            manager = state.ZoneManager; Actor = state.Player; Clock = state.TurnManager; TurnManager.World = state.World;
            SetActive(manager.ActiveZone);
        }
    }
}
