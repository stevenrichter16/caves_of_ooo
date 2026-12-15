using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class AcidRinseTests : FiftyWorldFixture
    {
        [SetUp] public void Reveal() { foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true; }
        Entity Friend() { var e = Place("MarlbackScrabbler"); Assert.True(e.GetPart<BrainPart>().SetPartyLeader(Actor)); return e; }
        LiquidCoveredEffect Acid(Entity e, int amount = 21) { var c = new LiquidCoveredEffect("acid", amount); Assert.True(e.ApplyEffect(c)); return c; }
        string Pick(Entity water, Entity target) => Choice(water, "RinseAcid|", a => a.Command.Split('|')[8] == Id(target));
        bool Offered(Entity water) => Actions(water).Any(a => a.Command.StartsWith("RinseAcid|", StringComparison.Ordinal));
        sealed class Hook : Part
        {
            readonly string id; readonly Func<GameEvent, bool> callback;
            public Hook(string id, Func<GameEvent, bool> callback) { this.id = id; this.callback = callback; }
            public override bool HandleEvent(GameEvent e) => e.ID != id || callback(e);
        }
        sealed class ObserveCommitBeforeRinse : IInventoryCommand
        {
            readonly PerformInventoryActionCommand inner;
            readonly Action observer;
            public ObserveCommitBeforeRinse(Entity water, string command, Action observer)
            { inner = new PerformInventoryActionCommand(water, command); this.observer = observer; }
            public string Name => inner.Name;
            public InventoryValidationResult Validate(InventoryContext context) => inner.Validate(context);
            public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
            {
                typeof(InventoryTransaction).GetMethod("AfterCommit", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(transaction, new object[] { observer });
                return inner.Execute(context, transaction);
            }
        }
        static readonly string[] WaterHolders = {
            "Waterskin", "DrawgourdShell", "SunbladderShell", "RaingourdCup",
            "LiquidFlask", "WritingInkVial", "TonicFlask", "GreybladderCup"
        };

        Entity Water(string blueprint, int amount)
        {
            var holder = Carry(blueprint);
            if (holder.GetPart<WaterskinPart>() is WaterskinPart skin) skin.Charges = amount;
            else
            {
                var flask = holder.GetPart<LiquidVesselPart>();
                flask.Volume = amount;
                flask.LiquidId = amount == 0 ? "" : "water";
            }
            return holder;
        }

        [Test]
        public void SplitRinseUsesTheSameTwoExactMeasuresInEitherMenu(
            [ValueSource(nameof(WaterHolders))] string first, [ValueSource(nameof(WaterHolders))] string second)
        {
            var coat = Acid(Actor, 60);
            var a = Water(first, 1); var b = Water(second, 1); var brine = Flask(4, "brine");
            var left = Actions(a).Single(x => x.Name == "RinseAcid");
            var right = Actions(b).Single(x => x.Name == "RinseAcid");
            Assert.False(left.IsDisabled || right.IsDisabled);
            StringAssert.Contains("1 each", left.Display);
            StringAssert.Contains("20", left.Hint);
            var row = CellMenu(10, 10).Single(x => x.Name == "RinseAcid");
            Assert.AreEqual(row.Via == a ? left.Command : right.Command, row.Command);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(60, coat.Amount); Assert.AreEqual(1, Units(a)); Assert.AreEqual(1, Units(b));
            Assert.True(ChooseRow(row, 10, 10));
            Assert.AreEqual(0, Units(a)); Assert.AreEqual(0, Units(b)); Assert.AreEqual(4, Units(brine));
            foreach (var holder in new[] { a, b })
            {
                Assert.Contains(holder, Pack.Objects);
                if (holder.GetPart<LiquidVesselPart>() is LiquidVesselPart flask) Assert.AreEqual("", flask.LiquidId);
            }
            Assert.AreEqual(40, coat.Amount);
            Assert.AreEqual(1f, Actor.GetEffect<WetEffect>().Moisture);
            Assert.False(Act(row.Via, row.Command));
        }

        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(true, true)]
        public void RinseAnnouncesWetOnlyOnceTheWaterIsPaid(bool split, bool veto)
        {
            var target = Friend(); Acid(target, 17);
            var source = Skin(split ? 1 : 2);
            if (split) Flask(1);
            var command = Pick(source, target);
            if (veto) FailAfter();
            AsciiFxBus.Clear();
            try
            {
                Assert.AreEqual(!veto, Act(source, command));
                var requests = AsciiFxBus.Drain();
                try
                {
                    Assert.AreEqual(veto ? 0 : 1, requests.Count(r => r.Anchor == target
                        && r.Type == AsciiFxRequestType.EventText && r.Text == "Wet"));
                }
                finally { foreach (var request in requests) AsciiFxBus.Release(request); }
            }
            finally { AsciiFxBus.Clear(); }
        }

        [TestCase(true)] [TestCase(false)]
        public void RinseOnlyAtTheVisibleCompanionsActualCell(bool split)
        {
            var friend = Friend(); Acid(friend, 18);
            var first = Skin(split ? 1 : 2);
            if (split) Flask(1);
            Assert.False(CellMenu(10, 10).Any(a => a.Name == "RinseAcid"));
            var row = CellMenu(11, 10).Single(a => a.Name == "RinseAcid");
            Zone.GetCell(11, 10).IsVisible = false;
            Assert.False(CellMenu(11, 10).Any(a => a.Name == "RinseAcid"));
            Assert.False(Actions(first).Any(a => a.Name == "RinseAcid"));
            Assert.False(ChooseRow(row, 11, 10));
            Zone.GetCell(11, 10).IsVisible = true;
            Assert.True(Act(first, Pick(first, friend)));
            Assert.False(friend.HasEffect<LiquidCoveredEffect>());
            Assert.True(friend.HasEffect<WetEffect>()); Assert.False(Actor.HasEffect<WetEffect>());
        }

        [TestCase("capacity")] [TestCase("volume")] [TestCase("liquid")] [TestCase("substitute")]
        [TestCase("same")] [TestCase("wet veto")] [TestCase("late refill")] [TestCase("late brine")]
        public void SplitRinseNeverPaysFromASpareOrLosesTheOtherShare(string change)
        {
            var coat = Acid(Actor);
            var first = Skin(1); var second = Flask(1); string command = Pick(first, Actor);
            var spare = Flask(1); var other = second.GetPart<LiquidVesselPart>();
            if (change == "capacity") other.Capacity++;
            if (change == "volume") other.Volume++;
            if (change == "liquid") other.LiquidId = "brine";
            if (change == "substitute") (second.ID, spare.ID) = (spare.ID, second.ID);
            if (change == "same") command = command.Replace("|" + Id(second) + "|", "|" + Id(first) + "|");
            if (change == "wet veto") Actor.AddPart(new Hook("BeforeApplyEffect", e => false));
            if (change.StartsWith("late", StringComparison.Ordinal))
                Actor.AddPart(new Hook("AfterInventoryAction", e => {
                    other.Volume = 1; other.LiquidId = change == "late brine" ? "brine" : "water"; return true;
                }));
            Assert.False(Act(first, command));
            Assert.AreEqual(1, Units(first)); Assert.AreEqual(1, Units(spare));
            Assert.AreEqual(change == "late refill" || change == "volume" ? 2 : 1, Units(second));
            Assert.AreEqual(change == "liquid" || change == "late brine" ? "brine" : "water", other.LiquidId);
            Assert.AreEqual(21, coat.Amount); Assert.False(Actor.HasEffect<WetEffect>());
        }

        [Test] public void OneMeasureExplainsWhyRinsingIsBlockedAndNeverBorrowsFromAFullerVessel()
        {
            var a = Flask(1); Flask(1, "brine"); Skin(0);
            Assert.False(Actions(a).Any(x => x.Name == "RinseAcid"));
            Acid(Actor);
            var shortfall = Actions(a).Single(x => x.Name == "RinseAcid");
            Assert.True(shortfall.IsDisabled); StringAssert.Contains("1 more", shortfall.DisabledReason);
            Assert.AreEqual(shortfall.DisabledReason, CellMenu(10, 10).Single(x => x.Name == "RinseAcid").DisabledReason);
            var full = Skin(2);
            Assert.False(Offered(a));
            Assert.True(Act(full, Pick(full, Actor))); Assert.AreEqual(1, Units(a));
        }

        [Test] public void ExactSplitChoiceFromThreeSinglesKeepsTheUnselectedOne()
        {
            Acid(Actor); var selected = Flask(1); var leave = Skin(1); var use = Flask(1);
            use.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Rain" });
            var options = Actions(selected).Where(a => a.Name == "RinseAcid").ToArray();
            Assert.AreEqual(2, options.Length);
            var row = options.Single(a => a.Display.Contains("Rain"));
            Assert.True(Act(selected, row.Command));
            Assert.AreEqual(0, Units(selected)); Assert.AreEqual(0, Units(use)); Assert.AreEqual(1, Units(leave));
        }

        [Test] public void TransferDistinguishesThePartialReceiverFromEmptyAndMarkedOnes()
        {
            var source = Flask(1); var empty = Flask(0); var partial = Flask(1); var other = Flask(0);
            var marked = Flask(0); marked.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Camp" });
            var rows = Actions(source).Where(a => a.Name == "TransferWater").ToArray();
            Assert.AreEqual(4, rows.Length); Assert.AreEqual(4, rows.Select(a => a.Display).Distinct().Count());
            Assert.True(rows.Any(a => a.Display.Contains("Camp")));
            var pick = rows.Single(a => a.Display.Contains("1/12") && a.Display.Contains("2/12"));
            Assert.True(Act(source, pick.Command));
            Assert.AreEqual(2, Units(partial)); Assert.AreEqual(0, Units(source));
            Assert.AreEqual(0, Units(empty) + Units(other) + Units(marked));
        }

        [TestCase(false, 1)] [TestCase(false, 20)] [TestCase(false, 21)]
        [TestCase(true, 1)] [TestCase(true, 20)] [TestCase(true, 21)]
        public void ExactAcidIsReducedForTwoWaterAndTargetBecomesWet(bool flask, int amount)
        {
            var target = Friend(); var coat = Acid(target, amount); var water = flask ? Flask(2) : Skin(2);
            int hp = target.GetStatValue("Hitpoints");
            Assert.True(Act(water, Pick(water, target))); Assert.AreEqual(0, Units(water)); Assert.Contains(water, Pack.Objects);
            Assert.AreEqual(hp, target.GetStatValue("Hitpoints")); Assert.AreEqual(1f, target.GetEffect<WetEffect>().Moisture);
            if (amount <= 20) Assert.False(target.HasEffect<LiquidCoveredEffect>());
            else { Assert.AreSame(coat, target.GetEffect<LiquidCoveredEffect>()); Assert.AreEqual(1, coat.Amount); }
            if (flask) Assert.AreEqual("", water.GetPart<LiquidVesselPart>().LiquidId);
        }
        [Test] public void FullWetDoesNotPreventSelfRinseAndOtherConditionsRemain()
        {
            var coat = Acid(Actor); var wet = new WetEffect(1); var poison = new PoisonedEffect(); var burn = new BurningEffect();
            Assert.True(Actor.ApplyEffect(wet)); Assert.True(Actor.ApplyEffect(poison)); Assert.True(Actor.ApplyEffect(burn));
            float heat = Actor.GetPart<ThermalPart>().Temperature; var water = Skin(3);
            Assert.True(Act(water, Pick(water, Actor))); Assert.AreEqual(1, coat.Amount); Assert.AreEqual(1, Units(water));
            Assert.AreSame(wet, Actor.GetEffect<WetEffect>()); Assert.AreSame(poison, Actor.GetEffect<PoisonedEffect>());
            Assert.AreSame(burn, Actor.GetEffect<BurningEffect>()); Assert.AreEqual(heat, Actor.GetPart<ThermalPart>().Temperature);
        }
        [TestCase(0)] [TestCase(1)]
        public void InsufficientWaterOffersNoRinse(int amount) { Acid(Actor); Assert.False(Offered(Skin(amount))); }
        [Test] public void SelfRinseDoesNotRequireSeeingOnesOwnBody()
        {
            var coat = Acid(Actor); var water = Skin(2);
            Actor.GetPart<RenderPart>().Visible = false; Zone.GetEntityCell(Actor).IsVisible = false;
            Assert.True(Act(water, Pick(water, Actor))); Assert.AreEqual(0, Units(water)); Assert.AreEqual(1, coat.Amount);
        }
        [TestCase("oil")] [TestCase("brine")] [TestCase("bog-mire")]
        public void NonWaterNeverAdvertisesRinse(string liquid) { Acid(Actor); var f = Flask(3); f.GetPart<LiquidVesselPart>().LiquidId = liquid; Assert.False(Offered(f)); }
        [TestCase("outsider")] [TestCase("hostile")] [TestCase("hidden")] [TestCase("dead")] [TestCase("far")]
        public void IneligibleTargetsOfferNoRinse(string change)
        {
            var target = Friend(); Acid(target); var water = Skin(2);
            if (change == "outsider") target.GetPart<BrainPart>().SetPartyLeader(null);
            if (change == "hostile") target.GetPart<BrainPart>().SetPersonallyHostile(Actor);
            if (change == "hidden") Zone.GetCell(11, 10).IsVisible = false;
            if (change == "dead") target.GetStat("Hitpoints").BaseValue = 0;
            if (change == "far") Assert.True(Zone.MoveEntity(target, 14, 10));
            Assert.False(Offered(water));
        }
        [TestCase("amount")] [TestCase("kind")] [TestCase("source-id")] [TestCase("replacement")]
        [TestCase("moved")] [TestCase("hostile")] [TestCase("dead")]
        public void RetainedSelectionRejectsChangedAuthority(string change)
        {
            var target = Friend(); var coat = Acid(target); var water = Flask(3); string command = Pick(water, target);
            if (change == "amount") water.GetPart<LiquidVesselPart>().Volume = 2;
            if (change == "kind") water.GetPart<LiquidVesselPart>().LiquidId = "brine";
            if (change == "source-id") water.ID = Guid.NewGuid().ToString("N");
            if (change == "replacement") { Assert.True(target.RemoveEffect<LiquidCoveredEffect>()); coat = Acid(target); }
            if (change == "moved") Assert.True(Zone.MoveEntity(target, 10, 11));
            if (change == "hostile") target.GetPart<BrainPart>().SetPersonallyHostile(Actor);
            if (change == "dead") target.GetStat("Hitpoints").BaseValue = 0;
            int units = Units(water); Assert.False(Act(water, command)); Assert.AreEqual(units, Units(water));
            Assert.AreEqual(21, coat.Amount); Assert.False(target.HasEffect<WetEffect>());
        }
        [Test] public void WetVetoRestoresPaymentWithoutTouchingAcid()
        {
            var coat = Acid(Actor); var water = Skin(2); string command = Pick(water, Actor); int calls = 0;
            Actor.AddPart(new Hook("BeforeApplyEffect", e => { calls++; return false; }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls); Assert.AreEqual(2, Units(water));
            Assert.AreSame(coat, Actor.GetEffect<LiquidCoveredEffect>()); Assert.AreEqual(21, coat.Amount); Assert.False(Actor.HasEffect<WetEffect>());
        }
        [Test] public void WetVetoDoesNotDryAnExistingPartialWetEffect()
        {
            Acid(Actor); var wet = new WetEffect(.4f); Assert.True(Actor.ApplyEffect(wet)); var water = Skin(2);
            string command = Pick(water, Actor); int calls = 0;
            Actor.AddPart(new Hook("BeforeApplyEffect", e => { calls++; return false; }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls); Assert.AreEqual(.4f, wet.Moisture);
            Assert.AreEqual(2, Units(water)); Assert.AreSame(wet, Actor.GetEffect<WetEffect>());
        }
        [Test] public void BeforeActionVetoSpendsNothing()
        {
            var coat = Acid(Actor); var water = Skin(2); string command = Pick(water, Actor); int calls = 0;
            Actor.AddPart(new Hook("BeforeInventoryAction", e => { calls++; return false; }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls); Assert.AreEqual(2, Units(water));
            Assert.AreEqual(21, coat.Amount); Assert.False(Actor.HasEffect<WetEffect>());
        }
        [TestCase(false)] [TestCase(true)]
        public void FailedFinalCommitPreservesIndependentInjuryAndWaterLoss(bool flask)
        {
            var coat = Acid(Actor); var water = flask ? Flask(4) : Skin(3); int before = Units(water), hp = Actor.GetStatValue("Hitpoints");
            string command = Pick(water, Actor); int calls = 0;
            Actor.AddPart(new Hook("AfterInventoryAction", e => {
                calls++; Actor.GetStat("Hitpoints").BaseValue -= 3;
                if (flask) water.GetPart<LiquidVesselPart>().Volume--; else water.GetPart<WaterskinPart>().Charges--;
                return true;
            }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls); Assert.AreEqual(hp - 3, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(before - 1, Units(water)); Assert.AreEqual(21, coat.Amount); Assert.False(Actor.HasEffect<WetEffect>());
        }
        [TestCase(false)] [TestCase(true)]
        public void FailedRinseDoesNotRefundAVesselPartRehomedToAnotherItem(bool flask)
        {
            var coat = Acid(Actor); var water = flask ? Flask(4, "water", 10) : Skin(4, 10);
            var foreign = flask ? Flask(1, "water", 10) : Skin(1, 10);
            Part captured = flask ? (Part)water.GetPart<LiquidVesselPart>() : water.GetPart<WaterskinPart>();
            Part displaced = flask ? (Part)foreign.GetPart<LiquidVesselPart>() : foreign.GetPart<WaterskinPart>();
            string command = Pick(water, Actor); int calls = 0;
            Actor.AddPart(new Hook("AfterInventoryAction", e => {
                calls++; Assert.True(water.RemovePart(captured)); Assert.True(foreign.RemovePart(displaced));
                foreign.AddPart(captured);
                if (flask) { var vessel = (LiquidVesselPart)captured; vessel.Volume = 3; vessel.LiquidId = "water"; }
                else ((WaterskinPart)captured).Charges = 3;
                return true;
            }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls);
            Assert.AreSame(foreign, captured.ParentEntity); Assert.Contains(captured, foreign.Parts);
            Assert.False(water.Parts.Contains(captured)); Assert.AreEqual(3, Units(foreign), "Rollback cannot refund another item's independently acquired water.");
            Assert.AreEqual(21, coat.Amount); Assert.False(Actor.HasEffect<WetEffect>());
        }
        [Test] public void FailedRinseDoesNotDryOrExpireAWetEffectRehomedToAnotherActor()
        {
            var foreign = Friend(); var coat = Acid(Actor);
            // An expired but still attached Wet is a supported input that the rinse refreshes.
            var wet = new WetEffect(.4f) { Duration = 0 }; Assert.True(Actor.ApplyEffect(wet));
            var water = Skin(2); string command = Pick(water, Actor); int calls = 0;
            Actor.AddPart(new Hook("AfterInventoryAction", e => {
                calls++; Assert.True(Actor.GetPart<StatusEffectsPart>().RemoveEffect(wet));
                Assert.True(foreign.ApplyEffect(wet)); wet.Moisture = .8f; wet.Duration = Effect.DURATION_INDEFINITE;
                return true;
            }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls); Assert.AreEqual(2, Units(water));
            Assert.AreSame(foreign, wet.Owner); Assert.AreSame(wet, foreign.GetEffect<WetEffect>());
            Assert.AreEqual(.8f, wet.Moisture, .00001f); Assert.AreEqual(Effect.DURATION_INDEFINITE, wet.Duration);
            Assert.False(Actor.HasEffect<WetEffect>()); Assert.AreEqual(21, coat.Amount);
        }
        [Test] public void EarlierCommitObserverCannotMakeRinseReduceAnotherActorsAcidCoat()
        {
            var foreign = Friend(); var coat = Acid(Actor); var water = Skin(2);
            string command = Pick(water, Actor); int calls = 0;
            var result = InventorySystem.ExecuteCommand(new ObserveCommitBeforeRinse(water, command, () => {
                calls++; Assert.True(Actor.GetPart<StatusEffectsPart>().RemoveEffect(coat));
                Assert.True(foreign.ApplyEffect(coat));
            }), Actor, Zone);
            Assert.True(result.Success); Assert.AreEqual(1, calls); Assert.AreEqual(0, Units(water));
            Assert.AreSame(foreign, coat.Owner); Assert.AreSame(coat, foreign.GetEffect<LiquidCoveredEffect>());
            Assert.AreEqual(21, coat.Amount, "A committed rinse must not follow its former coating onto an unrelated recipient.");
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>()); Assert.AreEqual(1f, Actor.GetEffect<WetEffect>().Moisture);
        }
        [TestCase("replacement")] [TestCase("move")] [TestCase("hostile")] [TestCase("death")]
        public void FinalCallbackChangesRejectWithoutCleaningOrUndoingTheIndependentChange(string change)
        {
            var target = Friend(); var coat = Acid(target); var water = Skin(2); string command = Pick(water, target); int calls = 0;
            Actor.AddPart(new Hook("AfterInventoryAction", e => {
                calls++;
                if (change == "replacement") { Assert.True(target.RemoveEffect<LiquidCoveredEffect>()); coat = Acid(target); }
                if (change == "move") Assert.True(Zone.MoveEntity(target, 10, 11));
                if (change == "hostile") target.GetPart<BrainPart>().SetPersonallyHostile(Actor);
                if (change == "death") target.GetStat("Hitpoints").BaseValue = 0;
                return true;
            }));
            Assert.False(Act(water, command)); Assert.AreEqual(1, calls); Assert.AreEqual(2, Units(water));
            Assert.AreSame(coat, target.GetEffect<LiquidCoveredEffect>()); Assert.AreEqual(21, coat.Amount); Assert.False(target.HasEffect<WetEffect>());
            if (change == "death") Assert.AreEqual(0, target.GetStatValue("Hitpoints"));
            if (change == "move") Assert.AreEqual((10, 11), Zone.GetEntityPosition(target));
        }
        [Test] public void ReentrantRinseCannotSpendTheSameActionTwice()
        {
            var coat = Acid(Actor, 41); var water = Flask(6); string command = Pick(water, Actor); bool nested = true; int calls = 0;
            Actor.AddPart(new Hook("AfterInventoryAction", e => { if (++calls == 1) nested = Act(water, Pick(water, Actor)); return true; }));
            Assert.True(Act(water, command)); Assert.False(nested); Assert.AreEqual(4, Units(water)); Assert.AreEqual(21, coat.Amount);
        }
        [Test] public void RinseStateAndRemainingWaterRoundTripThroughRealSaveBodies()
        {
            Acid(Actor, 21); var water = Flask(4); Assert.True(Act(water, Pick(water, Actor)));
            using (var stream = new MemoryStream()) {
                var writer = new SaveWriter(stream); writer.WriteEntityReference(Actor); writer.WriteQueuedEntityBodies(); stream.Position = 0;
                var reader = new SaveReader(stream, Factory); var loaded = reader.ReadEntityReference(); reader.ReadEntityBodies();
                Assert.AreEqual(1, loaded.GetEffect<LiquidCoveredEffect>().Amount); Assert.AreEqual(1f, loaded.GetEffect<WetEffect>().Moisture);
                var saved = loaded.GetPart<InventoryPart>().Objects.Single(e => e.ID == water.ID).GetPart<LiquidVesselPart>();
                Assert.AreEqual(2, saved.Volume); Assert.AreEqual("water", saved.LiquidId);
            }
        }
    }
}
