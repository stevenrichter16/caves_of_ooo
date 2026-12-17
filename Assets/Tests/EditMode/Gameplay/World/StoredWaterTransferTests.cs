using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class StoredWaterTransferTests : FiftyWorldFixture
    {
        const string Prefix = "DrawStoredWater|";
        static readonly string[] Vessels =
        {
            "Waterskin", "DrawgourdShell", "SunbladderShell", "RaingourdCup",
            "LiquidFlask", "ClayFlask", "WritingInkVial", "TonicFlask", "GreybladderCup"
        };

        Entity Box(int x = 11, int y = 10)
        {
            var box = Place("CampBox", x, y);
            box.AddPart(new InstallablePart());
            box.AddPart(new InstallationMarkerPart { Origin = "Player", InstallationId = "player:" + box.ID, RetainZone = true });
            Zone.GetEntityCell(box).Explored = Zone.GetEntityCell(box).IsVisible = true;
            return box;
        }

        static int Capacity(Entity bottle) => bottle.GetPart<WaterskinPart>()?.Capacity ?? bottle.GetPart<LiquidVesselPart>().Capacity;
        static void Fill(Entity bottle, int units)
        {
            if (bottle.GetPart<WaterskinPart>() is { } skin) skin.Charges = units;
            else
            {
                var flask = bottle.GetPart<LiquidVesselPart>();
                flask.Volume = units;
                flask.LiquidId = units == 0 ? "" : "water";
            }
        }

        Entity Store(Entity box, string name = "LiquidFlask", int? amount = null)
        {
            var donor = Factory.CreateEntity(name);
            Fill(donor, amount ?? Capacity(donor));
            Assert.True(box.GetPart<ContainerPart>().AddItem(donor));
            return donor;
        }

        static void Mark(Entity item, string name) => item.AddPart(new StorageLabelPart
            { Mode = (int)StorageLabelMode.Text, Text = name });

        InventoryAction[] FromBox(Entity target) => Actions(target).Where(a => a.Command.StartsWith(Prefix, StringComparison.Ordinal)).ToArray();
        InventoryAction[] Top(Entity box) => WorldMenuLayout.Target(box, Zone.GetEntityCell(box), Actor).ToArray();

        [Test, Combinatorial]
        public void ExactVesselsTransferAtFullPackWeight([ValueSource(nameof(Vessels))] string source, [ValueSource(nameof(Vessels))] string destination)
        {
            var box = Box();
            var donor = Store(box, source);
            var receiver = Carry(destination);
            Fill(receiver, 0);
            int before = Units(donor), move = Math.Min(before, Capacity(receiver));
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var row = Top(box).Single(a => a.Command.StartsWith(Prefix, StringComparison.Ordinal));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreSame(receiver, row.Via);
            Assert.That(row.Display, Does.Contain(move + " water"));
            Assert.That(row.Hint, Does.Contain("pack").IgnoreCase.And.Contain("turn"));
            Assert.AreEqual(row.Command, Choice(receiver, Prefix));
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(before - move, Units(donor));
            if (before == move && donor.GetPart<LiquidVesselPart>() is { } drained) Assert.AreEqual("", drained.LiquidId);
            Assert.AreEqual(move, Units(receiver));
            if (receiver.GetPart<LiquidVesselPart>() is { } received) Assert.AreEqual("water", received.LiquidId);
            Assert.AreSame(donor, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(box, donor.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(Actor, receiver.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(Pack.MaxWeight, Pack.GetCarriedWeight());
            Assert.False(Act(receiver, row.Command));
        }

        [TestCase(11, 1)] [TestCase(0, 6)] [TestCase(10, 2)]
        public void TopUpOneExactVesselFromThePack(int level, int move)
        {
            var box = Box(9, 9);
            var donor = Store(box, amount: 6);
            var receiver = Flask(level);
            Mark(box, "Stores"); Mark(donor, "Spring"); Mark(receiver, "Road");
            var choice = FromBox(receiver).Single();
            Assert.That(choice.Display, Does.Contain("Stores").And.Contain("northwest").And.Contain("Spring").And.Contain(move + " water"));
            Assert.That(choice.Hint, Does.Contain("Road").And.Contain((move + level) + "/12").And.Contain((6 - move) + "/12"));
            Assert.True(Act(receiver, choice.Command));
            Assert.AreEqual(level + move, Units(receiver));
            Assert.AreEqual(6 - move, Units(donor));
            Assert.AreEqual("Spring", donor.GetPart<StorageLabelPart>().Text);
            Assert.AreEqual("Road", receiver.GetPart<StorageLabelPart>().Text);
            Assert.IsEmpty(FromBox(receiver));
        }

        [Test]
        public void PartialSkinCanFillFromBoxWithoutNoWaterMessage()
        {
            var box = Box();
            var source = Store(box);
            var skin = Skin(1);
            var actions = Actions(skin);
            Assert.False(actions.Any(a => a.DisabledCode == "no-water"));
            Assert.True(Act(skin, Choice(skin, Prefix)));
            Assert.AreEqual(3, Units(skin));
            Assert.AreEqual(10, Units(source));
        }

        [Test]
        public void SeparateCarriedAndStoredChoicesNeverAutoSelectAnotherSupply()
        {
            var box = Box();
            var first = Store(box);
            var second = Store(box);
            var other = Store(Box(9, 10));
            var carried = Flask(12);
            var receiver = Skin();
            var choices = FromBox(receiver);
            Assert.AreEqual(3, choices.Length);
            Assert.AreEqual(3, choices.Select(a => a.Display).Distinct().Count());
            Assert.That(Actions(carried).Any(a => a.Command.StartsWith("TransferWater|")));
            Assert.True(Top(box).Any(a => a.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Fill));
            var rows = WorldMenuLayout.Children(Zone.GetEntityCell(box), Actor, ToolGroups.Fill, box, false)
                .Where(a => a.Command.StartsWith(Prefix)).ToArray();
            Assert.AreEqual(2, rows.Length);
            Assert.AreNotEqual(rows[0].Display, rows[1].Display);
            Assert.True(ChooseRow(rows[1], 11, 10));
            Assert.AreEqual(21, Units(first) + Units(second));
            Assert.That(MessageLog.GetLast(), Does.Contain("liquid flask 2").And.Contain("9/12").And.Contain("east"));
            Assert.AreEqual(12, Units(other));
            Assert.AreEqual(12, Units(carried));
        }

        [TestCase("prior drain")] [TestCase("later drink")] [TestCase("later refill")] [TestCase("failed write")]
        public void ACompetingWriteKeepsItsOwnWaterDelta(string conflict)
        {
            var box = Box();
            var donor = Store(box, amount: 6);
            var receiver = Flask(1);
            var command = Choice(receiver, Prefix);
            var transaction = new InventoryTransaction();
            var apply = typeof(InventoryTransaction).GetMethod("ApplyAtCommit",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            void OnSettle(Action change) => apply.Invoke(transaction, new object[] { change, null });
            try
            {
                if (conflict == "prior drain") OnSettle(() => Fill(donor, 5));
                Assert.True(new PerformInventoryActionCommand(receiver, command)
                    .Execute(new InventoryContext(Actor, Zone), transaction).Success);
                if (conflict != "prior drain") OnSettle(() =>
                {
                    Assert.AreEqual(0, Units(donor));
                    Assert.AreEqual(7, Units(receiver));
                    if (conflict == "later drink") Fill(receiver, 6);
                    if (conflict == "later refill") Fill(donor, 1);
                    throw new InvalidOperationException("Later work was interrupted.");
                });
                Assert.Throws<InvalidOperationException>(() => transaction.Commit());
            }
            finally { transaction.Rollback(); }
            Assert.AreEqual(conflict == "prior drain" ? 5 : conflict == "later refill" ? 7 : 6, Units(donor));
            Assert.AreEqual(conflict == "later drink" ? 0 : 1, Units(receiver));
        }

        [Test]
        public void DistinguishesMatchingReceiversAndLeavesTheOtherAlone()
        {
            var box = Box();
            var donor = Store(box, amount: 4);
            var a = Flask(0);
            var b = Flask(0);
            var rows = WorldMenuLayout.Children(Zone.GetEntityCell(box), Actor, ToolGroups.Fill, box, false)
                .Where(row => row.Command.StartsWith(Prefix)).ToArray();
            Assert.AreEqual(2, rows.Length);
            Assert.AreNotEqual(rows[0].Display, rows[1].Display);
            Assert.False(Act(b, rows.Single(row => row.Via == a).Command));
            Assert.True(ChooseRow(rows.Single(row => row.Via == a), 11, 10));
            Assert.AreEqual(0, Units(b));
            Assert.AreEqual(4, Units(a));
            Assert.AreEqual(0, Units(donor));
        }

        [TestCase("lock")] [TestCase("far")] [TestCase("hidden")] [TestCase("hand over")]
        [TestCase("loan")] [TestCase("lent target")] [TestCase("reserved")] [TestCase("reserved box")]
        [TestCase("owner")] [TestCase("loaned box")] [TestCase("duplicate")] [TestCase("wrong liquid")]
        [TestCase("mixed target")] [TestCase("in pack basket")] [TestCase("full")] [TestCase("empty")]
        public void InaccessibleWaterNeverAppearsOrPays(string change)
        {
            var box = Box();
            var donor = Store(box);
            var receiver = Flask(1);
            var selected = Choice(receiver, Prefix);
            switch (change)
            {
                case "lock": box.GetPart<ContainerPart>().Locked = true; break;
                case "far": Assert.True(Zone.MoveEntity(box, 14, 10)); break;
                case "hidden": Zone.GetEntityCell(box).IsVisible = false; break;
                case "hand over": box.GetPart<InstallationMarkerPart>().Origin = "Town"; break;
                case "loan": donor.AddPart(new RentalPart()); break;
                case "lent target": receiver.AddPart(new RentalPart()); break;
                case "reserved": donor.AddPart(new LocalPorterReservationPart()); break;
                case "reserved box": box.AddPart(new LocalPorterReservationPart()); break;
                case "owner": donor.Properties["OwnerID"] = "Guest"; break;
                case "loaned box": box.AddPart(new RentalPart()); break;
                case "duplicate": Place("CampBox", 13, 11).GetPart<ContainerPart>().Contents.Add(donor); break;
                case "wrong liquid": donor.GetPart<LiquidVesselPart>().LiquidId = "oil"; break;
                case "mixed target": receiver.GetPart<LiquidVesselPart>().LiquidId = "oil"; break;
                case "in pack basket": Carry("CampBox").GetPart<ContainerPart>().Contents.Add(donor); break;
                case "full": Fill(receiver, 12); break;
                case "empty": Fill(donor, 0); break;
            }
            int before = Units(donor), into = Units(receiver);
            Assert.IsEmpty(FromBox(receiver));
            Assert.False(Act(receiver, selected));
            Assert.AreEqual(before, Units(donor));
            Assert.AreEqual(into, Units(receiver));
        }

        [TestCase("source")] [TestCase("target")] [TestCase("moved")] [TestCase("capacity")]
        [TestCase("label")] [TestCase("late veto")] [TestCase("late lock")] [TestCase("late drink")]
        public void ExactSelectionSurvivesNoSubstitutionOrLateVeto(string change)
        {
            var box = Box();
            var donor = Store(box, amount: 4);
            var receiver = Flask(1);
            var selected = Choice(receiver, Prefix);
            switch (change)
            {
                case "source": Fill(donor, 3); break;
                case "target": Fill(receiver, 2); break;
                case "moved": Assert.True(Zone.MoveEntity(box, 9, 10)); break;
                case "capacity": receiver.GetPart<LiquidVesselPart>().Capacity++; break;
                case "label": Mark(donor, "Soup"); break;
                case "late veto": FailAfter(); break;
                case "late lock": Actor.AddPart(new WorksiteBoxProcessingTests.After { Callback = () => box.GetPart<ContainerPart>().Locked = true }); break;
                case "late drink": Actor.AddPart(new WorksiteBoxProcessingTests.After { Callback = () => Fill(donor, 3) }); break;
            }
            Assert.False(Act(receiver, selected));
            Assert.AreEqual(change == "source" || change == "late drink" ? 3 : 4, Units(donor));
            Assert.AreEqual(change == "target" ? 2 : 1, Units(receiver));
        }
    }
}
