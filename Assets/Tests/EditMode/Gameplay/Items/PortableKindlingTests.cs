using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class PortableKindlingTests : FiftySecondPreparationFixture
    {
        const string Prefix = "KindleFuel|";
        Entity Torch() { var t = Place("Torch"); Assert.True(Act(t, "ExtinguishTorch")); return t; }
        Entity Hearth(int fuel = 10) { var h = Place("CampHearth"); h.GetPart<PhysicsPart>().Takeable = false; h.GetPart<FuelPart>().FuelMass = fuel; return h; }
        Entity Moss(int n = 1) { var m = Carry("FireMoss"); m.GetPart<StackerPart>().StackCount = n; return m; }
        string Quote(Entity target) => Choice(target, Prefix);

        InventoryAction[] Coals(Entity item) => Actions(item).Where(a => a.Name == "LightCoals").ToArray();

        Entity PairedTorch()
        {
            var pair = Carry("Torch");
            Carry("Torch");
            Assert.AreEqual(2, pair.GetPart<StackerPart>().StackCount);
            return pair;
        }

        [Test]
        public void OnlyTheTorchCurrentlyStacksAmongControlledFlames()
        {
            var lights = Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("TorchLight")).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Torch", "WickrushCandle" }, lights.Select(b => b.Name));
            CollectionAssert.AreEquivalent(new[] { "Torch" }, lights.Where(b => b.Parts.ContainsKey("Stacker")).Select(b => b.Name));
        }

        [Test]
        public void ACarriedPairCanLendFlameWithoutSplittingOrBurningBoth(
            [Values("FieldCampfire", "CampHearth", "SpreadCookingCoals", "Campfire")] string blueprint, [Values] bool fromPack)
        {
            var fire = DousedFire(blueprint);
            var pair = PairedTorch();
            var moss = Moss(3);
            float fuel = pair.GetPart<FuelPart>().FuelMass;
            var packRow = Coals(pair).Single();
            var worldRow = WorldMenuLayout.Children(Zone.GetEntityCell(fire), Actor, ToolGroups.Ignite, fire, false)
                .Single(a => a.Command.StartsWith("KindleFrom|"));
            StringAssert.Contains("No extra fuel", worldRow.Hint);
            Assert.AreEqual(worldRow.Hint, packRow.Hint);
            Assert.False(Actions(pair).Any(a => a.Command.StartsWith("TouchTorch|")), "Spending fuel still needs one torch");
            Assert.True(Act(fromPack ? pair : fire, (fromPack ? packRow : worldRow).Command));
            Assert.True(fire.GetPart<ThermalPart>().IsAflame);
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreSame(pair, Pack.Objects.Single(i => i.BlueprintName == "Torch"));
            Assert.AreEqual(2, pair.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(fuel, pair.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(3, moss.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void ReplacingTheLightDuringTransferCancelsTheFire()
        {
            var fire = DousedFire("FieldCampfire");
            var pair = PairedTorch();
            string command = Coals(pair).Single().Command;
            Actor.AddPart(new KindlingCallbackPart { Callback = () =>
            {
                pair.RemovePart(pair.GetPart<LightSourcePart>());
                pair.AddPart(new LightSourcePart { Enabled = true });
            } });
            Assert.False(Act(pair, command));
            Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(2, pair.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void AStackCanLightOneLooseTorchWithoutChangingTheSource()
        {
            var dark = Torch();
            var pair = PairedTorch();
            var row = Actions(dark).Single(a => a.Command.StartsWith("LightTorch|"));
            Assert.True(Act(dark, row.Command));
            Assert.True(dark.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(2, pair.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void AChangedPairDoesNotSpendAnotherSourceOrCommitHeat(
            [Values("split", "empty", "over", "removed", "reserved", "wet", "frozen", "off", "other-id", "alias")] string change,
            [Values] bool late)
        {
            var fire = DousedFire("FieldCampfire");
            var pair = PairedTorch();
            var moss = Moss(2);
            var stack = pair.GetPart<StackerPart>();
            string command = Coals(pair).Single().Command;
            void Change()
            {
                switch (change)
                {
                    case "split": stack.StackCount = 1; break;
                    case "empty": stack.StackCount = 0; break;
                    case "over": stack.StackCount = stack.MaxStack + 1; break;
                    case "removed": Pack.RemoveObject(pair); break;
                    case "reserved": pair.AddPart(new LocalPorterReservationPart()); break;
                    case "wet": pair.ForceApplyEffect(new WetEffect(.99f)); break;
                    case "frozen": pair.ForceApplyEffect(new FrozenEffect(1)); break;
                    case "off": pair.GetPart<LightSourcePart>().Enabled = false; break;
                    case "other-id": pair.ID += "-changed"; break;
                    case "alias": moss.ID = pair.ID; break;
                }
            }
            if (late) Actor.AddPart(new KindlingCallbackPart { Callback = Change });
            else Change();
            Assert.False(Act(pair, command));
            Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(2, moss.GetPart<StackerPart>().StackCount);
        }

        [Test, Combinatorial]
        public void PackCanLightTheSameDampCoalsWithTheExactSelectedSupply(
            [Values("FieldCampfire", "CampHearth", "SpreadCookingCoals", "Campfire")] string blueprint,
            [Values("FireMoss", "FlintStriker", "Torch", "equipped")] string kind)
        {
            var fire = DousedFire(blueprint);
            var moss = Moss(2);
            var flint = Carry("FlintStriker");
            var torch = Carry("Torch");
            if (kind == "equipped") Assert.True(InventorySystem.Equip(Actor, torch));
            int strikes = flint.GetPart<FlintStrikerPart>().Strikes;
            float fuel = torch.GetPart<FuelPart>().FuelMass;
            var chosen = kind == "FireMoss" ? moss : kind == "FlintStriker" ? flint : torch;
            var row = Coals(chosen).Single();
            StringAssert.Contains("light coals", row.Display);
            StringAssert.Contains("east", row.Display);
            StringAssert.Contains("cooking", row.Hint);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            var children = WorldMenuLayout.Children(Zone.GetEntityCell(fire), Actor, ToolGroups.Ignite, fire, false);
            Assert.AreEqual(3, children.Count(a => a.Name == "KindleWith"));
            Assert.False(children.Any(a => a.Name == "LightCoals"));
            Assert.True(Act(chosen, row.Command));
            Assert.AreEqual(kind == "FireMoss" ? 1 : 2, PackCount("FireMoss"));
            Assert.AreEqual(strikes - (kind == "FlintStriker" ? 1 : 0), flint.GetPart<FlintStrikerPart>().Strikes);
            Assert.AreEqual(fuel, torch.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.True(fire.GetPart<ThermalPart>().IsAflame);
            Assert.False(fire.HasEffect<BurningEffect>());
            Assert.IsEmpty(Coals(chosen));
        }

        [TestCase("FieldCampfire", false)] [TestCase("CampHearth", true)]
        [TestCase("SpreadCookingCoals", true)] [TestCase("Campfire", false)]
        public void WickrushCandleSharesTheTorchRuleOnlyOnceItIsLit(string blueprint, bool equipped)
        {
            var fire = DousedFire(blueprint);
            var candle = Carry("WickrushCandle");
            if (equipped) Assert.True(InventorySystem.Equip(Actor, candle));
            Assert.IsEmpty(Coals(candle));
            candle.GetPart<ThermalPart>().Temperature = 450;
            candle.GetPart<LightSourcePart>().Enabled = true;
            var row = Coals(candle).Single();
            StringAssert.Contains("wickrush candle", row.Hint);
            float before = candle.GetPart<FuelPart>().FuelMass;
            Assert.True(Act(candle, row.Command));
            Assert.AreEqual(before, candle.GetPart<FuelPart>().FuelMass);
            Assert.True(fire.GetPart<ThermalPart>().IsAflame);
            Assert.False(fire.HasEffect<BurningEffect>());
        }

        [Test]
        public void PackPicksOneHearthAndOneStrikerEvenWithFreeHeatNearby()
        {
            var east = DousedFire("FieldCampfire");
            var south = Place("FieldCampfire", 10, 11);
            south.GetPart<FuelPart>().FuelMass = 12;
            south.GetPart<ThermalPart>().Temperature = 25;
            Place("Campfire", 9, 10);
            var first = Carry("FlintStriker");
            var second = Carry("FlintStriker");
            first.GetPart<FlintStrikerPart>().Strikes = 3;
            second.GetPart<FlintStrikerPart>().Strikes = 8;
            var rows = Coals(second);
            Assert.AreEqual(2, rows.Length);
            var choice = rows.Single(a => a.Display.Contains("south"));
            Assert.False(Act(first, choice.Command));
            Assert.True(Act(second, choice.Command));
            Assert.AreEqual(3, first.GetPart<FlintStrikerPart>().Strikes);
            Assert.AreEqual(7, second.GetPart<FlintStrikerPart>().Strikes);
            Assert.False(east.GetPart<ThermalPart>().IsAflame);
            Assert.True(south.GetPart<ThermalPart>().IsAflame);
        }

        [TestCase("hidden")] [TestCase("empty")] [TestCase("moved")] [TestCase("removed")]
        [TestCase("soaked")] [TestCase("walk")] [TestCase("veto")] [TestCase("concealed late")]
        public void PackCoalsRefuseChangedContextAndKeepTheMoss(string change)
        {
            var fire = DousedFire("FieldCampfire");
            var moss = Moss();
            var row = Coals(moss).Single();
            var cell = Zone.GetEntityCell(fire);
            if (change == "hidden") cell.IsVisible = false;
            if (change == "empty") fire.GetPart<FuelPart>().FuelMass = 0;
            if (change == "moved") { Zone.RemoveEntity(fire); Assert.True(Zone.AddEntity(fire, 10, 11)); }
            if (change == "removed") Zone.RemoveEntity(fire);
            if (change == "soaked") Assert.True(moss.ApplyEffect(new WetEffect(.99f)));
            if (change == "walk") { Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 11, 11)); }
            if (change == "veto") FailAfter();
            if (change == "concealed late") Actor.AddPart(new KindlingCallbackPart { Callback = () => cell.IsVisible = false });
            if (change is "hidden" or "empty" or "removed" or "soaked") Assert.IsEmpty(Coals(moss));
            Assert.False(Act(moss, row.Command));
            Assert.AreSame(moss, Packed("FireMoss"));
            Assert.AreEqual(1, PackCount("FireMoss"));
            Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
        }

        [Test]
        public void PackWillNotSwitchToAnotherTorchOrSpendTheLastStrikeTwice()
        {
            var fire = DousedFire("FieldCampfire");
            var other = Carry("Torch");
            Assert.True(InventorySystem.Equip(Actor, other));
            var selected = Carry("Torch");
            var quote = Coals(selected).Single().Command;
            Assert.False(Act(other, quote));
            Assert.True(Act(selected, "ExtinguishTorch"));
            Assert.IsEmpty(Coals(selected));
            Assert.False(Act(selected, quote));
            var striker = Carry("FlintStriker");
            var flint = striker.GetPart<FlintStrikerPart>();
            flint.Strikes = 1;
            quote = Coals(striker).Single().Command;
            flint.Strikes = 0;
            Assert.IsEmpty(Coals(striker));
            Assert.False(Act(striker, quote));
            Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
        }

        [Test]
        public void LosingTheSelectedFlameLateKeepsTheOtherTorchAndTheExternalChange()
        {
            var fire = DousedFire("CampHearth");
            var other = Carry("Torch");
            Assert.True(InventorySystem.Equip(Actor, other));
            var selected = Carry("Torch");
            string command = Coals(selected).Single().Command;
            int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new KindlingCallbackPart { Callback = () =>
            {
                Actor.GetStat("Hitpoints").Penalty += 2;
                selected.GetPart<ThermalPart>().Temperature = 25;
                selected.GetPart<LightSourcePart>().Enabled = false;
            } });
            Assert.False(Act(selected, command));
            Assert.AreEqual(hp - 2, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
            Assert.False(selected.GetPart<LightSourcePart>().Enabled);
            Assert.IsEmpty(Coals(selected));
            Assert.AreEqual(1, Coals(other).Length);
        }
        [TestCase(1)] [TestCase(3)] public void TorchSpendsExactlyOneMossAndAddsNoFuel(int count)
        {
            var t = Torch(); var m = Moss(count); float fuel = t.GetPart<FuelPart>().FuelMass;
            Assert.True(Act(t, Quote(t))); Assert.AreEqual(count - 1, PackCount("FireMoss"));
            Assert.True(t.GetPart<LightSourcePart>().Enabled); Assert.True(t.GetPart<TorchLightPart>().ControlledFlameActive);
            Assert.AreEqual(fuel, t.GetPart<FuelPart>().FuelMass);
        }
        [Test] public void HearthUsesTheSameMaterialAndCanCookWithItsOwnFuel()
        {
            var h = Hearth(); Moss(2); var meat = Carry("RawMeat");
            Assert.True(Act(h, Quote(h))); Assert.AreEqual(1, PackCount("FireMoss")); Assert.AreEqual(10, h.GetPart<FuelPart>().FuelMass);
            Assert.True(h.GetPart<ThermalPart>().IsAflame); Assert.True(Actions(h).Any(a => a.Command.Contains("Cook")) || Actions(meat).Any(a => a.Command.Contains("Cook")), "Real existing cooking must become available.");
        }
        Entity DousedFire(string blueprint)
        {
            var fire = Place(blueprint);
            // The glade opts its otherwise permanent campfire into finite cooking.
            if (blueprint == "Campfire") fire.GetPart<CampfirePart>().FiniteCooking = true;
            fire.GetPart<PhysicsPart>().Takeable = false;
            fire.GetPart<FuelPart>().FuelMass = 10;
            fire.GetPart<ThermalPart>().Temperature = 25;
            var cell = Zone.GetEntityCell(fire);
            cell.IsVisible = cell.Explored = true;
            Assert.True(fire.ApplyEffect(new WetEffect(.99f)));
            return fire;
        }

        [Test, Combinatorial]
        public void DousedCookingFireKeepsEveryDeliberateSourceAndChargesOnlyTheChosenOne(
            [Values("FieldCampfire", "CampHearth", "SpreadCookingCoals", "Campfire")] string blueprint,
            [Values("flame", "flint", "moss", "torch")] string source)
        {
            var fire = DousedFire(blueprint);
            var flame = Place("Campfire", 9, 10);
            var near = Zone.GetEntityCell(flame);
            near.IsVisible = near.Explored = true;
            var flint = Carry("FlintStriker");
            var torch = Carry("Torch");
            var moss = Moss(2);
            int strikes = flint.GetPart<FlintStrikerPart>().Strikes;
            var meat = Carry("RawMeat");
            var wet = fire.GetEffect<WetEffect>();
            float moisture = wet.Moisture;
            var choices = WorldMenuLayout.Children(Zone.GetEntityCell(fire), Actor, ToolGroups.Ignite, fire, false)
                .Where(a => a.Name == "KindleWith").ToArray();
            Assert.AreEqual(4, choices.Length);
            var chosen = source switch { "moss" => moss, "flint" => flint, "torch" => torch, _ => flame };
            var row = choices.Single(a => a.Command.Split('|')[5] == Uri.EscapeDataString(chosen.ID));
            StringAssert.Contains("damp coals for cooking", row.Hint);
            if (source == "flint") StringAssert.Contains($"Uses one strike. {strikes} left.", row.Hint);
            if (source == "flame") StringAssert.Contains("nearby flame", row.Hint);
            MessageLog.Clear();
            Assert.True(ChooseRow(row, 11, 10));
            if (source == "flame") CollectionAssert.Contains(MessageLog.GetRecent(3), "You light the coals from the nearby campfire.");
            if (source == "flint") CollectionAssert.Contains(MessageLog.GetRecent(3), $"You light the coals with the flint striker. {strikes - 1} strikes left.");
            if (source == "torch") CollectionAssert.Contains(MessageLog.GetRecent(3), "You light the coals from your torch.");
            Assert.AreEqual(strikes - (source == "flint" ? 1 : 0), flint.GetPart<FlintStrikerPart>().Strikes);
            Assert.AreEqual(source == "moss" ? 1 : 2, PackCount("FireMoss"));
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreSame(wet, fire.GetEffect<WetEffect>());
            Assert.AreEqual(moisture, wet.Moisture, "Only a heat tick should dry the target.");
            Assert.False(fire.HasEffect<BurningEffect>());
            Assert.True(fire.GetPart<ThermalPart>().IsAflame);
            Assert.True(Actions(fire).Any(a => a.Command.Contains("Cook")) || Actions(meat).Any(a => a.Command.Contains("Cook")));
        }

        [TestCase("pay")] [TestCase("veto")] [TestCase("wet moss")] [TestCase("empty")] [TestCase("invalid")]
        public void OneDryMossCanRestartDousedCoalsAndRechecksBeforeSpending(string change)
        {
            var fire = DousedFire("FieldCampfire");
            var moss = Moss(2);
            string quote = Quote(fire);
            if (change == "veto") FailAfter();
            if (change == "wet moss") Assert.True(moss.ApplyEffect(new WetEffect(.9f)));
            if (change == "empty") fire.GetPart<FuelPart>().FuelMass = 0;
            if (change == "invalid") fire.GetEffect<WetEffect>().Moisture = float.NaN;
            Assert.AreEqual(change == "pay", Act(fire, quote));
            Assert.AreEqual(change == "pay" ? 1 : 2, PackCount("FireMoss"));
            Assert.AreEqual(change == "pay" ? 450 : 25, fire.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(change == "empty" ? 0 : 10, fire.GetPart<FuelPart>().FuelMass);
            Assert.True(fire.HasEffect<WetEffect>());
        }

        [TestCase("torch")] [TestCase("infinite")] [TestCase("out of range")] [TestCase("frozen")]
        public void WetCoalsExceptionDoesNotAllowInvalidTargetsOrWetTorches(string kind)
        {
            var target = kind == "torch" ? Torch() : DousedFire("Campfire");
            if (kind == "torch") Assert.True(target.ApplyEffect(new WetEffect(.99f)));
            if (kind == "infinite") target.GetPart<CampfirePart>().FiniteCooking = false;
            if (kind == "out of range") target.GetEffect<WetEffect>().Moisture = 1.01f;
            if (kind == "frozen") Assert.True(target.ApplyEffect(new FrozenEffect(1)));
            Moss(2);
            Assert.False(Actions(target).Any(a => a.Command.StartsWith(Prefix)));
            Assert.AreEqual(2, PackCount("FireMoss"));
        }

        [Test] public void FuelLessHearthAndTorchDoNotOfferOrSpendKindling()
        {
            Moss(2); var h = Hearth(0); var t = Torch(); t.GetPart<FuelPart>().FuelMass = 0;
            Assert.False(Actions(h).Any(a => a.Command.StartsWith(Prefix))); Assert.False(Actions(t).Any(a => a.Command.StartsWith(Prefix))); Assert.AreEqual(2, PackCount("FireMoss"));
        }
        [TestCase("flame")] [TestCase("flint")] public void ExistingPreferredSourceKeepsMoss(string source)
        {
            var t = Torch(); Moss(2); if (source == "flame") Place("Campfire", 9, 10); else Carry("FlintStriker");
            Assert.False(Actions(t).Any(a => a.Command.StartsWith(Prefix))); Assert.True(Act(t, "LightTorch")); Assert.AreEqual(2, PackCount("FireMoss"));
        }
        [Test]
        public void TheReceiptNamesTheLightThatActuallyChanged(
            [Values("Torch", "WickrushCandle")] string blueprint,
            [Values("flame", "flint", "moss")] string source)
        {
            var target = blueprint == "Torch" ? Torch() : Place(blueprint);
            string name = blueprint == "Torch" ? "torch" : "wickrush candle";
            var fuel = target.GetPart<FuelPart>();
            float before = fuel.FuelMass;
            Moss(2);
            if (source == "flame") Place("Campfire", 9, 10);
            if (source == "flint") Carry("FlintStriker");
            var light = Actions(target).Single(a => a.Name == (source == "moss" ? "KindleFuel" : "Light") && !a.IsDisabled);
            StringAssert.Contains(name, light.Display);
            MessageLog.Clear();
            Assert.True(Act(target, light.Command));
            Assert.True(target.GetPart<TorchLightPart>().ControlledFlameActive);
            Assert.AreEqual(source == "moss" ? 1 : 2, PackCount("FireMoss"));
            Assert.AreEqual(before, fuel.FuelMass);
            string result = source == "moss" ? "You spend one fire-moss to light the " : "You light the ";
            Assert.That(MessageLog.GetRecent(4).Any(text => text.StartsWith(result + name + ".")), string.Join(" / ", MessageLog.GetRecent(4)));
            Assert.True(Act(target, "ExtinguishTorch"));
            CollectionAssert.Contains(MessageLog.GetRecent(3), $"You extinguish the {name}.");
            Assert.False(target.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(before, fuel.FuelMass);
        }

        [Test]
        public void AColdCandleKeepsItsMarkAndCannotAnnounceAnUnpaidFlame()
        {
            var candle = Place("WickrushCandle");
            candle.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Garden" });
            var moss = Moss(1);
            var offered = Actions(candle).Single(a => a.Name == "KindleFuel");
            StringAssert.Contains("wickrush candle [Garden]", offered.Display);
            Assert.True(Pack.RemoveObject(moss));
            MessageLog.Clear();
            Assert.False(Act(candle, offered.Command));
            Assert.False(candle.GetPart<LightSourcePart>().Enabled);
            Assert.False(MessageLog.GetRecent(6).Any(m => m.StartsWith("You spend one fire-moss")));
            Moss(1);
            Assert.True(Act(candle, Quote(candle)));
            Assert.True(MessageLog.GetRecent(3).Any(m => m.Contains("wickrush candle [Garden]")));
            Assert.True(Act(candle, "ExtinguishTorch"));
            CollectionAssert.Contains(MessageLog.GetRecent(3), "You extinguish the wickrush candle [Garden].");
        }

        [Test] public void WornFlintDoesNotHideMossFallback()
        { var t = Torch(); Carry("FlintStriker").GetPart<FlintStrikerPart>().Strikes = 0; Moss(); Assert.True(Act(t, Quote(t))); }
        [Test] public void UnquotedLegacyCommandsCannotSpendMoss()
        { var t = Torch(); var h = Hearth(); Moss(2); Assert.False(Act(t, "LightTorch")); Assert.False(Act(h, "RelightCookingFire")); Assert.AreEqual(2, PackCount("FireMoss")); }
        [Test] public void PreviewNamesTheOneItemCostAndReadingIsFree()
        {
            var t = Torch(); Moss(3); int tick = Clock.TickCount;
            for (int i = 0; i < 3; i++) { var row = Actions(t).Single(a => a.Command.StartsWith(Prefix)); StringAssert.Contains("1 fire-moss", row.Display); }
            StringAssert.Contains("torch", ItemTacticalUseDescription.Describe(Packed("FireMoss"))); Assert.AreEqual(3, PackCount("FireMoss")); Assert.AreEqual(tick, Clock.TickCount);
        }
        [TestCase("wet")] [TestCase("frozen")] [TestCase("ground")] [TestCase("foreign")] [TestCase("zero")] [TestCase("duplicate")]
        public void UnavailableSourceOffersNoKindling(string state)
        {
            var t = Torch(); var m = Moss();
            if (state == "wet") m.ApplyEffect(new WetEffect(.36f));
            if (state == "frozen") { m.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" }); Assert.True(m.ApplyEffect(new FrozenEffect(1))); }
            if (state == "ground") { Pack.RemoveObject(m); Assert.True(Zone.AddEntity(m, 10, 10)); }
            if (state == "foreign") m.GetPart<PhysicsPart>().InInventory = Factory.CreateEntity("Player");
            if (state == "zero") m.GetPart<StackerPart>().StackCount = 0;
            if (state == "duplicate") m.AddPart(new StackerPart());
            Assert.False(Actions(t).Any(a => a.Command.StartsWith(Prefix))); Assert.False(t.GetPart<LightSourcePart>().Enabled);
        }
        [TestCase("count")] [TestCase("source")] [TestCase("move")] [TestCase("fuel")] [TestCase("preferred")]
        public void RetainedQuoteRefusesChangedSelectionWithoutSubstitution(string state)
        {
            var t = Torch(); var m = Moss(2); string q = Quote(t);
            if (state == "count") m.GetPart<StackerPart>().StackCount = 3;
            if (state == "source") { Pack.RemoveObject(m); Moss(2); }
            if (state == "move") { Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 10, 11)); }
            if (state == "fuel") t.GetPart<FuelPart>().FuelMass = 0;
            if (state == "preferred") Carry("FlintStriker");
            Assert.False(Act(t, q)); Assert.False(t.GetPart<LightSourcePart>().Enabled); Assert.AreEqual(state == "count" ? 3 : 2, PackCount("FireMoss"));
        }
        [TestCase(1)] [TestCase(3)] public void OuterFailureRestoresOnlyItsMossAndLight(int count)
        {
            var t = Torch(); Moss(count); string q = Quote(t); float temperature = t.GetPart<ThermalPart>().Temperature;
            FailAfter(); Assert.False(Act(t, q)); Assert.AreEqual(count, PackCount("FireMoss")); Assert.False(t.GetPart<LightSourcePart>().Enabled); Assert.AreEqual(temperature, t.GetPart<ThermalPart>().Temperature);
        }
        [Test] public void CommitCallbackCannotDetachTargetAndRefundUnrelatedInjury()
        {
            var t = Torch(); Moss(); string q = Quote(t); var heat = t.GetPart<ThermalPart>(); int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new KindlingCallbackPart { Callback = () => { Actor.GetStat("Hitpoints").Penalty += 2; t.RemovePart(heat); } });
            Assert.False(Act(t, q)); Assert.AreEqual(1, PackCount("FireMoss")); Assert.AreEqual(hp - 2, Actor.GetStatValue("Hitpoints")); Assert.Null(t.GetPart<ThermalPart>());
        }
        [TestCase("stack")] [TestCase("fuel")] [TestCase("drop")]
        public void LateTargetChangesRefuseAndRetainIndependentState(string change)
        {
            var t = Torch(); Moss(2); string q = Quote(t); int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new KindlingCallbackPart { Callback = () => {
                Actor.GetStat("Hitpoints").Penalty += 2;
                if (change == "stack") t.GetPart<StackerPart>().StackCount = 2;
                if (change == "fuel") t.GetPart<FuelPart>().FuelMass -= 3;
                if (change == "drop") { Zone.RemoveEntity(t); Assert.True(Zone.AddEntity(t, 15, 15)); }
            } });
            Assert.False(Act(t, q)); Assert.AreEqual(2, PackCount("FireMoss")); Assert.AreEqual(hp - 2, Actor.GetStatValue("Hitpoints"));
            if (change == "stack") Assert.AreEqual(2, t.GetPart<StackerPart>().StackCount);
            if (change == "drop") Assert.AreEqual(15, Zone.GetEntityCell(t).X);
        }
        [Test] public void FailedHearthLightingRestoresMossWithoutChangingExistingFuel()
        {
            var h = Hearth(); Moss(); string q = Quote(h); FailAfter();
            Assert.False(Act(h, q)); Assert.AreEqual(1, PackCount("FireMoss")); Assert.AreEqual(10, h.GetPart<FuelPart>().FuelMass); Assert.AreEqual(25, h.GetPart<ThermalPart>().Temperature);
        }
        [TestCase("add")] [TestCase("drop")]
        public void RollbackRefundsOnlyOneUnitAndPreservesIndependentMossCustody(string change)
        {
            var t = Torch(); var m = Moss(3); string q = Quote(t);
            Actor.AddPart(new KindlingCallbackPart { Callback = () => {
                if (change == "add") m.GetPart<StackerPart>().StackCount += 2;
                else { Assert.True(Pack.RemoveObject(m)); Assert.True(Zone.AddEntity(m, 10, 10)); }
            } });
            Assert.False(Act(t, q));
            Assert.AreEqual(change == "add" ? 5 : 3, m.GetPart<StackerPart>().StackCount);
            if (change == "drop") { Assert.False(Pack.Objects.Contains(m)); Assert.Null(m.GetPart<PhysicsPart>().InInventory); Assert.NotNull(Zone.GetEntityCell(m)); Assert.AreSame(Zone, Zone.GetEntityCell(m).ParentZone); }
        }
        [TestCase(false)] [TestCase(true)]
        public void UnknownRefundDestinationDoesNotRecapturePartialStockOrMutateAnIdAlias(bool alias)
        {
            var t = Torch(); var m = Moss(3); string q = Quote(t); Entity replacement = null;
            Actor.AddPart(new KindlingCallbackPart { Callback = () => {
                Assert.True(Pack.RemoveObject(m));
                if (alias) { replacement = Factory.CreateEntity("FireMoss"); replacement.ID = m.ID; replacement.GetPart<StackerPart>().StackCount = 7; Assert.True(Pack.AddObject(replacement)); m.GetPart<PhysicsPart>().InInventory = Actor; }
            } });
            Assert.False(Act(t, q)); Assert.False(Pack.Objects.Contains(m)); Assert.AreEqual(2, m.GetPart<StackerPart>().StackCount, "An independently detached partial stack has no supported refund destination; preserve it and diagnose the limited refund.");
            if (alias) Assert.AreEqual(7, replacement.GetPart<StackerPart>().StackCount);
        }
        [Test] public void HeldTorchUsesMossButAStowedTorchDoesNot()
        {
            var t = Carry("Torch"); Moss(2); Assert.False(Actions(t).Any(a => a.Command.StartsWith(Prefix)));
            Assert.True(InventorySystem.Equip(Actor, t)); t = Pack.EquippedItems.Values.Single(e => e.BlueprintName == "Torch"); Assert.True(Act(t, "ExtinguishTorch"));
            Assert.True(Act(t, Quote(t))); Assert.True(t.GetPart<TorchLightPart>().ControlledFlameActive); Assert.AreEqual(1, PackCount("FireMoss"));
        }
        [Test] public void BeforeActionCallbackCannotReplaceTheQuotedAmount()
        {
            var t = Torch(); var m = Moss(3); string q = Quote(t);
            Actor.AddPart(new KindlingBeforeCallbackPart { Callback = () => m.GetPart<StackerPart>().StackCount = 5 });
            Assert.False(Act(t, q)); Assert.AreEqual(5, m.GetPart<StackerPart>().StackCount); Assert.False(t.GetPart<LightSourcePart>().Enabled);
        }
        [Test] public void ActualWorldCellMenuOffersAndDispatchesTheHearthKindlingRow()
        {
            var h = Hearth(); Moss(2); var rows = CellMenu(11, 10).Where(a => a.Command.StartsWith(Prefix)).ToArray();
            Assert.AreEqual(1, rows.Length, "The real C menu gathers the target event directly, not the pack adapter.");
            StringAssert.Contains("1 fire-moss", rows[0].Display);
            Assert.True(ChooseRow(rows[0], 11, 10)); Assert.AreEqual(1, PackCount("FireMoss")); Assert.True(h.GetPart<ThermalPart>().IsAflame);
        }
        [Test] public void SpentMossAndLitHearthSurviveGraphReload()
        {
            var h = Hearth(); Moss(2); Assert.True(Act(h, Quote(h))); string id = h.ID;
            var loaded = RoundTrip(); Actor = loaded.Player; Zone = loaded.ZoneManager.ActiveZone; SettlementRuntime.ActiveZone = Zone;
            Assert.AreEqual(1, PackCount("FireMoss")); h = Zone.GetReadOnlyEntities().Single(e => e.ID == id); Assert.True(h.GetPart<ThermalPart>().IsAflame); Assert.AreEqual(10, h.GetPart<FuelPart>().FuelMass);
        }
    }
    public sealed class KindlingBeforeCallbackPart : Part
    {
        public Action Callback;
        public override bool HandleEvent(GameEvent e) { if (e.ID == "BeforeInventoryAction") Callback?.Invoke(); return true; }
    }
    public sealed class KindlingCallbackPart : Part
    {
        public Action Callback;
        public override bool HandleEvent(GameEvent e) { if (e.ID == "AfterInventoryAction") Callback?.Invoke(); return true; }
    }
}
