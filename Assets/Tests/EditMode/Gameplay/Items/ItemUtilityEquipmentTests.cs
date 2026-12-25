using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Native equipment actions and actual physical movement/light consumers.</summary>
    public sealed class ItemUtilityEquipmentTests : FiftyWorldFixture
    {
        System.Collections.Generic.List<TileReactionSystem.TileReaction> oldReactions;
        bool oldReactionsInitialized;
        static readonly System.Reflection.FieldInfo ReactionList = typeof(TileReactionSystem).GetField("_reactions",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo ReactionInitialized = typeof(TileReactionSystem).GetField("<IsInitialized>k__BackingField",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        [SetUp] public void EquipmentWorld()
        {
            oldReactions=new System.Collections.Generic.List<TileReactionSystem.TileReaction>((System.Collections.Generic.List<TileReactionSystem.TileReaction>)ReactionList.GetValue(null));
            oldReactionsInitialized=TileReactionSystem.IsInitialized;
            TileReactionSystem.Initialize(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Data/TileReactions/Reactions.json")));
            foreach(var cell in Zone.Cells)cell.IsVisible=cell.Explored=true;
        }
        [TearDown] public void RestoreEquipmentWorld()
        {
            TileReactionSystem.ResetForTests();((System.Collections.Generic.List<TileReactionSystem.TileReaction>)ReactionList.GetValue(null)).AddRange(oldReactions);
            ReactionInitialized.SetValue(null,oldReactionsInitialized);
        }
        Entity Wear(string blueprint)
        { var item = Carry(blueprint); Assert.True(InventorySystem.Equip(Actor, item), blueprint); return item; }
        string At(Entity item, string prefix, int x = 11, int y = 10) => Choice(item, prefix,
            a => a.Command.Split('|')[4] == x.ToString() && a.Command.Split('|')[5] == y.ToString());
        bool Braced => Actor.GetPart<StatusEffectsPart>()?.GetAllEffects().Any(e => e.DisplayName == "braced" && e.Duration > 0) == true;
        Entity Gas(int density = 12, bool stable = false)
        {
            var gas = new Entity { ID = "equipment-test-gas", BlueprintName = "GasPoison" };
            gas.AddPart(new PhysicsPart()); gas.AddPart(new RenderPart()); gas.SetTag("Gas");
            gas.AddPart(new GasPoolPart { GasId = "poison-vapor", Density = density, Stable = stable });
            Assert.True(Zone.AddEntity(gas, 11, 10)); return gas;
        }

        static string IgnitionTarget(InventoryAction row)
            => row.Command.Split('|')[row.Name == "MaterialField" ? 7 : 6];

        Entity ColdFire()
        {
            var fire = Place("FieldCampfire");
            fire.GetPart<FuelPart>().FuelMass = 20;
            fire.GetPart<ThermalPart>().Temperature = 25;
            fire.GetPart<LightSourcePart>().Enabled = false;
            return fire;
        }

        // Reproduce the source of the heat separately from the choice of terrain.
        // These are material and tile turns. No NPC or player movement is simulated.
        [TestCase("absent", false, 5)]
        [TestCase("absent", true, 5)]
        [TestCase("cold", false, 5)]
        [TestCase("cold", true, 5)]
        [TestCase("alight", false, 5)]
        [TestCase("alight", true, 5)]
        [TestCase("alight", true, 0)]
        [TestCase("alight", false, 0)]
        public void HeatFromACarriedMealAtAFieldFire(string starter, bool vent, int fuel)
        {
            WithMaterialRules(true, () => CheckFire(starter, vent, fuel, true));
        }

        [Test]
        public void TheSameFlameWithoutOrganicReactionsOnlyWarmsTheFire()
        {
            WithMaterialRules(false, () => CheckFire("alight", true, 5, false));
        }

        static void WithMaterialRules(bool load, Action test)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var initialized = typeof(MaterialReactionResolver).GetField("_initialized", flags);
            var reactions = (List<MaterialReactionBlueprint>)typeof(MaterialReactionResolver).GetField("_reactions", flags).GetValue(null);
            var before = reactions.ToArray();
            bool ready = MaterialReactionResolver.IsInitialized;
            try
            {
                string folder = Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/MaterialReactions");
                if (load) MaterialReactionResolver.InitializeFromJsonSources(Directory.GetFiles(folder, "*.json")
                    .OrderBy(p => p, StringComparer.Ordinal).Select(File.ReadAllText));
                else MaterialReactionResolver.Initialize(null);
                Assert.AreEqual(load, MaterialReactionResolver.ReactionCount > 0);
                test();
            }
            finally
            {
                reactions.Clear();
                reactions.AddRange(before);
                initialized.SetValue(null, ready);
            }
        }

        void CheckFire(string starter, bool vent, int fuel, bool organic)
        {
            void Turn()
            {
                MaterialSimSystem.TickMaterialEntities(Zone);
                ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            }
            var torch = Wear("Torch");
            var meal = starter == "absent" ? null : Place("CookedMeat");
            bool lit = starter == "alight";
            float wick = torch.GetPart<FuelPart>().FuelMass;
            if (lit) Assert.True(Act(torch, At(torch, "TouchTorch|")));
            Turn();
            Assert.AreEqual(wick - (lit ? 1 : 0), torch.GetPart<FuelPart>().FuelMass);
            if (meal != null) Assert.True(InventorySystem.Pickup(Actor, meal, Zone));
            if (lit) Assert.AreEqual(2, meal.GetEffect<BurningEffect>().Duration);
            for (int i = 0; i < 14; ++i) Turn();
            Place(vent ? "SteamVent" : "Grass", 10, 11);
            var fire = Place("FieldCampfire", 10, 11);
            var heat = fire.GetPart<ThermalPart>();
            var wood = fire.GetPart<FuelPart>();
            wood.FuelMass = fuel;
            Turn();
            Assert.AreEqual(25, heat.Temperature);
            if (lit) Assert.AreEqual(2, meal.GetEffect<BurningEffect>().Duration);
            if (meal != null) Assert.True(InventorySystem.Drop(Actor, meal, Zone));
            Assert.False(CampfireWorkActions.Hot(fire.GetPart<CampfirePart>()));
            Turn();
            if (lit) Assert.AreEqual(1, meal.GetEffect<BurningEffect>().Duration);
            string state = $"temp {heat.Temperature}, fuel {wood.FuelMass}, flame {fire.HasEffect<BurningEffect>()}";
            TestContext.WriteLine(state);
            if (lit) Assert.AreEqual(organic ? 2f : 1f, meal.GetEffect<BurningEffect>().Intensity, .01f);
            Assert.AreEqual(lit && fuel > 0, CampfireWorkActions.Hot(fire.GetPart<CampfirePart>()), state);
            if (!lit || !organic) Assert.AreEqual(lit ? 212.5f : 25f, heat.Temperature, .01f, state);
            else Assert.GreaterOrEqual(heat.Temperature, heat.FlameTemperature, state);
            Assert.AreEqual(lit && organic, fire.HasEffect<BurningEffect>(), state);
            Assert.AreEqual(fuel, wood.FuelMass, state);
            if (meal != null) Assert.True(InventorySystem.Pickup(Actor, meal, Zone));
            for (int i = 0; i < 30; ++i) Turn();
            Assert.False(CampfireWorkActions.Hot(fire.GetPart<CampfirePart>()));
            if (lit && fuel > 0) Assert.Less(wood.FuelMass, fuel);
            else Assert.AreEqual(fuel, wood.FuelMass);
            if (lit)
            {
                Assert.AreEqual(1, meal.GetEffect<BurningEffect>().Duration);
                Assert.True(InventorySystem.Drop(Actor, meal, Zone));
                Turn();
                Assert.False(meal.HasEffect<BurningEffect>(), "the last carried turn is spent on the ground");
            }
        }

        [Test]
        public void ACarriedEmberAcrossSaveAndContinue()
        {
            using var f = new DecodeIsolationFixture(aura: false);
            var player = f.Saved.Player;
            var bag = player.GetPart<InventoryPart>() ?? new InventoryPart();
            if (bag.ParentEntity == null) player.AddPart(bag);
            bag.MaxWeight = 200;
            var meat = Factory.CreateEntity("CookedMeat");
            Assert.True(bag.AddObject(meat));
            Assert.True(meat.ApplyEffect(new BurningEffect()));
            meat.GetEffect<BurningEffect>().Duration = 2;
            float heat = meat.GetPart<ThermalPart>().Temperature;
            var state = DecodeIsolationFixture.Decode(f.EncodeSaved());
            var after = state.Player.GetPart<InventoryPart>().Objects.Single(m => m.ID == meat.ID);
            Assert.AreEqual(heat, after.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(2, after.GetEffect<BurningEffect>().Duration);
            Assert.True(InventorySystem.Drop(state.Player, after, state.ZoneManager.ActiveZone));
            MaterialSimSystem.TickMaterialEntities(state.ZoneManager.ActiveZone);
            Assert.AreEqual(1, after.GetEffect<BurningEffect>().Duration);
        }

        [TestCase("Overworld.2.6.0", "FireMoss", -18, -58, false)]
        [TestCase("Overworld.2.6.0", "Torch", -18, -58, true)]
        [TestCase("Overworld.5.4.2", "Torch", -195, -200, false)]
        [TestCase("Overworld.2.6.0", "FireMoss", -200, -200, true)]
        [TestCase("Overworld.5.4.1", "FireMoss", -18, -18, true)]
        [TestCase("Overworld.8.16.0", "Torch", -18, -18, false)]
        public void ChoirFireShowsTheActualLocalStakeBeforeTheObjectCatches(
            string zone, string source, int before, int after, bool usePack)
        {
            var old = PlayerReputation.GetAll();
            try
            {
                Zone.ZoneID = zone;
                PlayerReputation.Set("RotChoir", before);
                var fire = ColdFire();
                var item = source == "Torch" && usePack ? Wear(source) : Carry(source);
                string prefix = source == "Torch" ? "TouchTorch|" : "MaterialField|Kindle|";
                var carried = Actions(item).Single(a => a.Command.StartsWith(prefix));
                var nearby = CellMenu(11, 10).Single(a => a.Via == item && a.Command == carried.Command);
                Assert.AreEqual(carried.Hint, nearby.Hint);
                Assert.That(nearby.Hint, Does.Contain("spread").And.Contain("coals"));
                if (after < before)
                    Assert.That(nearby.Hint, Does.Contain("If").And.Contain($"{before - after} standing").And.Contain("Rot Choir"));
                else if (before == PlayerReputation.MIN_REP)
                    Assert.That(nearby.Hint, Does.Contain("Rot Choir").And.Contain("lowest").And.Not.Contain("lose 40"));
                else Assert.That(nearby.Hint, Does.Not.Contain("Rot Choir"));
                Assert.AreEqual(before, PlayerReputation.Get("RotChoir"));
                Assert.IsNull(fire.GetEffect<BurningEffect>());
                Assert.True(usePack ? Act(item, carried.Command) : ChooseRow(nearby, 11, 10));
                Assert.IsNotNull(fire.GetEffect<BurningEffect>());
                Assert.AreEqual(after, PlayerReputation.Get("RotChoir"));
            }
            finally { PlayerReputation.Restore(old); }
        }

        [TestCase("Torch")] [TestCase("FireMoss")]
        public void ChoirFireWarnsOnlyForTheSpreadingChoiceInAMixedIgniteMenu(string source)
        {
            var old = PlayerReputation.GetAll();
            try
            {
                Zone.ZoneID = "Overworld.2.6.0";
                PlayerReputation.Set("RotChoir", -18);
                var h = ColdFire();
                var moss = Carry("FireMoss");
                var torch = Carry("Torch");
                var item = source == "Torch" ? torch : moss;
                var rows = WorldMenuLayout.Children(Zone.GetEntityCell(h), Actor, ToolGroups.Ignite, h, false);
                var fire = rows.Single(a => a.Via == item && a.WorldMenuAside == "can spread");
                var safe = rows.Single(a => a.Command.StartsWith(source == "Torch" ? "KindleFrom|" : "KindleWithMoss|"));
                Assert.That(fire.Hint, Does.Contain("40 standing").And.Contain("Rot Choir"));
                Assert.That(safe.Hint, Does.Contain("cooking").And.Not.Contain("Rot Choir"));
                Assert.True(ChooseRow(safe, 11, 10));
                Assert.Greater(h.GetPart<ThermalPart>().Temperature, 25);
                Assert.IsNull(h.GetEffect<BurningEffect>());
                Assert.AreEqual(-18, PlayerReputation.Get("RotChoir"));
            }
            finally { PlayerReputation.Restore(old); }
        }

        [TestCase("Torch")] [TestCase("FireMoss")]
        public void ChoirFireDistinguishesASurfaceFromTheObjectOnIt(string source)
        {
            var old = PlayerReputation.GetAll();
            try
            {
                Zone.ZoneID = "Overworld.2.6.0";
                PlayerReputation.Set("RotChoir", -18);
                var tool = Carry(source);
                var seep = Place("TarSeep");
                Zone.TileState.WriteCoating(11, 10, "oil", 9);
                string prefix = source == "Torch" ? "TouchTorch|" : "MaterialField|Kindle|";
                var rows = Actions(tool).Where(a => a.Command.StartsWith(prefix)).ToArray();
                var surface = rows.Single(a => IgnitionTarget(a) == "");
                var obj = rows.Single(a => IgnitionTarget(a) == Id(seep));
                Assert.That(surface.Hint ?? "", Does.Not.Contain("Rot Choir"));
                Assert.That(obj.Hint, Does.Contain("40 standing").And.Contain("Rot Choir"));
                Assert.True(Act(tool, surface.Command));
                Assert.IsTrue(Zone.TileState.HasResidue(11, 10, "embers"));
                Assert.IsNull(seep.GetEffect<BurningEffect>());
                Assert.AreEqual(-18, PlayerReputation.Get("RotChoir"));
            }
            finally { PlayerReputation.Restore(old); }
        }

        sealed class PreventCatch : Part
        {
            public override bool HandleEvent(GameEvent e) => e.ID != "TryIgnite";
        }

        [TestCase(false)] [TestCase(true)]
        public void ChoirFireQuoteFollowsVisibleTargetAndVetoLeavesStandingAlone(bool player)
        {
            var old = PlayerReputation.GetAll();
            try
            {
                Zone.ZoneID = "Overworld.2.6.0";
                if (!player) Actor.Tags.Remove("Player");
                PlayerReputation.Set("RotChoir", -20);
                var target = Place("Bush");
                var moss = Carry("FireMoss");
                var cell = Zone.GetEntityCell(target);
                cell.IsVisible = false;
                Assert.False(Actions(moss).Any(a => a.Command.StartsWith("MaterialField|Kindle|")));
                cell.IsVisible = true;
                Place("SalvagedTimber");
                var row = WorldInteractionSystem.GatherCellActions(target, cell, Actor)
                    .Single(a => a.Via == moss && a.Command.StartsWith("MaterialField|Kindle|") && IgnitionTarget(a) == Id(target));
                Assert.AreEqual(player, row.Hint?.Contains("Rot Choir") == true);
                if (player) target.AddPart(new PreventCatch());
                Assert.True(ChooseRow(row, 11, 10));
                Assert.AreEqual(!player, target.GetEffect<BurningEffect>() != null);
                Assert.AreEqual(-20, PlayerReputation.Get("RotChoir"));
            }
            finally { PlayerReputation.Restore(old); }
        }

        [Test]
        public void ChoirFireWarnsOnEveryOfferedObjectAcrossBothSources()
        {
            var old = PlayerReputation.GetAll();
            try
            {
                Zone.ZoneID = "Overworld.2.6.0";
                PlayerReputation.Set("RotChoir", 10);
                var moss = Carry("FireMoss");
                var torch = Carry("Torch");
                int checkedTargets = 0;
                foreach (var bp in Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("Thermal")
                    && b.Parts.ContainsKey("Material") && !b.Tags.ContainsKey("Creature")))
                {
                    var target = Place(bp.Name);
                    var rows = Actions(moss).Concat(Actions(torch))
                        .Where(a => a.Command.StartsWith("MaterialField|Kindle|") || a.Command.StartsWith("TouchTorch|"))
                        .Where(a => IgnitionTarget(a) == Id(target)).ToArray();
                    if (rows.Length > 0)
                    {
                        checkedTargets++;
                        foreach (var row in rows)
                            Assert.That(row.Hint, Does.Contain("40 standing").And.Contain("Rot Choir"), bp.Name);
                    }
                    Assert.True(Zone.RemoveEntity(target));
                }
                TestContext.WriteLine($"Choir ignition warnings checked on {checkedTargets} distinct blueprints.");
                Assert.GreaterOrEqual(checkedTargets, 51);
                Assert.AreEqual(10, PlayerReputation.Get("RotChoir"));
            }
            finally { PlayerReputation.Restore(old); }
        }

        [TestCase(false, false)] [TestCase(false, true)] [TestCase(true, false)] [TestCase(true, true)]
        public void OneExactTorchPaysTheSameForTheOilSurface(bool equipped, bool pack)
        {
            var torch = equipped ? Wear("Torch") : Carry("Torch");
            var fuel = torch.GetPart<FuelPart>(); fuel.FuelMass = 42.000008f;
            float before = fuel.FuelMass;
            var seep = Place("TarSeep"); Zone.TileState.WriteCoating(11, 10, "oil", 9);
            var rows = CellMenu(11, 10);
            var film = rows.Single(row => row.Name == "LightCell" && row.Via == torch);
            var source = rows.Single(row => row.Name == "TouchTorch" && row.Via == torch);
            var fromPack = Actions(torch).Single(a => a.Command == film.Command);
            Assert.That(fromPack.Display, Does.Contain("surface").And.Contain("1 fuel"));
            Assert.That(film.Display, Does.Contain("1 fuel"));
            Assert.That(source.Display, Does.Contain("tar seep").And.Not.Contain("42.000"));
            Assert.That(source.Command, Is.Not.EqualTo(film.Command));
            Assert.True(pack ? Act(torch, fromPack.Command) : ChooseRow(film, 11, 10));
            Assert.AreEqual(before - 1, fuel.FuelMass);
            Assert.False(Zone.TileState.HasCoating(11, 10, "oil"));
            Assert.True(Zone.TileState.HasResidue(11, 10, "embers"));
            Assert.Null(seep.GetEffect<BurningEffect>());
            Assert.AreEqual(95, seep.GetPart<LiquidPoolPart>().Volume);
            Assert.False(Act(torch, film.Command));
        }

        [TestCase("cold")] [TestCase("unexplored")] [TestCase("wet")] [TestCase("low")]
        public void SurfaceCannotMakeAnEmptyPromise(string reason)
        {
            var torch = Carry("Torch"); Zone.TileState.WriteCoating(11, 10, "oil", 9);
            string stale = CellMenu(11, 10).Single(a => a.Via == torch).Command;
            if (reason == "cold") Zone.TileState.AddCold(11, 10, 2);
            if (reason == "unexplored") Zone.GetCell(11, 10).Explored = false;
            if (reason == "wet") torch.ApplyEffect(new WetEffect(1));
            if (reason == "low") torch.GetPart<FuelPart>().FuelMass = .9f;
            float before = torch.GetPart<FuelPart>().FuelMass;
            Assert.False(Actions(torch).Any(a => a.Command.StartsWith("TouchTorch|")));
            Assert.False(CellMenu(11, 10).Any(a => a.Via == torch && !a.IsDisabled));
            Assert.False(Act(torch, stale));
            Assert.AreEqual(before, torch.GetPart<FuelPart>().FuelMass);
            Assert.True(Zone.TileState.HasCoating(11, 10, "oil"));
        }

        [Test] public void OnlyRealIgnitableFilmsOfferTorchAcrossTheCatalogue()
        {
            var torch = Carry("Torch");
            var field = typeof(LiquidRegistry).GetField("_byId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var catalogue = (System.Collections.Generic.Dictionary<string, LiquidDefinition>)field.GetValue(null);
            foreach (string id in catalogue.Keys.Concat(new[] { "ice" }).Distinct())
            {
                Zone.TileState.WriteCoating(11, 10, id, 9);
                Assert.AreEqual(id == "oil", Actions(torch).Any(a => a.Command.StartsWith("TouchTorch|")), id);
                Assert.AreEqual(id == "oil", CellMenu(11, 10).Any(a => a.Via == torch), id);
                Zone.TileState.RemoveCoating(11, 10, id);
            }
        }

        sealed class SpendDuringIgnition : Part
        {
            public FuelPart Fuel;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Fuel.FuelMass -= 2;
                return true;
            }
        }

        [Test] public void RejectedIgnitionRefundsOnlyItsOwnFuel()
        {
            var torch = Carry("Torch"); var fuel = torch.GetPart<FuelPart>(); fuel.FuelMass = 20;
            Zone.TileState.WriteCoating(11, 10, "oil", 9);
            string quote = At(torch, "TouchTorch|");
            Actor.AddPart(new SpendDuringIgnition { Fuel = fuel });
            Assert.False(Act(torch, quote));
            Assert.AreEqual(18, fuel.FuelMass, "Keep the independent two-fuel expense.");
            Assert.True(Zone.TileState.HasCoating(11, 10, "oil"));
        }

        [Test] public void BlockedSquareIsStillReachableWithTheExactLastUnit()
        {
            var hand = Wear("Torch"); var spare = Carry("Torch"); Place("StoneWall");
            hand.GetPart<FuelPart>().FuelMass = spare.GetPart<FuelPart>().FuelMass = 1;
            Zone.TileState.WriteCoating(11, 10, "oil", 9);
            string pick = At(hand, "TouchTorch|");
            Assert.False(Act(spare, pick), "no substitution even when fuel matches");
            Assert.False(Act(hand, $"TorchLightCell|{Zone.ZoneID}|10|10|11|10|{hand.ID}"));
            Assert.True(Zone.TileState.HasCoating(11, 10, "oil"));
            Assert.True(Act(hand, pick));
            Assert.Zero(hand.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(1, spare.GetPart<FuelPart>().FuelMass);
            Assert.True(Zone.TileState.HasResidue(11, 10, "embers"));
        }

        [Test] public void RemovedFilmDoesNotSpendTheQuotedFuelOnThePoolInstead()
        {
            var torch = Carry("Torch"); var seep = Place("TarSeep");
            Zone.TileState.WriteCoating(11, 10, "oil", 9);
            var row = CellMenu(11, 10).Single(a => a.Name == "LightCell" && a.Via == torch);
            float before = torch.GetPart<FuelPart>().FuelMass;
            Zone.TileState.RemoveCoating(11, 10, "oil");
            Assert.False(ChooseRow(row, 11, 10));
            Assert.AreEqual(before, torch.GetPart<FuelPart>().FuelMass);
            Assert.Null(seep.GetEffect<BurningEffect>());
        }

        [Test] public void WickrushCandleUsesTheSamePaidChoiceOnlyWhileAlight()
        {
            var candle = Carry("WickrushCandle"); Zone.TileState.WriteCoating(11, 10, "oil", 9);
            Assert.False(CellMenu(11, 10).Any(row => row.Via == candle));
            candle.GetPart<LightSourcePart>().Enabled = true;
            candle.GetPart<ThermalPart>().Temperature = candle.GetPart<ThermalPart>().FlameTemperature + 10;
            var row = CellMenu(11, 10).Single(a => a.Name == "LightCell" && a.Via == candle);
            Assert.AreEqual(At(candle, "TouchTorch|"), row.Command);
            float before = candle.GetPart<FuelPart>().FuelMass;
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(before - 1, candle.GetPart<FuelPart>().FuelMass);
            Assert.True(Zone.TileState.HasResidue(11, 10, "embers"));
        }

        [Test] public void HeldLitTorchPaysRealFuelToIgniteOnlyChosenOilFilm()
        {
            var torch = Wear("Torch"); Zone.TileState.WriteCoating(11, 10, "oil", 9);
            float before = torch.GetPart<FuelPart>().FuelMass; Assert.True(Act(torch, At(torch, "TouchTorch|")));
            Assert.AreEqual(before - 1, torch.GetPart<FuelPart>().FuelMass);
            Assert.True((Zone.TileState.Get(11, 10)?.Heat ?? 0) > 0 || Zone.TileState.HasResidue(11, 10, "embers"), "The real ignition impulse may already have resolved into embers.");
            Assert.IsNull(Zone.TileState.Get(12, 10));
        }

        [TestCase(true)] [TestCase(false)]
        public void TorchCanIgniteActualCombustibleScenery(bool held)
        {
            var torch = held ? Wear("Torch") : Carry("Torch"); var bush = Place("Bush");
            var row = CellMenu(11, 10).Single(action => action.Name == "TouchTorch");
            Assert.AreSame(torch, row.Via);
            Assert.AreEqual(At(torch, "TouchTorch|"), row.Command);
            float fuel = torch.GetPart<FuelPart>().FuelMass;
            Assert.True(Act(torch, row.Command)); Assert.NotNull(bush.GetEffect<BurningEffect>());
            Assert.AreEqual(fuel - 1f, torch.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(!held, Pack.Objects.Contains(torch));
            Assert.False(Actor.HasEffect<BurningEffect>(), "Ignition does not invent a self-burn; later spread remains real.");
        }

        [TestCase("unlit")] [TestCase("wet")] [TestCase("empty")]
        public void TorchMustBeAccessibleLitDryAndFueled(string fault)
        {
            var torch = Carry("Torch"); Zone.TileState.WriteCoating(11, 10, "oil", 9);
            if (fault == "unlit") torch.GetPart<LightSourcePart>().Enabled = false;
            if (fault == "wet") torch.ApplyEffect(new WetEffect(1));
            if (fault == "empty") torch.GetPart<FuelPart>().FuelMass = 0;
            Assert.False(Actions(torch).Any(a => a.Command.StartsWith("TouchTorch|")));
        }

        [Test] public void FanDispersesFiveDensityWithoutChangingTheGasPayload()
        {
            var fan = Wear("LampveinFan"); var gas = Gas(); var pool = gas.GetPart<GasPoolPart>();
            Assert.True(Act(fan, At(fan, "FanGas|"))); Assert.AreEqual(7, pool.Density);
            Assert.AreEqual("poison-vapor", pool.GasId); Assert.AreEqual(1, pool.Level); Assert.NotNull(Zone.GetEntityCell(gas));
        }

        [Test] public void FanCanClearATinyTransientCloudButCannotMoveAStationaryVeil()
        {
            var fan = Wear("LampveinFan"); var gas = Gas(3); Zone.TileState.WriteCloud(11, 10, "veil-mist", 4);
            Assert.True(Act(fan, At(fan, "FanGas|"))); Assert.IsNull(Zone.GetEntityCell(gas));
            Assert.True(Zone.TileState.ObscuresSight(11, 10));
        }

        [TestCase(5, 0, "clear this cloud", "You fan this cloud away.")]
        [TestCase(6, 1, "thin this cloud by 5 (1 remains)", "You thin this cloud by 5. Density remaining: 1.")]
        [TestCase(12, 7, "thin this cloud by 5 (7 remains)", "You thin this cloud by 5. Density remaining: 7.")]
        public void FanPackAndWorldMenusPreviewWhatTheSameActionActuallyDoes(int density, int remaining, string label, string receipt)
        {
            var fan = Wear("LampveinFan");
            var gas = Gas(density);
            var pool = gas.GetPart<GasPoolPart>();
            var cell = Zone.GetEntityCell(gas);
            var packRow = Actions(fan).Single(row => row.Name == "FanGas");
            var worldRow = CellMenu(11, 10).Single(row => row.Name == "FanGas");

            StringAssert.StartsWith(label, packRow.Display);
            StringAssert.Contains(" - ", packRow.Display);
            StringAssert.StartsWith(packRow.Display, worldRow.Display);
            Assert.AreEqual("Gas can change again as the turn advances.", packRow.Hint);
            Assert.AreEqual(packRow.Hint, worldRow.Hint);
            Assert.AreEqual(packRow.Command, worldRow.Command);
            Assert.AreSame(fan, worldRow.Via);
            Assert.AreEqual(ActionTime.OneAction, worldRow.Time);
            Assert.AreEqual(density, pool.Density);
            Assert.AreSame(cell, Zone.GetEntityCell(gas));

            Assert.True(ChooseRow(worldRow, 11, 10));
            Assert.AreEqual(remaining, pool.Density);
            Assert.AreSame(remaining == 0 ? null : cell, Zone.GetEntityCell(gas));
            Assert.AreSame(Actor, fan.GetPart<PhysicsPart>().Equipped);
            StringAssert.Contains(receipt, string.Join("\n", MessageLog.GetRecent(4)));
        }

        [Test]
        public void FanThinsTheSameCloudEnoughForTheBellowsToMoveIt()
        {
            var fan = Wear("LampveinFan");
            var bellows = Carry("HandBellows");
            var gas = Gas(45);
            var pool = gas.GetPart<GasPoolPart>();
            var before = CellMenu(11, 10);
            Assert.True(before.Any(row => row.Via == bellows && row.IsDisabled && row.DisabledCode == "cloud-too-thick"));
            var thin = before.Single(row => row.Name == "FanGas" && row.Via == fan);
            StringAssert.StartsWith("thin this cloud by 5 (40 remains)", thin.Display);

            Assert.True(ChooseRow(thin, 11, 10));
            Assert.AreEqual(DirectedAirPart.MaximumDensity, pool.Density);
            Assert.AreSame(Zone.GetCell(11, 10), Zone.GetEntityCell(gas));
            var push = CellMenu(11, 10).Single(row => row.Via == bellows && !row.IsDisabled && row.Command.StartsWith("PushGas|"));
            Assert.True(ChooseRow(push, 11, 10));
            Assert.AreSame(Zone.GetCell(12, 10), Zone.GetEntityCell(gas));
            Assert.AreSame(pool, gas.GetPart<GasPoolPart>());
            Assert.AreEqual(DirectedAirPart.MaximumDensity, pool.Density);
        }

        [TestCase(true)] [TestCase(false)]
        public void StableGasOrStowedFanOffersNoDispersal(bool stable)
        {
            var fan = Wear("LampveinFan"); Gas(stable: stable);
            if (!stable) Assert.True(InventorySystem.UnequipItem(Actor, fan));
            Assert.False(Actions(fan).Any(a => a.Command.StartsWith("FanGas|")));
        }

        [Test] public void HeldScreenMovesAnExistingChargeToChosenGround()
        {
            var screen = Wear("GroundwireScreen"); Actor.ApplyEffect(new ElectrifiedEffect(1)); Actor.RemoveEffect<StunnedEffect>();
            Assert.True(Act(screen, At(screen, "GroundCharge|"))); Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());
            Assert.AreEqual(1, Zone.TileState.Get(11, 10).Charge); Assert.IsNull(Zone.TileState.Get(10, 10));
        }

        [TestCase(1, 0, 1)]
        [TestCase(2, 1, 2)]
        public void GroundwirePreviewMatchesBothMenusAndTheCappedWrite(int heldCharge, int priorTileCharge, int expectedTileCharge)
        {
            var screen = Wear("GroundwireScreen");
            var held = new ElectrifiedEffect(heldCharge);
            Actor.ApplyEffect(held);
            Actor.RemoveEffect<StunnedEffect>();
            Zone.TileState.AddCharge(11, 10, priorTileCharge);
            int before = Clock.TickCount;
            int? firstWrite = null;
            System.Action<int, int> observeWrite = (x, y) =>
            {
                if (x == 11 && y == 10 && firstWrite == null)
                    firstWrite = Zone.TileState.Charge(x, y);
            };

            Zone.TileState.OnCellChanged += observeWrite;
            try
            {
                var worldRow = CellMenu(11, 10).Single(row => row.Name == "GroundCharge");
                var packRow = Actions(screen).Single(row => row.Command == worldRow.Command);
                string hint = $"Clears held charge in 1 turn. Sends up to {heldCharge} here. "
                    + "Wet or metal can carry it.";

                Assert.AreSame(screen, worldRow.Via);
                Assert.AreEqual(ActionTime.OneAction, worldRow.Time);
                Assert.AreEqual(hint, worldRow.Hint);
                Assert.AreEqual(hint, packRow.Hint);
                Assert.AreEqual(hint, string.Join(" ", CavesOfOoo.Rendering.WorldActionMenuUI.WrapHint(hint, 44, 3)));
                Assert.AreEqual(before, Clock.TickCount);
                Assert.AreSame(held, Actor.GetEffect<ElectrifiedEffect>());
                Assert.AreEqual(priorTileCharge, Zone.TileState.Charge(11, 10));
                Assert.IsNull(firstWrite);

                Assert.IsTrue(ChooseRow(worldRow, 11, 10));
                Assert.AreEqual(expectedTileCharge, firstWrite);
                Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());
                Assert.AreSame(Actor, screen.GetPart<PhysicsPart>().Equipped);
            }
            finally
            {
                Zone.TileState.OnCellChanged -= observeWrite;
            }
        }

        [Test]
        public void UnchargedScreenOffersNoGroundingClueInEitherMenu()
        {
            var screen = Wear("GroundwireScreen");
            Zone.TileState.WriteCoating(11, 10, "water", 4);
            int before = Clock.TickCount;

            Assert.IsFalse(CellMenu(11, 10).Any(row => row.Name == "GroundCharge"
                || row.Hint?.Contains("Clears held charge") == true));
            Assert.IsFalse(Actions(screen).Any(row => row.Name == "GroundCharge"
                || row.Hint?.Contains("Clears held charge") == true));
            Assert.AreEqual(before, Clock.TickCount);
            Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());
            Assert.AreEqual(0, Zone.TileState.Charge(11, 10));
        }

        sealed class LowestSave : Random { public override int Next(int minValue,int maxValue)=>minValue; }
        [TestCase(false)] [TestCase(true)]
        public void WetChargeHasAnOrdinaryActionWindowAfterContactStunExpires(bool wet)
        {
            var screen=Wear("GroundwireScreen");if(wet)Actor.ApplyEffect(new WetEffect(1));
            Actor.ForceApplyEffect(new ElectrifiedEffect(1));Actor.GetEffect<StunnedEffect>().Rng=new LowestSave();   // forced: this pins the screen's action window, not the status rule, and the screen's own electric resistance would shorten the stun (Docs/MACHINE-PROOFING.md 2.1)
            for(int i=0;i<2;i++){var end=GameEvent.New("EndTurn");end.SetParameter("Zone",Zone);Actor.FireEventAndRelease(end);}
            Assert.IsNull(Actor.GetEffect<StunnedEffect>(),"Native duration recovery, not manual removal.");
            Assert.AreEqual(wet,Actions(screen).Any(a=>a.Command.StartsWith("GroundCharge|")));
            if(wet){Assert.AreEqual(1,Actor.GetEffect<ElectrifiedEffect>().Duration);Assert.True(Act(screen,At(screen,"GroundCharge|")));Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());}
            else Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>(),"Dry charge expires with a failed-save stun; the screen invents no new action window.");
        }
        [Test] public void GroundwireCannotBypassTheStunAppliedWithElectricity()
        {
            var screen = Wear("GroundwireScreen"); Actor.ApplyEffect(new ElectrifiedEffect(1));
            Assert.NotNull(Actor.GetEffect<StunnedEffect>());
            Assert.False(Actions(screen).Any(a => a.Command.StartsWith("GroundCharge|")));
            Assert.NotNull(Actor.GetEffect<ElectrifiedEffect>());
        }

        [TestCase("GripfrondWrap", "BraceGrip|")] [TestCase("IronshodBoots", "BraceBoots|")]
        public void WornEquipmentBraceStopsOnePhysicalShoveThenAllowsTheNext(string blueprint, string prefix)
        {
            Bed(10, 10); var wall = Place("StoneWall", 10, 9); var equipment = Wear(blueprint); var pusher = Place("MarlbackScrabbler", 9, 10);
            Assert.True(Act(equipment, Choice(equipment, prefix))); Assert.True(Braced);
            Assert.False(SkillCombatHelpers.TryPush(pusher, Actor, Zone, 2)); Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor)); Assert.False(Braced);
            Assert.True(SkillCombatHelpers.TryPush(pusher, Actor, Zone, 1)); Assert.AreEqual((11, 10), Zone.GetEntityPosition(Actor));
        }

        [TestCase("GripfrondWrap", "BraceGrip|")] [TestCase("IronshodBoots", "BraceBoots|")]
        public void BraceDoesNotBlockGenericForcedRelocationAndMovementReleasesIt(string blueprint, string prefix)
        {
            Bed(10, 10); Place("StoneWall", 10, 9); var equipment = Wear(blueprint);
            Assert.True(Act(equipment, Choice(equipment, prefix))); Assert.True(MovementSystem.ForceMoveTo(Actor, Zone, 11, 10)); Assert.False(Braced);
        }

        [Test] public void GripNeedsAnIntactWallAndBootsNeedStableTerrain()
        {
            var grip = Wear("GripfrondWrap"); Assert.False(Actions(grip).Any(a => a.Command.StartsWith("BraceGrip|")));
            var boots = Wear("IronshodBoots"); Bed(10, 10); Zone.TileState.WriteCoating(10, 10, "oil", 6);
            Assert.False(Actions(boots).Any(a => a.Command.StartsWith("BraceBoots|")));
        }

        [Test] public void GlowQuartzBecomesFiniteSavedActualGroundLight()
        {
            Zone.AmbientLevel = 0; var baselineLight = new LightMap(); baselineLight.Compute(Zone); float baseline=baselineLight.GetBrightness(11,10);
            var quartz = Carry("GlowQuartz"); Assert.True(Act(quartz, At(quartz, "CrackQuartz|")));
            Assert.False(Pack.Objects.Contains(quartz)); var glow = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CrackedGlowQuartz");
            Assert.False(glow.GetPart<PhysicsPart>().Takeable); Assert.AreEqual(30, glow.GetPart<LifespanPart>().TurnsRemaining);
            var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(glow); Zone.RemoveEntity(glow); Assert.True(Zone.AddEntity(copy, 11, 10));
            var light = new LightMap(); light.Compute(Zone); Assert.Greater(light.GetBrightness(11, 10), 0.5f);
            for (int i = 0; i < 30; i++) MaterialSimSystem.TickMaterialEntities(Zone);
            Assert.IsNull(Zone.GetEntityCell(copy)); light.Compute(Zone); Assert.AreEqual(baseline, light.GetBrightness(11, 10), .0001f, "The player retains its own native light after the ground light expires.");
        }

        [Test] public void FailedOuterActionRefundsQuartzAndLeavesNoLight()
        {
            var quartz = Carry("GlowQuartz"); string command = At(quartz, "CrackQuartz|"); FailAfter();
            Assert.False(Act(quartz, command)); Assert.Contains(quartz, Pack.Objects);
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "CrackedGlowQuartz"));
        }

        [Test] public void TheThingsOwnMenuOffersTheHeldTorchToIt_RunByTheTorchInHand()
        {
            Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Name == "TouchTorch"), "no torch held");
            var torch = Wear("Torch"); var bush = Place("Bush"); var rows = CellMenu(11, 10).Where(a => a.Name == "TouchTorch").ToArray(); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display)));
            Assert.AreSame(torch, rows[0].Via, "the torch in hand does it"); Assert.AreEqual(At(torch, "TouchTorch|"), rows[0].Command, "the very command the pack row runs");
            Assert.True(ChooseRow(rows[0], 11, 10)); Assert.NotNull(bush.GetEffect<BurningEffect>());
        }

        [Test] public void ABareOilFilmIsOfferedNoTorchRowHere_TheLightItRowOfTheCellAlreadyCoversIt_Counter()
        {
            Wear("Torch"); Zone.TileState.WriteCoating(11, 10, "oil", 9); Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Name == "TouchTorch"));
        }

        [Test] public void TheGasCellOffersTheFan_TheWallOffersTheGripWrap_AndTheQuartzOffersItselfOnTheCellItWouldLight()
        {
            var fan = Wear("LampveinFan"); Gas(); var gasRows = CellMenu(11, 10).Where(a => a.Name == "FanGas").ToArray(); Assert.AreEqual(1, gasRows.Length); Assert.AreSame(fan, gasRows[0].Via); Assert.AreEqual(At(fan, "FanGas|"), gasRows[0].Command);
            Bed(10, 10); Place("StoneWall", 10, 9); var wrap = Wear("GripfrondWrap"); var wallRows = CellMenu(10, 9).Where(a => a.Name == "BraceGrip").ToArray(); Assert.AreEqual(1, wallRows.Length, string.Join(" / ", CellMenu(10, 9).Select(a => a.Display)));
            Assert.AreSame(wrap, wallRows[0].Via, "the wrap on your hands does it"); Assert.AreEqual(Choice(wrap, "BraceGrip|"), wallRows[0].Command);
            var quartz = Carry("GlowQuartz"); var lit = CellMenu(10, 11).Where(a => a.Name == "CrackQuartz").ToArray(); Assert.AreEqual(1, lit.Length, string.Join(" / ", CellMenu(10, 11).Select(a => a.Display))); Assert.AreSame(quartz, lit[0].Via); Assert.AreEqual(At(quartz, "CrackQuartz|", 10, 11), lit[0].Command);
        }

        [Test] public void PlantingYourFeetIsAboutYouNotAPlace_SoNoCellOffersIt_Counter()
        {
            Bed(10, 10); var boots = Wear("IronshodBoots"); Assert.True(Actions(boots).Any(a => a.Name == "BraceBoots"), "fixture: the pack offers it");
            foreach (var (x, y) in new[] { (10, 10), (11, 10), (10, 11) }) Assert.IsEmpty(CellMenu(x, y).Where(a => a.Name == "BraceBoots"), "cell " + x + "," + y);
        }
    }
}
