using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The Setters' bench at Posy (Docs/MACHINE-INVENTED-USES.md 3w): lacquer (a tier of armor for each pitchpod resin) and the Bower sign (one glow-quartz, +5 Bower regard while worn), the two treatments the game had and no way to
    /// get, for someone whose eye the Sorters have seen. The regard the frame earns sets the highest tier worked. A garment holds two treatments at most; the cost is finite; nothing is sold.
    /// </summary>
    public sealed class SettingBenchTests : FiftyWorldFixture
    {
        [SetUp] public void SetupBench() { EnhancementFactory.ForceReinitialize(); Diag.ResetAll(); MessageLog.Clear(); PlayerReputation.Reset(); Pack.MaxWeight = 1000; }
        [TearDown] public void TearBench() { PlayerReputation.Reset(); }

        Entity StandingBench()
        {
            var bench = Factory.CreateEntity("SettingBench"); Assert.NotNull(bench); var me = Zone.GetEntityPosition(Actor); Assert.True(Zone.AddEntity(bench, me.x + 1, me.y));
            Zone.GetCell(me.x + 1, me.y).IsVisible = true; Zone.GetCell(me.x + 1, me.y).Explored = true; return bench;
        }
        InventoryAction[] Rows(Entity bench) => WorldInteractionSystem.GatherActions(bench, Actor).Where(a => a.Name == "SetPiece").ToArray();
        static void Regard(int n) => PlayerReputation.Set("BowerFolk", n);
        void Give(string blueprint, int n) { for (int i = 0; i < n; i++) Carry(blueprint); }
        int Got(string blueprint) => Pack.Objects.Where(o => o.BlueprintName == blueprint).Sum(o => o.GetPart<StackerPart>()?.StackCount ?? 1);
        string Lacquer(Entity item, int tier) => SettingBenchPart.LacquerPrefix + System.Uri.EscapeDataString(item.ID) + "|" + tier;
        string Sign(Entity item) => SettingBenchPart.SignPrefix + System.Uri.EscapeDataString(item.ID);
        EnhancementLacquered Lacquered(Entity e) => e.Parts.OfType<EnhancementLacquered>().FirstOrDefault();
        EnhancementEngraved Signed(Entity e) => e.Parts.OfType<EnhancementEngraved>().FirstOrDefault();
        string Read(Entity e) { var l = new List<string>(); StateReader.Collect(e, true, Zone, Zone.GetEntityCell(e), Actor, l); return string.Join(" ", l); }

        [Test]
        public void TheWorldMenuLeavesOneReadyLacquerDirectAndKeepsEveryBlockedTierReadable()
        {
            var bench = StandingBench();
            var armor = Carry("LeatherArmor");
            Give("PitchpodResin", 1);
            Regard(28);
            var cell = Zone.GetEntityCell(bench);
            const string heading = "lacquer gear";
            var root = WorldMenuLayout.Target(bench, cell, Actor);
            Assert.That(root.Single(row => row.Name == "SetPiece" && !row.IsDisabled).Command, Is.EqualTo(Lacquer(armor, 1)));
            Assert.That(root.Count(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == heading), Is.EqualTo(1));
            var blocked = WorldMenuLayout.Children(cell, Actor, heading, bench, false).Where(row => row.Name == "SetPiece").ToArray();
            Assert.That(blocked.Length, Is.EqualTo(2));
            Assert.That(blocked.All(row => row.IsDisabled && row.DisabledCode == "short-resin"), Is.True);
            Assert.That(blocked.Count(row => row.DisabledReason.Contains("2 pitchpod resin")), Is.EqualTo(1));
            Assert.That(blocked.Count(row => row.DisabledReason.Contains("3 pitchpod resin")), Is.EqualTo(1));
            Assert.That(blocked.Select(row => row.Command).Distinct().Count(), Is.EqualTo(2));
            Assert.That(WorldMenuLayout.Children(cell, Actor, heading, bench, false).First().Command, Is.EqualTo(blocked[0].Command));
            Assert.That(Got("PitchpodResin"), Is.EqualTo(1));
        }

        [Test]
        public void TheWorldMenuSeparatesLacquerFromSignsAndUsesOnlyTheChosenPiece()
        {
            var bench = StandingBench();
            var armor = Carry("LeatherArmor");
            var cloak = Carry("Cloak");
            Assert.True(InventorySystem.Equip(Actor, cloak));
            Give("PitchpodResin", 1);
            Give("GlowQuartz", 1);
            Regard(8);
            var cell = Zone.GetEntityCell(bench);
            const string lacquerHeading = "lacquer gear", signHeading = "set a Bower sign";
            var root = WorldMenuLayout.Target(bench, cell, Actor);
            CollectionAssert.AreEquivalent(new[] { lacquerHeading, signHeading },
                root.Select(row => WorldInteractionSystem.ToolGroupHeading(row.Command)).Where(heading => heading != null));
            Assert.IsFalse(root.Any(row => row.Name == "SetPiece"));
            var lacquers = WorldMenuLayout.Children(cell, Actor, lacquerHeading, bench, false);
            var signs = WorldMenuLayout.Children(cell, Actor, signHeading, bench, false);
            CollectionAssert.AreEquivalent(new[] { Lacquer(armor, 1), Lacquer(cloak, 1) },
                lacquers.Where(row => row.Name == "SetPiece").Select(row => row.Command));
            CollectionAssert.AreEquivalent(new[] { Sign(armor), Sign(cloak) },
                signs.Where(row => row.Name == "SetPiece").Select(row => row.Command));
            Assert.True(ChooseRow(lacquers.Single(row => row.Command == Lacquer(cloak, 1)), cell.X, cell.Y));
            Assert.That(Lacquered(cloak)?.Tier, Is.EqualTo(1));
            Assert.IsNull(Lacquered(armor));
            Assert.That(Got("PitchpodResin"), Is.Zero);
            Assert.That(Got("GlowQuartz"), Is.EqualTo(1));
        }

        [Test]
        public void AQuotedSignRefusesWhenTheSettersNoLongerKnowYourEye()
        {
            var bench = StandingBench();
            var cloak = Carry("Cloak");
            Give("GlowQuartz", 1);
            Regard(8);
            var quote = Rows(bench).Single(row => row.Command == Sign(cloak));
            Regard(7);
            Assert.False(Act(bench, quote.Command));
            Assert.IsNull(Signed(cloak));
            Assert.That(Got("GlowQuartz"), Is.EqualTo(1));
        }

        [TestCase(false)] [TestCase(true)]
        public void CrowdedBenchKeepsLateGarmentAndItsFiniteCostVisible(bool shortResin)
        {
            var bench = StandingBench(); Regard(8); var items = new List<Entity>();
            for (int i = 0; i < 16; i++)
            {
                var item = Factory.CreateEntity("LeatherArmor"); item.RemovePart(item.GetPart<StackerPart>());
                item.GetPart<RenderPart>().DisplayName = "garment " + i.ToString("D2");
                Assert.True(Pack.AddObject(item)); items.Add(item);
            }
            Give("GlowQuartz", 1); if (!shortResin) Give("PitchpodResin", 1);
            var rows = Rows(bench); Assert.AreEqual(32, rows.Length);
            Assert.False(rows.Any(r => r.DisabledCode == "more"));
            var late = rows.Single(r => r.Display.Contains("garment 15") && r.Display.Contains("lacquer"));
            Assert.AreEqual(shortResin, late.IsDisabled);
            Assert.AreEqual(!shortResin, Act(bench, Lacquer(items[15], 1)));
            Assert.AreEqual(shortResin ? 0 : 1, Lacquered(items[15])?.Tier ?? 0);
            Assert.True(items.Take(15).All(e => Lacquered(e) == null));
            Assert.AreEqual(0, Got("PitchpodResin")); Assert.AreEqual(1, Got("GlowQuartz"));
            Assert.AreEqual(8, PlayerReputation.Get("BowerFolk"));
        }

        // ── the regard ladder ──

        [TestCase(-50, 0)] [TestCase(0, 0)] [TestCase(7, 0)] [TestCase(8, 1)] [TestCase(17, 1)] [TestCase(18, 2)] [TestCase(27, 2)] [TestCase(28, 3)] [TestCase(38, 4)] [TestCase(200, 4)]
        public void TheTierTheSettersWorkRisesWithTheRegardTheFrameEarnsAndStopsAtFour(int regard, int cap) => Assert.AreEqual(cap, SettingBenchPart.TierCap(regard));

        [Test] public void AStrangerGetsOneDisabledRowThatPointsAtTheFrame_AndNothingIsWorked_Counter()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 3); Regard(7); var rows = Rows(bench);
            Assert.AreEqual(1, rows.Length); Assert.True(rows[0].IsDisabled); Assert.AreEqual("unknown-eye", rows[0].DisabledCode); StringAssert.Contains("frame by the well", rows[0].DisabledReason);
            Assert.False(Act(bench, Lacquer(armor, 1)), "the command is refused too"); Assert.Null(Lacquered(armor)); Assert.AreEqual(3, Got("PitchpodResin"));
        }

        // ── lacquer ──

        [Test]
        public void TheDaggerOnlyTravelerCanSeeTheMissingArmorBeforeLeavingForResin()
        {
            var bench = StandingBench();
            Regard(8);
            var dagger = Carry("Dagger");
            Assert.True(InventorySystem.Equip(Actor, dagger));

            var rows = Rows(bench);
            Assert.That(rows.Single(row => row.DisabledCode == "need-armor").DisabledReason,
                Does.Contain("cap or buckler").And.Contain("pitchpod resin"));
            Assert.That(rows.Single(row => row.DisabledCode == "short-quartz").Key, Is.EqualTo('s'));
            Assert.True(Zone.MoveEntity(Actor, 15, 10));
            Assert.That(Read(bench), Does.Contain("no piece to lacquer").And.Contain("cap or buckler"));
            var cap = Carry("LeatherCap");
            Assert.That(Read(bench), Does.Contain(cap.GetDisplayName()).And.Not.Contain("no piece"));
            Assert.True(ItemEnhancing.Apply(cap, "EnhancementLacquered"));
            Assert.That(Read(bench), Does.Contain("already has lacquer or both treatment slots are in use").And.Not.Contain("no piece"));
        }

        [Test]
        public void WornCloakAndCarriedCapQuoteTheirNormalCoverageBeforePayment()
        {
            var bench = StandingBench();
            Regard(8);
            var cap = Carry("LeatherCap");
            var cloak = Carry("Cloak");
            Assert.True(InventorySystem.Equip(Actor, cloak));
            var shortQuote = Rows(bench).Single(row => row.Command.EndsWith(Lacquer(cloak, 1)));
            Assert.That(shortQuote.DisabledReason, Does.Contain("1 pitchpod resin").And.Contain("your back")
                .And.Contain("no normal hit location").And.Contain("permanent"));
            Assert.That(Rows(bench).Single(row => row.Command.EndsWith(Lacquer(cap, 1))).DisabledReason,
                Does.Contain("Stays in your pack"));
            Give("PitchpodResin", 1);
            var rows = Rows(bench);
            Assert.That(rows.Single(row => row.Command == Lacquer(cloak, 1)).Hint,
                Does.Contain("Worn here").And.Contain("no normal hit location").And.Not.Contain("in your pack"));
            Assert.That(rows.Single(row => row.Command == Lacquer(cap, 1)).Hint,
                Does.Contain("Stays in your pack").And.Contain("auto-equipped").And.Contain("hits to your head"));
            Assert.AreEqual(1, Got("PitchpodResin"));
            var head = Actor.GetPart<Body>().GetPartsByType("Head").Single();
            int before = CombatSystem.GetPartAV(Actor, head);
            Assert.True(Act(bench, Lacquer(cap, 1)));
            Assert.AreEqual(before, CombatSystem.GetPartAV(Actor, head));
            Assert.True(InventorySystem.Equip(Actor, cap));
            Assert.AreEqual(before + cap.GetPart<ArmorPart>().AV, CombatSystem.GetPartAV(Actor, head));
            Assert.AreEqual(2, cap.GetPart<ArmorPart>().AV);
        }

        [Test]
        public void MultiSlotCoverageUsesTheWearersCurrentAnatomyAndTheActualWornSlots()
        {
            var bench = StandingBench();
            Regard(8);
            Give("PitchpodResin", 1);
            var cloak = Carry("Cloak");
            cloak.GetPart<EquippablePart>().UsesSlots = "Back,Head";
            string Hint() => Rows(bench).Single(row => row.Command == Lacquer(cloak, 1)).Hint;
            Assert.That(Hint(), Does.Contain("auto-equipped").And.Contain("hits to your head"));
            Assert.True(InventorySystem.Equip(Actor, cloak));
            var body = Actor.GetPart<Body>();
            var back = body.GetPartsByType("Back").Single();
            var head = body.GetPartsByType("Head").Single();
            Assert.AreSame(cloak, back._Equipped);
            Assert.AreSame(cloak, head._Equipped);
            back.TargetWeight = 5;
            string both = Hint();
            Assert.That(both, Does.Contain("Worn here").And.Contain("head").And.Contain("back"));
            head.Abstract = true;
            Assert.That(Hint(), Does.Contain("hits to your back").And.Not.Contain("head"));
            foreach (var part in body.GetParts()) part.TargetWeight = 0;
            Assert.That(Hint(), Does.Contain("Coverage depends").And.Not.Contain("no normal hit location"));
        }

        [Test] public void LacquerCostsATierInResinAndAddsThatMuchArmorWornOrNot()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 4); Regard(18); Assert.True(InventorySystem.Equip(Actor, armor)); int before = armor.GetPart<ArmorPart>().AV;
            Assert.True(Rows(bench).Any(r => !r.IsDisabled && r.Display.Contains("tier 2")), string.Join(" / ", Rows(bench).Select(r => r.Display)));
            Assert.True(Act(bench, Lacquer(armor, 2)), string.Join("|", MessageLog.GetRecent(3)));
            Assert.AreEqual(2, Got("PitchpodResin"), "two resin spent for tier two"); Assert.AreEqual(2, Lacquered(armor).Tier); Assert.AreEqual(before + 2, armor.GetPart<ArmorPart>().AV, "worn: at once");
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "furniture", Kind = "PieceLacquered", Limit = 5 }).Records.Count);
        }

        [Test] public void AHigherTierThanTheRegardAllowsIsNotOffered_AndRefusedIfForced_Counter()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 4); Regard(8);
            Assert.False(Rows(bench).Any(r => r.Display.Contains("tier 2")), "regard 8 allows tier one only"); Assert.False(Act(bench, Lacquer(armor, 2))); Assert.AreEqual(4, Got("PitchpodResin")); Assert.Null(Lacquered(armor));
            Assert.False(Act(bench, Lacquer(armor, 5)), "no such tier"); Assert.False(Act(bench, Lacquer(armor, 0)));
        }

        [Test] public void TooLittleResinIsADisabledRowWithTheNumbers_AndSpendsNothing()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 1); Regard(28); var row = Rows(bench).Single(r => r.Display.Contains("tier 3") && r.Display.Contains("lacquer"));
            Assert.True(row.IsDisabled); Assert.AreEqual("short-resin", row.DisabledCode); StringAssert.Contains("3 pitchpod resin", row.DisabledReason); Assert.False(Act(bench, Lacquer(armor, 3))); Assert.AreEqual(1, Got("PitchpodResin"));
        }

        [Test] public void APieceTakesOneLacquerAndTwoTreatmentsAtMost_Counter()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 6); Regard(28);
            Assert.True(Act(bench, Lacquer(armor, 1))); Assert.False(Act(bench, Lacquer(armor, 1)), "already lacquered"); Assert.AreEqual(5, Got("PitchpodResin"), "the refused second lacquer cost nothing");
            var row = Rows(bench).First(r => r.IsDisabled && r.DisabledCode == "already"); StringAssert.Contains("lacquered already", row.DisabledReason);
        }

        [Test] public void APieceAlreadyHoldingTwoTreatmentsIsRefused_Counter()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 2); Regard(28);
            Assert.True(ItemEnhancing.Apply(armor, "EnhancementProofed")); Assert.True(ItemEnhancing.Apply(armor, "EnhancementSteeped")); Assert.AreEqual(2, ItemEnhancing.CountEnhancements(armor));
            var row = Rows(bench).First(r => r.Display.Contains("lacquer")); Assert.True(row.IsDisabled); Assert.AreEqual("slot-cap", row.DisabledCode); Assert.False(Act(bench, Lacquer(armor, 1))); Assert.AreEqual(2, Got("PitchpodResin"));
        }

        [Test] public void OnlyArmorTakesLacquer_ButAnythingWornOrWieldedTakesTheSign_Counter()
        {
            var bench = StandingBench(); var dagger = Carry("Dagger"); Give("PitchpodResin", 2); Give("GlowQuartz", 1); Regard(28);
            Assert.False(Rows(bench).Any(r => r.Display.Contains("lacquer") && r.Display.Contains("dagger")), "no lacquer row for a blade"); MessageLog.Clear(); Assert.False(Act(bench, Lacquer(dagger, 1)), "forced, still refused"); StringAssert.Contains("Only armor takes lacquer", string.Join(" ", MessageLog.GetRecent(3)), "and it says why"); Assert.AreEqual(2, Got("PitchpodResin"));
            Assert.True(Act(bench, Sign(dagger)), string.Join("|", MessageLog.GetRecent(3))); Assert.NotNull(Signed(dagger)); Assert.AreEqual(0, Got("GlowQuartz"));
        }

        // ── the sign ──

        [Test] public void TheSignCostsOneQuartzAndGivesFiveRegardOnlyWhileWorn()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("GlowQuartz", 2); Regard(10); int baseline = PlayerReputation.Get("BowerFolk");
            Assert.True(Act(bench, Sign(armor)), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(1, Got("GlowQuartz")); Assert.AreEqual("BowerFolk", Signed(armor).Faction); Assert.AreEqual(baseline, PlayerReputation.Get("BowerFolk"), "carried, not worn: no regard yet");
            Assert.True(InventorySystem.Equip(Actor, armor)); Assert.AreEqual(baseline + 5, PlayerReputation.Get("BowerFolk"), "worn: the Bower-Folk think better of you"); Assert.True(InventorySystem.UnequipItem(Actor, armor)); Assert.AreEqual(baseline, PlayerReputation.Get("BowerFolk"), "off: exactly reverted");
        }

        [Test] public void ASignSetOnAWornPieceWorksAtOnce_AndItsRegardMayRaiseTheNextTier()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("GlowQuartz", 1); Regard(36); Assert.True(InventorySystem.Equip(Actor, armor)); Assert.AreEqual(3, SettingBenchPart.TierCap(PlayerReputation.Get("BowerFolk")));
            Assert.True(Act(bench, Sign(armor))); Assert.AreEqual(41, PlayerReputation.Get("BowerFolk")); Assert.AreEqual(4, SettingBenchPart.TierCap(PlayerReputation.Get("BowerFolk")), "wearing the sign is what the top tier asks");
        }

        [Test] public void NoQuartzIsADisabledSignRowThatSaysSo_Counter()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Regard(10); var row = Rows(bench).Single(r => r.Display.Contains("Bower sign")); Assert.True(row.IsDisabled); Assert.AreEqual("short-quartz", row.DisabledCode); Assert.False(Act(bench, Sign(armor))); Assert.Null(Signed(armor));
        }

        // ── stacks and safety ──

        [Test] public void OneOfAStackOfGarmentsIsTreatedAndTheRestStayPlain()
        {
            var bench = StandingBench(); var a = Carry("LeatherArmor"); Carry("LeatherArmor"); Give("PitchpodResin", 1); Regard(8); var stack = Pack.Objects.First(o => o.BlueprintName == "LeatherArmor"); Assert.AreEqual(2, stack.GetPart<StackerPart>().StackCount);
            Assert.True(Act(bench, Lacquer(stack, 1)), string.Join("|", MessageLog.GetRecent(3))); var all = Pack.Objects.Where(o => o.BlueprintName == "LeatherArmor").ToList(); Assert.AreEqual(2, all.Count, "the treated one is its own item");
            Assert.AreEqual(1, all.Count(o => Lacquered(o) != null)); Assert.AreEqual(1, all.Single(o => Lacquered(o) == null).GetPart<StackerPart>().StackCount);
        }

        [Test] public void AnInterruptedSettingKeepsTheResinAndTheStackAndLeavesThePieceUntreated()
        {
            var bench = StandingBench(); var a = Carry("LeatherArmor"); Carry("LeatherArmor"); Give("PitchpodResin", 2); Regard(18); var stack = Pack.Objects.First(o => o.BlueprintName == "LeatherArmor"); string command = Lacquer(stack, 2); FailAfter();
            Assert.False(Act(bench, command)); Assert.AreEqual(2, Got("PitchpodResin")); Assert.AreEqual(2, stack.GetPart<StackerPart>().StackCount); Assert.True(Pack.Objects.All(o => Lacquered(o) == null));
        }

        [Test] public void AnInterruptedSettingOfASingleGarmentLeavesNoTreatmentAndTheWornArmorUnchanged()
        {
            var bench = StandingBench(); var armor = Carry("LeatherArmor"); Give("PitchpodResin", 2); Regard(18); Assert.True(InventorySystem.Equip(Actor, armor)); int av = armor.GetPart<ArmorPart>().AV; string command = Lacquer(armor, 2); FailAfter();
            Assert.False(Act(bench, command)); Assert.Null(Lacquered(armor), "no lacquer left on the worn piece"); Assert.AreEqual(av, armor.GetPart<ArmorPart>().AV, "and no armor value left over from the undone work"); Assert.AreEqual(2, Got("PitchpodResin"));
            var sword = Carry("Dagger"); Give("GlowQuartz", 1); string sign = Sign(sword); Assert.False(Act(bench, sign)); Assert.Null(Signed(sword)); Assert.AreEqual(1, Got("GlowQuartz"));
        }

        [Test] public void NothingIsOfferedFromAFar_Counter()
        {
            var bench = StandingBench(); Carry("LeatherArmor"); Give("PitchpodResin", 1); Regard(10); var me = Zone.GetEntityPosition(Actor); Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, me.x + 5, me.y)); Assert.IsEmpty(Rows(bench));
        }

        // ── the world side ──

        [Test] public void TheReaderSaysWhatItDoesAndHowWellTheSettersKnowYourEye()
        {
            var bench = StandingBench(); Regard(0); StringAssert.Contains("have not seen your eye", Read(bench)); Regard(18); StringAssert.Contains("tier 2", Read(bench)); Regard(100); StringAssert.Contains("highest tier", Read(bench));
        }

        [Test] public void TheShippedRowPlacesOneBenchInPosyAndTheBenchIsStatelessInTheSave()
        {
            InstallationRegistry.ResetForTests(); InstallationRegistry.LoadDefaults(); var spec = InstallationRegistry.All.Single(s => s.Id == "posy-setting-bench"); Assert.AreEqual("Posy", spec.Place); Assert.AreEqual(InstallationRegistry.WorksKind, spec.Kind);
            using (var scope = new HaulingContentScope())
            {
                Assert.IsEmpty(InstallationRegistry.Validate(scope.Factory)); scope.Seed(64); var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true); var zone = manager.GetZone(WorldMap.ToZoneID(5, 9, 0)); Assert.NotNull(zone);
                Assert.AreEqual(1, zone.GetReadOnlyEntities().Count(e => e.BlueprintName == "SettingBench"), "one bench in Posy"); Assert.AreEqual(1, zone.GetReadOnlyEntities().Count(e => e.BlueprintName == "SortingFrame"), "beside the one frame");
            }
            InstallationRegistry.ResetForTests(); Assert.NotNull(PartRoundTripHelper.RoundTripEntityViaTokenGraph(Factory.CreateEntity("SettingBench")).GetPart<SettingBenchPart>());
        }
    }
}
