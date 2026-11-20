using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Tally is the Concord's seat and now keeps a ledger (<see cref="TallyLedgerKeeperBuilder"/>), so it is the carriage's third post. These tests pin the three-post
    /// network: the days each leg takes (always <see cref="ConcordCarriage.Days"/>, never a number typed here that could drift from it), a whole round trip through all three posts
    /// with the same goods and no money minted, the greeting's rows, and the one honest limit of a save made before the keeper existed: a Tally already cached with no living
    /// ledger keeper cannot hand a parcel over, so the cart will not take a fee for it. A town not yet generated is offered, because it will be generated with its keeper.
    /// </summary>
    public sealed class ConcordCarriageTallyTests
    {
        static EntityFactory factory;
        static readonly string Cinderhold = WorldMap.ToZoneID(6, 6, 0), LastCounter = WorldMap.ToZoneID(18, 18, 0), Tally = WorldMap.ToZoneID(10, 14, 0);
        TurnManager clock, oldClock;

        [OneTimeSetUp] public void LoadOnce() => factory = GrovelandsCompositionTests.Factory();

        [SetUp] public void Setup()
        {
            CinderholdCompositionTests.LoadLoot();
            FactionManager.Initialize(); PlayerReputation.Reset(); MessageLog.Clear(); Diag.ResetAll();
            ConversationLoader.Reset(); ConversationPredicates.Reset(); ConversationActions.Reset();
            ConversationManager.EndConversation(); ConversationManager.PendingTradePartner = null;
            oldClock = TurnManager.Active; clock = new TurnManager();
        }

        [TearDown] public void TearDown()
        {
            ConversationManager.EndConversation(); ConversationLoader.Reset(); LootTableRegistry.ResetForTests();
            FactionManager.Reset(); PlayerReputation.Reset(); MessageLog.Clear(); Diag.ResetAll();
            typeof(TurnManager).GetProperty("Active", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(null, oldClock);
        }

        static Entity Player(int drams = 100) { var p = factory.CreateEntity("Player"); TradeSystem.SetDrams(p, drams); return p; }
        static Entity Carry(Entity player, string blueprint, int count = 1)
        {
            var item = factory.CreateEntity(blueprint); if (count > 1) item.GetPart<StackerPart>().StackCount = count;
            Assert.True(player.GetPart<InventoryPart>().AddObject(item)); return item;
        }
        static Entity Keeper(string zoneId, string blueprint = "ConcordFactor") { var zone = new Zone(zoneId); var k = factory.CreateEntity(blueprint); Assert.True(zone.AddEntity(k, 20, 12)); return k; }
        static string Arg(string dest, Entity item) => dest + "|" + item.ID;
        static ConcordCarriage.Post PostOf(string zoneId) { Assert.True(ConcordCarriage.TryPost(zoneId, out var p), zoneId); return p; }
        int Wait(ConcordCarriage.Post a, ConcordCarriage.Post b) { int days = ConcordCarriage.Days(a, b); clock.AdvanceClock(days * WorldClock.DayLengthTicks - 1); return days; }
        static Zone Real(OverworldZoneManager m, string id) { var z = m.GetZone(id); Assert.NotNull(WorldLocationContext.For(z), "fixture: a generated town knows its world"); return z; }
        static Entity KeeperOf(Zone z) => z.GetAllEntities().Single(e => e.BlueprintName == "ConcordFactor");

        // ── the days ──

        [Test] public void EveryLegTakesTheDaysTheRoadTakesAndIsTheSameBothWays()
        {
            var c = PostOf(Cinderhold); var l = PostOf(LastCounter); var t = PostOf(Tally);
            foreach (var (a, b) in new[] { (c, l), (c, t), (t, l) })
            {
                int cells = System.Math.Max(System.Math.Abs(a.X - b.X), System.Math.Abs(a.Y - b.Y));
                Assert.AreEqual(ConcordCarriage.Days(a, b), ConcordCarriage.Days(b, a), a.Name + "<->" + b.Name);
                Assert.AreEqual(System.Math.Max(1, (cells + ConcordCarriage.CellsPerDay - 1) / ConcordCarriage.CellsPerDay), ConcordCarriage.Days(a, b), a.Name + "->" + b.Name);
            }
            // pinned once, so a change to the road rate is noticed: Cinderhold(6,6) Tally(10,14) Last Counter(18,18)
            Assert.AreEqual(2, ConcordCarriage.Days(c, t)); Assert.AreEqual(2, ConcordCarriage.Days(t, l)); Assert.AreEqual(3, ConcordCarriage.Days(c, l));
        }

        // ── the parcel's whole journey ──

        [Test] public void TheSameGoodsRideCinderholdToTallyToTheLastCounterAndHomeAgainAndNoDramIsMinted()
        {
            var p = Player(100); var timber = Carry(p, "SalvagedTimber", 6); string id = timber.ID; int fee = ConcordCarriage.Fee(timber);
            var c = PostOf(Cinderhold); var t = PostOf(Tally); var l = PostOf(LastCounter);
            var atC = Keeper(Cinderhold); var atT = Keeper(Tally); var atL = Keeper(LastCounter, "SaccharineEnvoy");

            Assert.IsNull(ConcordCarriage.Send(atC, p, Arg(Tally, timber))); Assert.False(p.GetPart<InventoryPart>().Contains(timber), "the goods left the pack");
            int toTally = Wait(c, t);
            Assert.AreEqual("nothing_to_collect", ConcordCarriage.Collect(atT, p, Tally), "not a tick early"); Assert.AreEqual(0, ConcordCarriage.ReadyHere(p, Tally, clock.TickCount));
            clock.AdvanceClock(1); Assert.AreEqual(1, ConcordCarriage.ReadyHere(p, Tally, clock.TickCount));
            Assert.AreEqual("not_a_post", ConcordCarriage.Collect(atC, p, Tally), "only the keeper at Tally hands it over");
            Assert.IsNull(ConcordCarriage.Collect(atT, p, Tally)); Assert.True(p.GetPart<InventoryPart>().Objects.Any(o => o.ID == id), "the same entity is back");

            var back = p.GetPart<InventoryPart>().Objects.Single(o => o.ID == id);
            Assert.IsNull(ConcordCarriage.Send(atT, p, Arg(LastCounter, back))); Wait(t, l); clock.AdvanceClock(1);
            Assert.IsNull(ConcordCarriage.Collect(atL, p, LastCounter));
            var atLastCounter = p.GetPart<InventoryPart>().Objects.Single(o => o.ID == id);
            Assert.IsNull(ConcordCarriage.Send(atL, p, Arg(Cinderhold, atLastCounter))); Wait(l, c); clock.AdvanceClock(1);
            Assert.IsNull(ConcordCarriage.Collect(atC, p, Cinderhold));

            var home = p.GetPart<InventoryPart>().Objects.Single(o => o.ID == id);
            Assert.AreEqual(6, home.GetPart<StackerPart>().StackCount, "every unit came home"); Assert.AreEqual(0, p.GetPart<ConcordCarriagePart>().Count);
            Assert.AreEqual(100 - 3 * fee, TradeSystem.GetDrams(p), "three legs, three fees, nothing back");
            Assert.AreEqual(0, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "Credited", Limit = 5 }).Records.Count, "no credit entered the world");
            Assert.AreEqual(3, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "CarriageSent", Limit = 10 }).Records.Count);
            Assert.AreEqual(3, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "CarriageCollected", Limit = 10 }).Records.Count);
            Assert.AreEqual(2, toTally);
        }

        [Test] public void TheArrivalTimeIsTheSenderPostToTheDestinationPostAndNotThroughAThirdOne()
        {
            var p = Player(); var dagger = Carry(p, "Dagger"); var c = PostOf(Cinderhold); var l = PostOf(LastCounter);
            Assert.IsNull(ConcordCarriage.Send(Keeper(Cinderhold), p, Arg(LastCounter, dagger)));
            Assert.AreEqual(ConcordCarriage.Days(c, l) * WorldClock.DayLengthTicks, p.GetPart<ConcordCarriagePart>().ReadyTick[0], "the direct road, three days: Tally does not lengthen it");
        }

        [Test] public void AParcelForTallyIsNotHandedOverAtAnotherPostAndTheOtherWayRound()
        {
            var p = Player(); var dagger = Carry(p, "Dagger"); Assert.IsNull(ConcordCarriage.Send(Keeper(Cinderhold), p, Arg(Tally, dagger))); clock.AdvanceClock(10 * WorldClock.DayLengthTicks);
            Assert.AreEqual(0, ConcordCarriage.ReadyHere(p, LastCounter, clock.TickCount)); Assert.AreEqual(0, ConcordCarriage.ReadyHere(p, Cinderhold, clock.TickCount)); Assert.AreEqual(1, ConcordCarriage.ReadyHere(p, Tally, clock.TickCount));
            Assert.AreEqual("nothing_to_collect", ConcordCarriage.Collect(Keeper(LastCounter, "SaccharineEnvoy"), p, LastCounter)); Assert.False(p.GetPart<InventoryPart>().Contains(dagger));
        }

        [Test] public void ClauseFiveAndTheClosedLedgerBindAtTallyJustAsElsewhere()
        {
            var p = Player(); var spore = Carry(p, "BlastcapSpore"); var k = Keeper(Tally);
            Assert.AreEqual("not_carried_by_cart", ConcordCarriage.Send(k, p, Arg(Cinderhold, spore))); Assert.True(p.GetPart<InventoryPart>().Contains(spore));
            var dagger = Carry(p, "Dagger"); p.SetIntProperty(ConcordAccount.DefaultProp, 1);
            Assert.AreEqual("ledger_closed", ConcordCarriage.Send(k, p, Arg(Cinderhold, dagger)), "a name in default is refused at the seat as at every post"); Assert.AreEqual(100, TradeSystem.GetDrams(p));
        }

        [Test] public void TheTallyGreetingOffersTheTwoOtherPostsWithTheirOwnDaysAndOnlyTheLastCounterSaysTheCartStopsThere()
        {
            ConversationLoader.Register(Start("ConcordFactor_1")); var p = Player(); Carry(p, "Dagger"); var k = Keeper(Tally);
            Assert.True(ConversationManager.StartConversation(k, p));
            var rows = With(ConcordCarriage.OpenAction); Assert.AreEqual(2, rows.Count);
            var toCinderhold = rows.Single(r => r.Text.Contains("Cinderhold")); var toCounter = rows.Single(r => r.Text.Contains("the Last Counter"));
            StringAssert.Contains("about " + ConcordCarriage.Days(PostOf(Tally), PostOf(Cinderhold)) + " days", toCinderhold.Text); StringAssert.Contains("about " + ConcordCarriage.Days(PostOf(Tally), PostOf(LastCounter)) + " days", toCounter.Text);
            Choose(toCinderhold); StringAssert.DoesNotContain("The cart stops at the Last Counter", ConversationManager.CurrentText, "counter: Cinderhold is not the end of the guarantee");
        }

        // ── a save made before the keeper existed ──

        [Test] public void ACachedTallyWithNoLivingKeeperIsNotATownTheCartWillTakeAFeeFor()
        {
            var manager = new OverworldZoneManager(factory, 64); var cinder = Real(manager, Cinderhold); var tally = Real(manager, Tally);
            var origin = KeeperOf(cinder); var seat = KeeperOf(tally); var p = Player(); var dagger = Carry(p, "Dagger");
            Assert.IsTrue(ConcordCarriage.AtPost(seat, out _), "fixture: a freshly generated Tally is a working post");
            Assert.IsNull(ConcordCarriage.Send(origin, p, Arg(Tally, dagger)), "counter-check: with its keeper alive the cart takes the parcel"); Assert.AreEqual(100 - ConcordCarriage.Fee(dagger), TradeSystem.GetDrams(p));

            int drams = TradeSystem.GetDrams(p); var second = Carry(p, "FireClay"); tally.RemoveEntity(seat);   // the town as an older save holds it: cached, no keeper
            Assert.AreEqual("post_unserved", ConcordCarriage.Send(origin, p, Arg(Tally, second))); Assert.AreEqual(drams, TradeSystem.GetDrams(p), "no fee"); Assert.True(p.GetPart<InventoryPart>().Contains(second), "the goods stay in the pack");
            Assert.AreEqual(1, p.GetPart<ConcordCarriagePart>().Count, "nothing new went on the cart");
            StringAssert.Contains("Tally", string.Join(" ", MessageLog.GetRecent(3)));
            var node = ConcordCarriage.BuildNode("send|" + Tally, origin, p); StringAssert.Contains("no clerk", node.Text); Assert.IsFalse(node.Choices.Any(c => c.Actions != null && c.Actions.Any(a => a.Key == ConcordCarriage.OpenAction && a.Value.StartsWith("confirm|"))), "no stack is offered to it");
            var bargain = ConcordCarriage.BuildNode("confirm|" + Tally + "|" + second.ID, origin, p);   // reached by an old menu or a hand-built key, never by the list
            StringAssert.Contains("no clerk", bargain.Text); Assert.IsFalse(bargain.Choices.Any(c => c.Actions != null && c.Actions.Any(a => a.Key == ConcordCarriage.SendAction)), "no send row is offered for an unserved post");
        }

        [Test] public void ADeadKeeperAtTallyIsTheSameAsNone()
        {
            var manager = new OverworldZoneManager(factory, 64); var cinder = Real(manager, Cinderhold); var tally = Real(manager, Tally);
            var p = Player(); var dagger = Carry(p, "Dagger"); KeeperOf(tally).GetStat("Hitpoints").BaseValue = 0;
            Assert.AreEqual("post_unserved", ConcordCarriage.Send(KeeperOf(cinder), p, Arg(Tally, dagger))); Assert.AreEqual(100, TradeSystem.GetDrams(p));
        }

        [Test] public void ATownNotYetGeneratedIsOfferedBecauseItWillBeGeneratedWithItsKeeper()
        {
            var manager = new OverworldZoneManager(factory, 64); var cinder = Real(manager, Cinderhold); var origin = KeeperOf(cinder);
            Assert.IsFalse(manager.CachedZones.ContainsKey(Tally), "fixture: Tally is not generated yet");
            var p = Player(); var dagger = Carry(p, "Dagger");
            Assert.IsNull(ConcordCarriage.Send(origin, p, Arg(Tally, dagger))); Assert.IsFalse(manager.CachedZones.ContainsKey(Tally), "asking about a town never generates it");
            Assert.AreEqual(Tally, p.GetPart<ConcordCarriagePart>().To[0]);
        }

        [Test] public void TheGreetingNamesAnUnservedPostInsteadOfOfferingItAsIfItWorked()
        {
            ConversationLoader.Register(Start("ConcordFactor_1"));
            var manager = new OverworldZoneManager(factory, 64); var cinder = Real(manager, Cinderhold); var tally = Real(manager, Tally); var origin = KeeperOf(cinder); var p = Player(); Carry(p, "Dagger");
            Assert.True(ConversationManager.StartConversation(origin, p));
            Assert.IsFalse(With(ConcordCarriage.OpenAction).Single(c => c.Text.Contains("Tally")).Text.Contains("no clerk"), "counter-check: a served post reads plainly"); ConversationManager.EndConversation();
            tally.RemoveEntity(KeeperOf(tally));
            Assert.True(ConversationManager.StartConversation(origin, p));
            StringAssert.Contains("no clerk", With(ConcordCarriage.OpenAction).Single(c => c.Text.Contains("Tally")).Text);
            Assert.IsFalse(With(ConcordCarriage.OpenAction).Single(c => c.Text.Contains("the Last Counter")).Text.Contains("no clerk"), "the other post is unaffected");
        }

        // ── conversation fixtures (as ConcordCarriageTests) ──

        static ConversationData Start(string id)
        {
            var conv = new ConversationData { ID = id };
            conv.Nodes.Add(new NodeData { ID = "Start", Text = "The post is open.", Choices = new List<ChoiceData> { new ChoiceData { Text = "More.", Target = "More" } } });
            conv.Nodes.Add(new NodeData { ID = "More", Text = "Yes?", Choices = new List<ChoiceData> { new ChoiceData { Text = "Back.", Target = "Start" } } });
            return conv;
        }
        static List<ChoiceData> With(string action) => ConversationManager.VisibleChoices.Where(c => c.Actions != null && c.Actions.Any(a => a.Key == action)).ToList();
        static void Choose(ChoiceData c) => ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(c));
    }
}
