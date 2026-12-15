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

        AcidicEffect Corrode(Entity recipient, float strength = .95f)
        {
            var acid = new AcidicEffect(strength);
            Assert.True(recipient.ApplyEffect(acid));
            return acid;
        }

        [Test]
        public void DirectCorrosionUsesTheSelectedGlassOrSkinInEitherMenu(
            [ValueSource(nameof(WaterHolders))] string blueprint, [Values(false, true)] bool fromSquare)
        {
            var water = Water(blueprint, 2);
            var root = new RootedEffect(4);
            Assert.True(Actor.ApplyEffect(root));
            var acid = Corrode(Actor);
            var material = Actor.GetPart<MaterialPart>();
            int hp = Actor.GetStatValue("Hitpoints");
            float fuel = material.Combustibility;
            var hand = Actions(water).Single(a => a.Name == "RinseAcid");
            var row = CellMenu(10, 10).Single(a => a.Name == "RinseAcid");
            Assert.AreEqual(hand.Command, row.Command);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.That(hand.Hint, Does.Contain("corrosion").And.Contain("wet"));
            Assert.AreEqual(2, Units(water));
            Assert.AreSame(acid, Actor.GetEffect<AcidicEffect>());
            Assert.True(fromSquare ? ChooseRow(row, 10, 10) : Act(water, hand.Command));
            Assert.AreEqual(0, Units(water));
            CollectionAssert.Contains(Pack.Objects, water);
            Assert.False(Actor.HasEffect<AcidicEffect>());
            Assert.AreSame(root, Actor.GetEffect<RootedEffect>());
            Assert.AreEqual(1f, Actor.GetEffect<WetEffect>().Moisture);
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(fuel, material.Combustibility);
            Assert.False(Act(water, hand.Command));
        }

        [TestCase("Greatdew")] [TestCase("WineLeafSundew")]
        public void TwoCleanMeasuresRinseTheActualPlantEffectWithoutFreeingTheWalker(string blueprint)
        {
            var plant = Place(blueprint);
            plant.GetPart<GreatdewSnarePart>().GrabChance = 100;
            var a = Water("TonicFlask", 1);
            var b = Skin(1);
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.True(Actor.HasEffect<AcidicEffect>());
            var root = Actor.GetEffect<RootedEffect>();
            Assert.NotNull(root);
            var row = CellMenu(11, 10).Single(x => x.Name == "RinseAcid");
            Assert.That(row.Hint, Does.Contain("1 water").And.Contain("corrosion"));
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(0, Units(a) + Units(b));
            Assert.AreSame(root, Actor.GetEffect<RootedEffect>());
            Assert.IsFalse(Actor.HasEffect<AcidicEffect>());
            Assert.False(MovementSystem.TryMove(Actor, Zone, 1, 0));
        }

        [TestCase(null, 0)] [TestCase("acid", 1)] [TestCase("acid", 20)]
        [TestCase("acid", 21)] [TestCase("acid", 60)] [TestCase("oil", 25)] [TestCase("bog-mire", 12)]
        public void OneCompanionRinseDistinguishesLiquidFromCorrosion(string liquid, int units)
        {
            var other = Friend();
            var water = Skin(3);
            var coat = liquid == null ? null : new LiquidCoveredEffect(liquid, units);
            if (coat != null) Assert.True(other.ApplyEffect(coat));
            var poison = new PoisonedEffect();
            Assert.True(other.ApplyEffect(poison));
            Corrode(other, .2f);
            Assert.False(CellMenu(10, 10).Any(a => a.Name == "RinseAcid"));
            var row = CellMenu(11, 10).Single(a => a.Name == "RinseAcid");
            StringAssert.Contains("corrosion", row.Hint);
            if (liquid == "acid") StringAssert.Contains(Math.Min(20, units) + " of " + units, row.Hint);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(1, Units(water));
            Assert.False(other.HasEffect<AcidicEffect>());
            Assert.AreSame(poison, other.GetEffect<PoisonedEffect>());
            Assert.True(other.HasEffect<WetEffect>());
            Assert.False(Actor.HasEffect<WetEffect>());
            int expected = liquid == "acid" ? Math.Max(0, units - 20) : units;
            Assert.AreSame(expected == 0 ? null : coat, other.GetEffect<LiquidCoveredEffect>());
            if (expected > 0) Assert.AreEqual(expected, coat.Amount);
            water.GetPart<WaterskinPart>().Charges = 3;
            Assert.AreEqual(liquid == "acid" && units > 20, Offered(water));
        }

        [TestCase("before")] [TestCase("during")] [TestCase("veto")] [TestCase("moved")]
        [TestCase("strength")] [TestCase("duration")] [TestCase("lost")] [TestCase("new liquid")]
        [TestCase("new corrosion")] [TestCase("hidden")] [TestCase("hostile")]
        public void AChangedExposureCannotSpendEitherShareOrRemoveUnrelatedEffects(string change)
        {
            var companion = Friend();
            var a = Water("TonicFlask", 1); var b = Skin(1);
            var old = change == "new corrosion" ? null : Corrode(companion);
            var coating = change == "new liquid" ? null : Acid(companion, 21);
            var root = new RootedEffect(4);
            Assert.True(companion.ApplyEffect(root));
            string command = Pick(a, companion);
            if (change == "before") old.Corrosion = .35f;
            if (change == "hidden") Zone.GetEntityCell(companion).IsVisible = false;
            if (change == "hostile") companion.GetPart<BrainPart>().SetPersonallyHostile(Actor);
            if (change == "veto") companion.AddPart(new Hook("BeforeApplyEffect", e => false));
            Actor.AddPart(new Hook("AfterInventoryAction", e => {
                if (change == "during") { companion.RemoveEffect<AcidicEffect>(); old = Corrode(companion); }
                if (change == "lost") { companion.RemoveEffect<AcidicEffect>(); old = null; }
                if (change == "new liquid") coating = Acid(companion);
                if (change == "new corrosion") old = Corrode(companion);
                if (change == "strength") old.Corrosion = .2f;
                if (change == "duration") old.Duration = 2;
                if (change == "moved") Zone.MoveEntity(companion, 10, 11);
                return true;
            }));
            Assert.False(Act(a, command));
            Assert.AreEqual(1, Units(a)); Assert.AreEqual(1, Units(b));
            Assert.AreSame(old, companion.GetEffect<AcidicEffect>());
            Assert.AreSame(coating, companion.GetEffect<LiquidCoveredEffect>());
            if (coating != null) Assert.AreEqual(21, coating.Amount);
            Assert.AreSame(root, companion.GetEffect<RootedEffect>());
            Assert.False(companion.HasEffect<WetEffect>());
        }

        [TestCase("oil")] [TestCase("brine")] [TestCase("bog-mire")]
        public void CorrosionNeverBorrowsAnIneligibleSecondMeasure(string kind)
        {
            Corrode(Actor);
            var a = Skin(1); var b = Flask(2, kind);
            var blocked = Actions(a).Single(row => row.Name == "RinseAcid");
            Assert.True(blocked.IsDisabled);
            Assert.False(Offered(b));
            Assert.AreEqual(1, Units(a));
            Assert.AreEqual(2, b.GetPart<LiquidVesselPart>().Volume);
        }

        [TestCase(0f)] [TestCase(-1f)] [TestCase(1.1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void NoRinseOnInvalidDirectCorrosion(float strength)
        {
            Corrode(Actor).Corrosion = strength;
            Assert.False(Offered(Skin(2)));
        }

        [Test]
        public void NewCorrosionDuringCoatRemovalIsNotPartOfThePaidRinse()
        {
            var water = Skin(2);
            var coat = Acid(Actor, 18);
            Corrode(Actor);
            AcidicEffect replacement = null;
            Actor.AddPart(new Hook("EffectRemoved", e => {
                if (e.GetParameter<Effect>("Effect") == coat)
                {
                    Actor.RemoveEffect<AcidicEffect>();
                    replacement = Corrode(Actor);
                }
                return true;
            }));
            Assert.True(Act(water, Pick(water, Actor)));
            Assert.AreEqual(0, Units(water));
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            Assert.NotNull(replacement);
            Assert.AreSame(replacement, Actor.GetEffect<AcidicEffect>());
            StringAssert.Contains("corrosion changed", MessageLog.GetLast());
        }

        [Test] public void AnEarlierCommittedObserverMovingTheCorrosionCannotGrantAuthorityOverItsNewOwner()
        {
            var other = Friend(); var acid = Corrode(Actor); var coat = Acid(Actor); var water = Skin(2);
            var result = InventorySystem.ExecuteCommand(new ObserveCommitBeforeRinse(water, Pick(water, Actor), () => {
                Actor.GetPart<StatusEffectsPart>().RemoveEffect(acid);
                other.ApplyEffect(acid);
            }), Actor, Zone);
            Assert.True(result.Success);
            Assert.AreEqual(0, Units(water));
            Assert.AreSame(acid, other.GetEffect<AcidicEffect>());
            Assert.AreSame(other, acid.Owner);
            Assert.AreEqual(21, coat.Amount);
            StringAssert.Contains("changed", MessageLog.GetLast());
        }

        [TestCase(false)] [TestCase(true)]
        public void RinseLeavesHeldAndWetButNoDirectCorrosionThroughSave(bool mixed)
        {
            var water = Flask(4); if (mixed) Acid(Actor, 21);
            Corrode(Actor); Actor.ApplyEffect(new RootedEffect(4));
            Assert.True(Act(water, Pick(water, Actor)));
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream); writer.WriteEntityReference(Actor); writer.WriteQueuedEntityBodies(); stream.Position = 0;
            var reader = new SaveReader(stream, Factory); var loaded = reader.ReadEntityReference(); reader.ReadEntityBodies();
            Assert.AreEqual(4, loaded.GetEffect<RootedEffect>().Duration);
            Assert.AreEqual(1f, loaded.GetEffect<WetEffect>().Moisture);
            Assert.AreEqual(mixed ? 1 : 0, loaded.GetEffect<LiquidCoveredEffect>()?.Amount ?? 0);
            Assert.False(loaded.HasEffect<AcidicEffect>());
            var saved = loaded.GetPart<InventoryPart>().Objects.Single(e => e.ID == water.ID).GetPart<LiquidVesselPart>();
            Assert.AreEqual(2, saved.Volume); Assert.AreEqual("water", saved.LiquidId);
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
